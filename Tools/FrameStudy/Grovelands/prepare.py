"""Adapt the table-driven FrameStudy recorder for woodland. Never run in a worktree."""
from pathlib import Path
import os
import shutil
import sys

here = Path(__file__).resolve().parent
project = Path(sys.argv[1]).resolve()
if not (project/".grove-study").is_file() or (project/".git").exists() or project in here.parents:
    raise ValueError("Expected a disposable .grove-study project")
src = project/"Assets/Scripts"
render = src/"Presentation/Rendering"


def patch(file, before, after):
    data = file.read_text()
    if data.count(before) != 1:
        raise ValueError(f"Ambiguous or missing hook in {file}: {before}")
    file.write_text(data.replace(before, after))


for file in here.glob("*.cs"):
    shutil.copyfile(file, src/file.name)

patch(project/"Assets/Editor/PlayHarnessBuild.cs", "com.cavesofooo.beatingstudy", "com.cavesofooo.grovewalk")
walk = src/"BeatingRun.cs"
patch(walk, '"COO_BEATING"', '"COO_FOREST"')
patch(walk, '"COO_BEATING_SEED"', '"COO_FOREST_SEED"')
patch(walk, '"Beating fog"', '"Peat Works fog"')
patch(walk, '"Salt haze"', '"Mist over peat"')
patch(walk, 'int color=0;', '''int color=ground is FlatPixelGrovelandsMaterialsCatalog.FenTile ? 0x235063 : 0x36533b;''')
patch(walk, '"Sand" =>', '''"CompostRow" => 0x814e3d, "CompostCache" => 0x9d764f,
                "VineWall" or "Tree" => 0x16372a, "MycelialColumn" => 0x9e939c,
                "GroveSeep" => 0x328a97, "FruitingBody" => 0x7f4561,
                "Sand" =>''')
patch(render/"EnvironmentSpriteRenderer.cs", "woodHere=_peatWorks.RearWood;",
      """if (global::BeatingRun.Block && _peatWorks.PaintingGrove)
                                ground=global::BeatingRun.Greybox(zone,cell,ground);
                            woodHere=_peatWorks.RearWood;""")
# One timeline per take for wind, weather and presentation. Keep timed play on its own clock.
patch(render/"ZoneRenderer.cs", "double seconds = Time.unscaledTimeAsDouble;",
      "double seconds = global::ForestWalk.Seconds(Time.unscaledTimeAsDouble);")
# GPU readback, PNG writes and encoding also cost real seconds. All
# presentation deltas must follow the recorder during a take. The
# benchmark never starts this clock.
patch(render/"AnimatedEntityRenderer.cs", "AdvanceViews(Time.unscaledDeltaTime,",
      "AdvanceViews(global::ForestWalk.Delta(Time.unscaledDeltaTime),")
patch(render/"FlatThreatCueLayer.cs", "kind,Time.unscaledTimeAsDouble,launch",
      "kind,global::ForestWalk.Seconds(Time.unscaledTimeAsDouble),launch")
patch(render/"FlatThreatCueLayer.cs", "Present(Time.unscaledTimeAsDouble,force)",
      "Present(global::ForestWalk.Seconds(Time.unscaledTimeAsDouble),force)")
patch(render/"AfflictionPose.cs", "Time.unscaledTimeAsDouble * StepsPerSecond",
      "global::ForestWalk.Seconds(Time.unscaledTimeAsDouble) * StepsPerSecond")
patch(render/"EnvironmentSpriteRenderer.Brush.cs", "float now = Time.unscaledTime;",
      "float now = (float)global::ForestWalk.Seconds(Time.unscaledTimeAsDouble);")
patch(render/"WorldAudioRuntime.cs", "Tick(Time.unscaledDeltaTime)",
      "Tick(global::ForestWalk.Delta(Time.unscaledDeltaTime))")
patch(render/"ZoneRenderer.cs", "Time.captureDeltaTime : Time.unscaledDeltaTime,",
      "Time.captureDeltaTime : global::ForestWalk.Delta(Time.unscaledDeltaTime),")
film = src/"BeatingFilm.cs"
# The input sheets express hold and spacing in historical 1/24 s units.
# Render a new frame every 1/60 s, including still-only gameplay replays.
patch(film, 'int rate=film && Option("RATE")=="60" ? 60 : Fps;', "const int rate=60;")
patch(film, "BeatingRun.Synchronize(input);", "BeatingRun.Synchronize(input); ForestWalk.BringTools(input);")
patch(film, "BeatingCompositionPlan.IsWildernessZone(zone.ZoneID) ? BeatingCompositionPlan.Create(zone.ZoneID,ViewSeed)",
      "GrovelandsCompositionPlan.IsWildernessZone(zone.ZoneID) ? GrovelandsCompositionPlan.ForFloor(zone,ViewSeed)")
patch(film, "{zone.UpperLayout?.Count}", "{zone.UpperLayout?.Count} {p?.Site.Layout} {p?.Site.Prominence} {p?.Character}")
patch(film, "e.GetIntProperty(BeatingPassageBuilder.Surface)", 'e.GetIntProperty("GrovelandsLandmark1")')
patch(film, "e.GetIntProperty(BeatingPassageBuilder.Trace)", 'e.GetIntProperty("GrovelandsSite1")')
patch(film, 'file.WriteLine($"{c.X}',
      '''if(zone.TileState.Get(c.X,c.Y)?.Coatings?.Any(q=>q.Id=="water")==true) items+=",wet";
            file.WriteLine($"{c.X}''')
