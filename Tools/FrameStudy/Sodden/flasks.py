"""Stage the normal recorder with eight empty flasks. Film only, never timed."""
from pathlib import Path
from subprocess import check_call
import sys

if len(sys.argv)!=3:
    sys.exit("flasks.py COMMIT DISPOSABLE_CLONE")
project=Path(sys.argv[2]).resolve()
check_call([sys.executable, '-B', Path(__file__).with_name('stage.py'),sys.argv[1],project])
film=project/'Assets/Scripts/BeatingFilm.cs'
text=film.read_text()

def replace(old, new):
    global text
    if text.count(old)!=1:
        raise ValueError(f'Unexpected staging point in {film} at {old}')
    text=text.replace(old,new)

# Reuse the recorder's existing vessel action, changing the target species
# and selecting a fresh empty flask before each real inventory command.
# The pool stays fixed when the traveler steps into it.
replace('''            if(!bag.Objects.Exists(e=>e.BlueprintName=="LiquidFlask") && !bag.AddObject(input.EntityFactory.CreateEntity("LiquidFlask")))
                throw new InvalidOperationException("Clean flask unavailable");''','''            for(int i=0;i<8;i++)
                if(!bag.AddObject(input.EntityFactory.CreateEntity("LiquidFlask")))
                    throw new InvalidOperationException("Clean flask unavailable");''')
replace('''Objects.First(e=>e.BlueprintName=="LiquidFlask");''',
'''Objects.First(e=>e.BlueprintName=="LiquidFlask" && e.GetPart<LiquidVesselPart>().Volume==0);''')
replace('''zone.GetCell(c.X,c.Y-1).Objects.Single(e=>e.BlueprintName=="WaterPuddle");''',
        '''zone.GetCell(site.x,site.y-1).Objects.Single(e=>e.BlueprintName=="BrinePool");''')
replace('[Fill] {c.X}.{c.Y-1}', '[Fill] {site.x}.{site.y-1}')
hook='            SoddenClock.Check(t.Name,i,length);'
replace(hook,hook+'''
            if ((due || i==0 || i==length-1) && t.Keys.Contains('v'))
            {
                var src=zone.GetCell(t.X,t.Y-1);
                var liquid=src.Objects.Single(b=>b.BlueprintName=="BrinePool").GetPart<LiquidPoolPart>();
                var carried=input.PlayerEntity.GetPart<InventoryPart>().Objects.Where(b=>b.BlueprintName=="LiquidFlask")
                    .Select(b=>b.GetPart<LiquidVesselPart>()).Where(p=>p.LiquidId=="brine").Sum(p=>p.Volume);
                Debug.Log($"[Drawdown] {t.Name} {i} {key} {c.X},{c.Y} {src.X},{src.Y} {liquid.Volume} {carried} {SoddenCell.Coating(zone,src)}");
            }''')
film.write_text(text)
