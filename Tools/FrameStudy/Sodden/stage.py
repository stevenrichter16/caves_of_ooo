"""Stage the same committed FrameStudy probe for both Sodden builds, outside Assets."""
from pathlib import Path
from subprocess import check_call
import sys
import shutil

here = Path(__file__).resolve().parent
if len(sys.argv)!=3:
    sys.exit('stage.py <commit> <closed disposable .frame-study clone>')
project = Path(sys.argv[2]).resolve()
check_call([sys.executable, here.parent/'Beating/stage.py',sys.argv[1],project])
src = project/'Assets/Scripts'
for file in here.glob("*.cs"):
    shutil.copyfile(file,src/file.name)

def change(file, before, after):
    text = file.read_text()
    if text.count(before)!=1:
        raise ValueError(f'Probe hook missing or ambiguous: {file} {before}')
    file.write_text(text.replace(before,after))

run=src/'BeatingRun.cs'
film=src/'BeatingFilm.cs'
trek=src/'BeatingTrek.cs'
change(project/'Assets/Editor/PlayHarnessBuild.cs','com.cavesofooo.beatingstudy','com.cavesofooo.soddenstudy')
change(run, '"COO_BEATING"','"COO_SODDEN"')
change(run, '"COO_BEATING_SEED"','"COO_SODDEN_SEED"')
change(run, '"Beating fog"', '"Peat Works fog"')
change(run, '"Salt haze"', '"Mist over peat"')
change(run, 'active desert fog', 'active fen fog')
change(film,'BiomeType.Beating','BiomeType.Sodden')
change(film, 'BeatingCompositionPlan.IsWildernessZone(zone.ZoneID) ? BeatingCompositionPlan',
       'zone.GeneratedMireHabitat && !SoddenDistrictPlan.IsSupportedZone(zone.ZoneID) && SoddenCompositionPlan.IsWildernessZone(zone.ZoneID) ? SoddenCompositionPlan')
change(film,'e.GetIntProperty(BeatingPassageBuilder.Surface)','e.GetIntProperty(SoddenCompositionPlan.ReedFormKey)')
change(film,'e.GetIntProperty(BeatingPassageBuilder.Trace)','(e.HasPart<BrainPart>()?1:0)')
change(film, r'approach\tactors', r'approach\tactors\tcoating')
change(film, '{items}");', r'{items}\t{SoddenCell.Coating(zone,c)}");')
change(film, 'if(design && Option("TREK")=="1") throw new ArgumentException("Use ordinary sight for the seam trace");',
       'if(((OverworldZoneManager)input.ZoneManager).WorldSeed!=ViewSeed) throw new InvalidOperationException("Wrong world seed");')
change(film, r'screen\tvisible',r'screen\tvisible\tupper')
change(film, r'\t{seen}");',r'\t{seen}\t{(z.UpperLayout==null ? 0 : z.UpperCells.Count(a=>a.Explored && a.IsVisible))}");')
change(film,'foreach(var cell in zone.Cells)\n            if(!cell.IsVisible',
       '''if(zone.Cells.Length!=Zone.Width*Zone.Height ||
            zone.UpperLayout!=null && zone.UpperCells.Count()!=zone.UpperLayout.Count)
            throw new InvalidOperationException("Invalid survey coverage");
        foreach(var cell in zone.Cells)
            if(!cell.IsVisible''')
change(trek,'if (zone!=place && k==0)', 'if(Survey) VerifyArtView(zone,t.Name);\n                if (zone!=place && k==0)')
change(trek,'foreach (string item in new[]{"ShadefanHood","RivetedPlate","TemperedLongSword"})',
       'foreach (string item in Option("KIT")=="1" ? new[]{"RivetedPlate","TemperedLongSword"} : Array.Empty<string>())')
change(trek, 'i<68;i++', 'i<(Option("KIT")=="1"?68:0);i++')
change(src/'Presentation/Rendering/EnvironmentSpriteRenderer.cs', 'if (afterDark && cell.IsVisible)\n                        WatchStand',
       '''if(global::BeatingRun.Block && !flat.Remembered && cell.IsVisible)
                        global::SoddenCell.Block(zone,cell,ref ground,ref detail,ref front,ref baseTint);
                    if (afterDark && cell.IsVisible)
                        WatchStand''')
change(film,r'visible\tupper");',r'visible\tupper\tfacing\tequipped");')
change(film,'a.Explored && a.IsVisible))}");',r'a.Explored && a.IsVisible))}\t{SoddenCell.Traveler(input.PlayerEntity)}");')
change(film,r'shade\toverhead");',r'shade\toverhead\tfacing\tequipped");')
change(film,'{ShadePart.CoversFromAbove(zone,c)}");',r'{ShadePart.CoversFromAbove(zone,c)}\t{SoddenCell.Traveler(input.PlayerEntity)}");')
# Development only. Optional counts distinguish a broad invalidation from a costly cell.
change(src/'Presentation/Rendering/ZoneRenderer.cs',
       'public void MarkCellDirty(int x, int y, string source)\n        {',
       '''public void MarkCellDirty(int x, int y, string source)
        {
            if (global::SoddenCell.CountDirty) global::SoddenCell.Dirty(source);''')
change(src/'FrameStudy.cs','rows[n,c++] = WorldClock.CurrentTick;', '''rows[n,c++] = WorldClock.CurrentTick;
            if (SoddenCell.CountDirty && n>0) SoddenCell.Report(phase);''')