patch(film, '!=BiomeType.Beating', '!=BiomeType.Grovelands')
patch(film, 'Stage(t);', 'ForestWalk.StartClock();\n                Stage(t);')
patch(film, 'if(action==\'w\')', '''if (ForestWalk.Operate(input,action)) return;
        if(action=='w')''')
patch(film, "'_' or '-'", "'j' or 'h' or 'b' or '_' or '-'")
patch(film, "'G'=>Key.G", "'A'=>Key.A, 'T'=>Key.Tab, 'H'=>Key.H, 'Z'=>Key.Space, 'W'=>Key.W, 'N'=>Key.N, 'J'=>Key.J, 'F'=>Key.F, 'B'=>Key.B, '7'=>Key.Numpad7, 'G'=>Key.G")
patch(film, 'bool keep=i==length-1', 'bool keep=ForestWalk.Frame(i) || i==length-1')
patch(film, 'if(key==\'G\')', 'if(due) ForestWalk.Report(input,i,key);\n            if(key==\'G\')')
patch(film, '-preset ultrafast -crf 0', '-preset veryfast -crf 12')
patch(film, 'if(Option("RADIANCE")=="1")', '''if(Option("SOURCE")=="1")
        {
            ForestWalk.Art(output);
            ForestWalk.BankSheet(input,output,false);
            ForestWalk.BankSheet(input,output,true);
            File.WriteAllText(FileAt("marks.tsv"),"Painter and bank fixture, no player trace.");
            BeatingRun.Finish(output);
            yield break;
        }
        if(Option("RADIANCE")=="1")''')
# The entry interval starts on a fresh frame after export, never after writing the last CSV.
patch(walk, 'n=0;', 'yield return null;\n            yield return null;\n            n=0;')
patch(src/"FrameStudy.cs", 'Tap(Key.N);', '''double boot=Time.realtimeSinceStartupAsDouble;
        Tap(Key.N);''')
patch(src/"FrameStudy.cs", 'compare = Environment.GetEnvironmentVariable("COO_COMPARE") == "1";',
      '''double ready=Time.realtimeSinceStartupAsDouble;
        File.WriteAllText(Path.Combine(destination,"startup.tsv"),FormattableString.Invariant($"toNewGame\\tnewGameToReady\\ttoReady\\n{boot*1000:F4}\\t{(ready-boot)*1000:F4}\\t{ready*1000:F4}\\n"));
        compare = Environment.GetEnvironmentVariable("COO_COMPARE") == "1";''')

# Fail the private player immediately when a shot cannot be staged. A lost mark
# must never silently continue with a different position or save.
patch(src/"GroveDepthFilm.cs", "Directory.CreateDirectory(output);",
      """Directory.CreateDirectory(output);
        Application.logMessageReceived += (message, trace, kind) =>
        {
            if(kind == LogType.Exception)
            {
                File.WriteAllText(FileAt("halt.txt"),message+"\\n"+trace);
                Application.Quit(6);
            }
        };""")
# Design studies, opt-in only. Keep the selected performance in the real painter.
spring = render/"PeatWorksPalette.Upwelling.cs"
if spring.exists() and 'void Upwelling(int phase)' in spring.read_text():
    patch(spring, 'if (phase==0)', '''switch(System.Environment.GetEnvironmentVariable("COO_SPRING"))
                {
                    // A thread pulling diagonally through one side of the mouth.
                    case "rill":
                        int x=4+phase, y=11+(phase*phase/8);
                        Span(x,y,2,sky);
                        Dot(x+1,y+1,foam);
                        if (phase<4) Dot(5+phase,11+phase/2,salt);
                        if (phase>2) Span(x-3,y+1,3,sky);
                        if (phase==5) Span(9,16,2,foam);
                        return;
                    // A pair drawn apart, suction, then a flat crown of air.
                    case "twin":
                        int p=phase==0 ? 3 : phase==1 ? 2 : phase==2 ? 1 : 0;
                        if (phase<4)
                        {
                            Dot(7-p,12,foam);
                            Dot(8+p,14,sky);
                            Dot(8+p,13,phase==2 ? salt : foam);
                        }
                        if (phase==3) Span(7,13,2,salt);
                        if (phase==4) { Span(5,12,6,sky); Span(5,14,6,foam); }
                        if (phase==5) { Dot(4,13,sky); Dot(11,13,sky); }
                        return;
                }
                if (phase==0)''')

patch(render/"ArchwayArt.cs", "sheet.SetPixels32(pixels);",
      "global::ForestWalk.BankPixels(pixels); sheet.SetPixels32(pixels);")

if os.getenv("COO_STUDIES") == "1":
    import motion
    motion.install(project, patch)

patch(film, 'if(movie) encoder.Frame(still);', '''if(movie) encoder.Frame(still);
            if(!movie && keep) ForestWalk.Read(input,output,t.Name,i);''')

patch(film, 'Photograph(title);', 'ForestWalk.View(input,title); Photograph(title);')
