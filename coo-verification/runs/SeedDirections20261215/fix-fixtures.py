from pathlib import Path
import sys
p=Path(sys.argv[1])
lifecycle,feedback,density,pay=map(Path,(p/'related').read_text().splitlines())
def repl(path,old,new):
 s=path.read_text()
 assert s.count(old)==1,old
 path.write_text(s.replace(old,new))
repl(lifecycle,'''            caster.AddPart(new InventoryPart { MaxWeight = 150 });
            var rain = GrantRain(caster);
            var seed = _factory.CreateEntity("CandyCarrotSeed");''','''            caster.AddPart(new PhysicsPart());
            caster.AddPart(new InventoryPart { MaxWeight = 150 });
            var rain = GrantRain(caster);
            var seed = _factory.CreateEntity("CandyCarrotSeed");''')
repl(feedback,'            var item=bp=="SteelBladeComponent"?Steel:Carry(bp,1);var popup=OpenAction(item,command,out int action);','''            if (command == "PlantSeed") Assert.True(Zone.AddEntity(Item("Grass"), 10, 10));
            var item=bp=="SteelBladeComponent"?Steel:Carry(bp,1);var popup=OpenAction(item,command,out int action);''')
repl(feedback,'var popup=OpenAction(seed,"PlantSeed",out int action);Call("ExecuteItemAction",action);','''var popup=OpenAction(seed,plantable ? "PlantSeed" : "Disabled:not_plantable",out int action);Call("ExecuteItemAction",action);''')
repl(density,'if (item.HasPart<SeedPart>()) Assert.That(commands, Does.Contain("PlantSeed"));','''if (item.HasPart<SeedPart>())
            {
                // The reader fixture has no terrain. Plant stays discoverable
                // alongside Examine, with no executable action on empty void.
                Assert.That(commands, Does.Contain("Disabled:not_plantable"));
                Assert.That(commands, Does.Not.Contain("PlantSeed"));
            }''')
repl(pay,'[TestCase("barren", "source_changed")]','[TestCase("barren", "barren")]')
repl(pay,'            Assert.IsTrue(PlantRow(seed, other));','''            Assert.True(Zone.AddEntity(other, 11, 10));
            Assert.True(Zone.AddEntity(Item("Grass"), 11, 10));
            Place("Grass");
            Assert.IsTrue(PlantRow(seed, other));''')
