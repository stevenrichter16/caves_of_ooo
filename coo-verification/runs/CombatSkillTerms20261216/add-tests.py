from pathlib import Path
d=Path(__file__).parent
t=Path((d/'owned').read_text().splitlines()[0])
s=t.read_text()
def sub(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
sub('Assert.Null(beam.GetPart<HarvestablePart>()); Assert.Null(beam.GetPart<DestructiblePart>());','''var stock = beam.Parts.OfType<HarvestablePart>().Single();
                Assert.AreSame(beam, stock.ParentEntity);
                Assert.AreEqual(("SalvagedTimber", 2, 2, 100, false),
                    (stock.YieldBlueprint, stock.YieldMin, stock.YieldMax, stock.YieldChance, stock.Harvested));
                Assert.Null(beam.GetPart<DestructiblePart>());''')
sub('        [TestCase(7, false)]','''        [Test]
        public void CuttingTheYardBeamOpensOnlyTheServiceEntranceAndKeepsTheSameStock()
        {
            using (var f = new Fixture(1))
            {
                Assert.True(f.Place());
                var beam = f.Role("haul-bypass");
                var trap = f.Role("trap");
                var cache = f.Cache;
                var contents = cache.GetPart<ContainerPart>().Contents.ToArray();
                Assert.IsNotEmpty(contents);
                var b = f.Zone.GetEntityPosition(beam);
                var c = f.Zone.GetEntityPosition(cache);
                var cell = f.Zone.GetEntityCell(beam);
                cell.Explored = cell.IsVisible = true;
                var actor = f.Factory.CreateEntity("Player");
                Assert.True(f.Zone.AddEntity(actor, b.x + Math.Sign(b.x - c.x), b.y + Math.Sign(b.y - c.y)));
                var pack = actor.GetPart<InventoryPart>();
                bool Cut() => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(beam, "Harvest"), actor, f.Zone).Success;
                int Timber() => pack.Objects.Concat(f.Zone.GetReadOnlyEntities()).Where(e => e.BlueprintName == "SalvagedTimber")
                    .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
                var prior = HarvestablePart.Factory;
                try
                {
                    HarvestablePart.Factory = f.Factory;
                    int initial = Timber();
                    Assert.False(Cut());
                    Assert.AreSame(cell, f.Zone.GetEntityCell(beam));
                    Assert.False(CanTouch(Reach(f.Zone, (40, 12)), c));
                    var tool = f.Factory.CreateEntity("Hatchet");
                    Assert.True(pack.AddObject(tool));
                    Assert.True(Cut());
                    Assert.IsNull(f.Zone.GetEntityCell(beam));
                    Assert.False(Cut());
                    Assert.Contains(tool, pack.Objects);
                    Assert.AreEqual(initial + 2, Timber());
                    Assert.True(CanTouch(Reach(f.Zone, (40, 12), diagonals: false), c));
                    Assert.AreSame(trap, f.Role("trap"));
                    Assert.False(TrapJammingPart.IsJammed(trap));
                    Assert.AreSame(cache, f.Cache);
                    CollectionAssert.AreEqual(contents, cache.GetPart<ContainerPart>().Contents);
                }
                finally { HarvestablePart.Factory = prior; }
            }
        }

        [TestCase(7, false)]''')
sub('StringAssert.Contains("haul", beam); StringAssert.Contains("opening", beam);','''StringAssert.Contains("haul", beam); StringAssert.Contains("opening", beam);
                StringAssert.Contains("hatchet", beam); StringAssert.Contains("2 timber", beam);''')
sub('        [TestCase("harvestable")]','''        [TestCase("harvestable")]
        [TestCase("missing-yield")]
        [TestCase("wrong-yield")]
        [TestCase("count")]
        [TestCase("spent")]
        [TestCase("chance")]
        [TestCase("throwable")]''')
sub('                    if (fault == "harvestable") e.AddPart(new HarvestablePart());','''                    if (fault == "harvestable") e.AddPart(new HarvestablePart());
                    var timber = e.GetPart<HarvestablePart>();
                    if (fault == "missing-yield") e.RemovePart(timber);
                    if (fault == "wrong-yield") timber.YieldBlueprint = "Hatchet";
                    if (fault == "count") timber.YieldMin = 1;
                    if (fault == "spent") timber.Harvested = true;
                    if (fault == "chance") timber.YieldChance = 99;
                    if (fault == "throwable") e.GetPart<HandlingPart>().Throwable = true;''')
t.write_text(s)
