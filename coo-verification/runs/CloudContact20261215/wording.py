from pathlib import Path
d=Path(__file__).parent
pool,factory,gt,reader,world=map(Path,(d/'owned').read_text().splitlines())
def change(p,search,rep):
 s=p.read_text();assert s.count(search)==1;p.write_text(s.replace(search,rep))
change(reader,'            if(inWorld)Add(state,CellStatusReadout.GroundLine(zone,cell));','''            if (inWorld)
            {
                Add(state, CellStatusReadout.PoisonGasLine(zone, cell));
                Add(state, CellStatusReadout.GroundLine(zone, cell, includeFishActivity: true, includePoisonGas: false));
            }''')
change(world,'            string article = GetArticle(name, inWorld && IsTerrain(entity));','''            if (inWorld && entity?.HasPart<GasPoolPart>() == true) return $"You see a cloud of {name}.";
            string article = GetArticle(name, inWorld && IsTerrain(entity));''')
