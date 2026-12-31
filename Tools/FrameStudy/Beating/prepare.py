"""Add the desert study to an already instrumented, disposable FrameStudy project."""
from pathlib import Path
import os
import re
import shutil
import sys

here = Path(__file__).resolve().parent
project = Path(sys.argv[1]).resolve()
if not (project / ".frame-study").is_file() or (project / ".git").exists() or project in here.parents:
    raise SystemExit("Use a disposable FrameStudy directory")
src = project / "Assets/Scripts"

def patch(file, before, after):
    text = file.read_text()
    if text.count(before) != 1:
        raise ValueError(f"Missing or ambiguous hook in {file}: {before}")
    file.write_text(text.replace(before, after))

for file in here.glob("*.cs"):
    shutil.copyfile(file, src / file.name)

# The forest probe deliberately zooms for its walk. Each desert run uses
# automatic framing throughout, except for the separate final atlas view.
film = src / "GroveDepthFilm.cs"
wait = 'yield return new WaitForSecondsRealtime(1);'
original = film.read_text()
if original.count(wait) != 2:
    raise ValueError("Check the launch and world-entry waits in GroveDepthFilm")
film.write_text(original.replace(wait, "if (MatchStills) yield return BeforeStill(); else " + wait))
patch(film, 'string visits = Environment.GetEnvironmentVariable("COO_GROVE_VIEWS");',
      '''if (BeatingRun.Table != null)
        {
            yield return BeatingFilm();
            yield break;
        }
        string visits = Environment.GetEnvironmentVariable("COO_GROVE_VIEWS");''')
patch(film, "'1' => Key.Numpad1,", "'7' => Key.Numpad7, '1' => Key.Numpad1,")
patch(src / "GroveDepthFilm.Views.cs", "public static int ViewSeed =>", "public static int ViewSeed => BeatingRun.Table != null ? BeatingRun.Seed :")
# Reveal the initial spawn as well as the staged shots. Keep the same
# explicit opt-in for full-visibility timing on either revision.
patch(src / "GroveDepthFilm.Views.cs", "public static bool Survey { get; private set; }",
      "public static bool Survey { get; private set; } = BeatingRun.Design;")
# Keep the native spell on the same 24 Hz clock as CellStride during a
# fire capture. In a timed or interactive player this condition is false.
patch(src / "Presentation/Rendering/ZoneRenderer.cs",
      "_worldFxCoordinator.Update(Time.unscaledDeltaTime,",
      "_worldFxCoordinator.Update(GroveDepthFilm.CapturingSpell && Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime,")
timing = src / "FrameStudy.cs"
patch(timing, 'if (Environment.GetEnvironmentVariable("COO_GROVE") == "1")',
      '''if (BeatingRun.Table != null)
        {
            yield return BeatingTimings();
            yield break;
        }
        if (Environment.GetEnvironmentVariable("COO_GROVE") == "1")''')
patch(timing, 'for(int i=0;i<3;++i) input.CameraFollow?.StepGameplayZoom(true);',
      'if (BeatingRun.Table == null) for(int i=0;i<3;++i) input.CameraFollow?.StepGameplayZoom(true);')
patch(timing, 'phase == "walk" || phase == "wade"', 'phase == "walk" || phase == "wade" || phase.EndsWith("-walk", StringComparison.Ordinal)')
patch(timing, 'using var output=new StreamWriter(Path.Combine(destination,label+".csv"));',
      '''WriteStudy(label);
    }

    void WriteStudy(string label)
    {
        using var output=new StreamWriter(Path.Combine(destination,label+".csv"));''')
patch(timing, 'rows[n,c++] = actors != null ? actors.ActiveViewCount : 0;',
      '''rows[n,c++] = actors != null ? actors.ActiveViewCount : 0;
            if (BeatingRun.Table != null)
            {
                heights[n]=(int)(cell?.Level ?? WalkLevel.Ground);
                places[n]=input.CurrentZone.ZoneID;
            }''')
patch(timing, 'yield return end;', 'yield return end; ObserveSubmission();')
patch(timing, 'output.WriteLine(",lastGpuMs");',
      'output.WriteLine(BeatingRun.Table != null ? ",lastGpuMs,level,submitMs,focused,place" : ",lastGpuMs");')
patch(timing, 'output.WriteLine(","+gpu[i].ToString("F4",CultureInfo.InvariantCulture));',
      '''output.WriteLine(","+gpu[i].ToString("F4",CultureInfo.InvariantCulture)+(BeatingRun.Table!=null ?
                ","+heights[i]+","+(submitted[i]*1000.0/Watch.Frequency).ToString("F4",CultureInfo.InvariantCulture)
                +","+(focused[i] ? 1 : 0)+","+places[i] : ""));''')
