from pathlib import Path
import re
d=Path(__file__).parent
for name in (d/'owned').read_text().splitlines()[:4]:
 p=Path(name)
 x=p.read_text()
 if 'Stump' in name:
  i=x.index('var source = factory.CreateEntity("BrinePool");')
  j=x.index('foreach (var owner in scenery)',i)
  mid=x[i:j].replace('Assert.AreEqual(4, zone.TileState.CoatingTurns(0, 0, "water"), "Real native water must still seed normally.");','Assert.AreEqual(4, zone.TileState.CoatingTurns(0, 0, "brine"));\n            Assert.IsFalse(zone.TileState.HasCoating(0, 0, "water"));')
  mid=mid.replace('Assert.IsFalse(zone.TileState.HasCoating(0,0,"water"));','Assert.IsFalse(zone.TileState.HasCoating(0, 0, "water"));\n            Assert.IsFalse(zone.TileState.HasCoating(0, 0, "brine"));')
  x=x[:i]+mid+x[j:]
 else:
  liquid='brine' if 'Beating' in name else 'bog-mire'
  i=x.index('            var removed',x.index('using var liquids = new ShippedLiquidScope();'))
  j=x.index('            if',i) if liquid=='bog-mire' else x.index('            zone.RemoveEntity',i)
  last=x.index('\n        }',j)
  new='''            Assert.AreEqual(2, pools.Length);
            var removed = zone.GetEntityCell(pools[0]);
            var survivor = zone.GetEntityCell(pools[1]);
            foreach (var cell in new[] { removed, survivor })
            {
                Assert.AreEqual(4, zone.TileState.CoatingTurns(cell.X, cell.Y, "LIQUID"),
                    "First contact must use the native liquid before the first terrain tick.");
                Assert.IsFalse(zone.TileState.HasCoating(cell.X, cell.Y, "water"));
            }
'''.replace('LIQUID',liquid)
  prev=x[:i].removesuffix('            Assert.AreEqual(2, pools.Length);\n')
  tail=x[j:last].replace('"water"','"'+liquid+'"')
  tail+='''
            Assert.IsFalse(zone.TileState.HasCoating(removed.X, removed.Y, "water"));
            Assert.IsFalse(zone.TileState.HasCoating(survivor.X, survivor.Y, "water"));'''
  x=prev+new+tail+x[last:]
  if 'Beating' in name:
   x=x.replace('Assert.AreEqual(4,zone.TileState.CoatingTurns(x,y,"water"),"Composition must seed the native renewable pool lease, not permanent water.");','Assert.AreEqual(4, zone.TileState.CoatingTurns(x, y, "brine"));\n                    Assert.IsFalse(zone.TileState.HasCoating(x, y, "water"));')
 p.write_text(x)
