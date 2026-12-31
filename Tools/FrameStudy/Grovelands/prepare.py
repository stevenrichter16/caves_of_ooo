"""Adapt the table-driven FrameStudy recorder for woodland. Never run in a worktree."""
from pathlib import Path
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
film = src/"BeatingFilm.cs"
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
patch(film, "'G'=>Key.G", "'A'=>Key.A, 'T'=>Key.Tab, 'H'=>Key.H, 'Z'=>Key.Space, 'G'=>Key.G")
patch(film, 'bool keep=i==length-1', 'bool keep=ForestWalk.Frame(i) || i==length-1')
patch(film, 'if(key==\'G\')', 'if(due) ForestWalk.Report(input,i,key);\n            if(key==\'G\')')
patch(film, '-preset ultrafast -crf 0', '-preset veryfast -crf 12')
patch(film, 'if(Option("RADIANCE")=="1")', '''if(Option("SOURCE")=="1")
        {
            ForestWalk.Art(output);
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