# Real arrow crossings request a save. Measure the request and stable
# write in place. The staged Enter() call does not request one.
patch(timing, 'Swing, BodyRead, Count', 'Swing, BodyRead, Crossing, QuickSave, Flush, Count')
for file, signature, section in [
        ("Presentation/Input/InputHandler.cs",
         "private void CompleteZoneTransition(ZoneTransitionResult result, bool requestAutosave)", "Crossing"),
        ("Gameplay/Save/SaveSystem.cs", "public static bool RequestQuickSave()", "QuickSave"),
        ("Gameplay/Save/SaveSystem.cs", "public static bool FlushStableRequests()", "Flush")]:
    start = signature + "\n        {"
    patch(src / file, start, start + "\n            using var timingSample = new global::FrameStudy.Sample("
          + f"global::FrameStudy.Section.{section});")
# Full keyboard commands for a turn that spends time while the actor
# stays in one cell. The T mark is the right arrow into a real hostile.
# A long present wait can consume the tail of the allotted interval.
# Finish the key-up frame before closing the sample so the early Update
# records the last tick and EndOfFrame can compare its submitted paint.
patch(timing, 'Time.realtimeSinceStartupAsDouble-start<duration || k<route.Length)',
      'Time.realtimeSinceStartupAsDouble-start<duration || k<route.Length || (BeatingRun.Table!=null && release))')
patch(timing, "Tap(GroveDepthFilm.Translate(action));",
      """Tap(BeatingRun.Table == null ? GroveDepthFilm.Translate(action) : action switch
                    {
                        '.' => Key.Numpad5, 'C' => Key.C, 'E' => Key.Enter,
                        'T' => Key.RightArrow, '_' => Key.None,
                        _ => GroveDepthFilm.Translate(action)
                    });""")
# A block-in replaces visible ground only. No camera, actor, interaction,
# simulation, lighting or visibility change. Never compiled into the game.
patch(src / "Presentation/Rendering/EnvironmentSpriteRenderer.cs",
      '_beating.GroundLight(x,zoneY,flat,ground,ref detail,ref canopyTint);',
      '''_beating.GroundLight(x,zoneY,flat,ground,ref detail,ref canopyTint);
                            if (global::BeatingRun.Block && !flat.Remembered)
                            {
                                ground=global::BeatingRun.Greybox(zone,cell,ground);
                                if (flat.Owner?.BlueprintName=="WaterPuddle") front=null;
                            }''')
build = project / "Assets/Editor/PlayHarnessBuild.cs"
patch(build,"com.cavesofooo.framestudy","com.cavesofooo.beatingstudy")

# Recognition-only capture. Suppress the moving dry grains, leaving
# wetness, sources, hazards, foot contacts and actual sight intact.
render = src / "Presentation/Rendering"
patch(render / "RegionalAtmosphere.cs", "if (outside) Air();",
      "if (outside && !global::BeatingRun.Reading) Air();")
desert = render / "RegionalAtmosphere.Beating.cs"
if desert.exists():
    patch(desert, "raining?1:0,salt%997", "raining || global::BeatingRun.Reading ? 1:0,salt%997")

# The world-space mist is a sprite, absent from the tilemap comparison.
comparison = src / "ComparePaint.cs"
patch(comparison, "var actual = Capture(renderer);",
      "var mist = BeatingRun.CaptureHaze(renderer);\n            var actual = Capture(renderer);")
patch(comparison, "var reference = Capture(renderer);",
      "var reference = Capture(renderer);\n            BeatingRun.CompareHaze(renderer,phase,step,mist);")

# Time.captureFramerate drives scaled time only. A ten-second walk in the
# off-line still probe can otherwise advance the sky by less than one second.
# This optional build is for screenshot comparisons only. All timed players,
# live recordings and ordinary play retain their original clocks.
if os.environ.get("COO_STILL_CLOCK_BUILD") == "1":
    patch(src/"BeatingFilm.cs", "static bool HasStillClock => false;",
          "static bool HasStillClock => true;")
    # A fresh System.Random for each unsupplied vein roll makes the same
    # save differ by a unit of salt. Pair only that stream in these stills.
    patch(src/"Gameplay/Items/HarvestablePart.cs",
          "var rng = suppliedRandom ?? new Random();",
          """var rng = suppliedRandom ?? (source.BlueprintName == "PaleSaltVein"
                    ? global::GroveDepthFilm.StillSaltRandom : null) ?? new Random();""")
    times = {"Time.unscaledTimeAsDouble": "Time.timeAsDouble",
             "Time.unscaledTime": "Time.time", "Time.unscaledDeltaTime": "Time.deltaTime"}
    pattern = re.compile(r"\bTime\.unscaled(?:TimeAsDouble|Time|DeltaTime)\b")
    for name in ("AfflictionPose", "AnimatedEntityRenderer", "EnvironmentSpriteRenderer.Brush",
                 "FlatThreatCueLayer", "ZoneRenderer", "../UI/QuestLogUI.Learn"):
        file = render/(name+".cs")
        text, n = pattern.subn(lambda m: "(global::GroveDepthFilm.MatchStills ? "
                               + times[m[0]] + " : " + m[0] + ")", file.read_text())
        if not n:
            raise ValueError(f"Check the unscaled clock in {name}")
        file.write_text(text)
