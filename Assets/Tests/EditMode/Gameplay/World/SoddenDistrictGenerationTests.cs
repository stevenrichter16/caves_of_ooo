using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;
using Random=System.Random;

namespace CavesOfOoo.Tests
{
    public class SoddenDistrictGenerationTests
    {
        internal static EntityFactory Factory()
        {
            var factory=new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Blueprints/Objects.json")));
            return factory;
        }
        internal static readonly string[] Sites={"Overworld.15.7.0","Overworld.16.7.0","Overworld.17.7.0"};

        private const string LegacyCrossingNotice = "The dressing shelter is west; the abandoned works are east. A scarlet-banded frog rests beside the direct mire crossing; striking its caustic skin can poison you. Raised boards turn north around the cut; the southern bank also stays dry. Both detours are longer. Heating mire can release poisonous marsh gas. Leather boots are armor, not protection from the mire.";
        private const string LegacyCrossingPost = "A short dry crossing is watched from this post. Four drams buy one local passage. The longer dry boardwalks and the wet crossing remain open.";

        [TestCase(false)]
        [TestCase(true)]
        public void WorksTallyGivesTheLastInventoryWithoutPromisingTheRemovedFrame(bool visited)
        {
            var zone=new Zone(SoddenDistrictPlan.WorksZoneID);
            Assert.True(new SoddenDistrictBuilder(64).BuildZone(zone,Factory(),new Random(1)));
            var sign=zone.GetCell(8,11).Objects.Single(e=>e.BlueprintName=="SoddenRouteNotice");
            var reader=sign.GetPart<ExaminablePart>();
            if(visited) reader.Text="The works are abandoned. The broken frame still holds four sound lengths of timber; take it apart once. Two lengths will brace the dressing bench two stretches west, beyond the cutbank crossing. Boots, a buckler and two knotflax cords remain in the equipment locker. Its peat mallet head can stun a foe but deals little damage and struggles against armor. An oak haft and leather binding complete an assembly kit. A groundwire screen offers 50 electric resistance while held in one hand; it provides no physical armor and cannot protect you from mire or marsh gas. The dry work lane stays clear of the far copse, where a maw-toad waits.";
            string saved=reader.Text;
            foreach(string bp in new[]{"SoddenWorksSalvage","SoddenWorksLocker"})
                zone.RemoveEntity(zone.GetReadOnlyEntities().Single(e=>e.BlueprintName==bp));
            string read=reader.GetDescriptionText();
            foreach(string cue in new[]{"last shift","south shed","drying frame","four","hatchet","north shed","work rig","two knotflax cords","oak haft","leather binding","two stretches west"})
                Assert.That(read,Does.Contain(cue).IgnoreCase);
            Assert.That(read,Does.Not.Contain("still holds").And.Not.Contain("remain in"));
            Assert.That(read.All(c=>c=='\n'||(c>=' '&&c<='~')),Is.True,"Examine also echoes this tally to the bitmap log.");
            Assert.AreEqual(saved,reader.Text);
            reader.Text="My count after last week's storm.";
            Assert.AreEqual(reader.Text,reader.GetDescriptionText());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ShelterSignPointsBothWaysWithoutGuaranteeingARipeBed(bool visited)
        {
            var zone=new Zone(SoddenDistrictPlan.StopZoneID);
            Assert.True(new SoddenDistrictBuilder(64).BuildZone(zone,Factory(),new Random(1)));
            var reader=zone.GetCell(24,11).Objects.Single(e=>e.BlueprintName=="SoddenRouteNotice").GetPart<ExaminablePart>();
            if(visited) reader.Text="Sumphold lies one stretch north. The cutbank crossing is east, with the abandoned peat works one stretch farther east. Two sound lengths of timber from the works will brace this shelter's dressing bench. The keeper can then bind one sumpsieve pad and one knotflax cord for two drams. The ripe bed has pads; the dry bed can be watered. Dressings treat bleeding and ordinary poison, not marsh gas.";
            string saved=reader.Text;
            string read=reader.GetDescriptionText();
            foreach(string cue in new[]{"Tine","two stretches west","east","hatchet","rough field haft","gas","pad","cord","two drams"})
                Assert.That(read,Does.Contain(cue).IgnoreCase);
            Assert.That(read,Does.Not.Contain("ripe bed has"));
            Assert.AreEqual(saved,reader.Text);
        }

        [Test]
        public void CarriedScreenDoesNotPromiseAnotherInTheLocker()
        {
            var item=Factory().CreateEntity("GroundwireScreen");
            var reader=item.GetPart<ExaminablePart>();
            Assert.That(reader.GetDescriptionText(),Does.Not.Contain("Spare screens remain"));
            reader.Text="Spare screens remain in the abandoned works locker east of the cutbank.";
            Assert.That(reader.GetDescriptionText(),Does.Not.Contain("Spare screens remain"));
        }

        [TestCase("SoddenRouteNotice", 18, 11, SoddenDistrictBuilder.RoleKey, "notice", LegacyCrossingNotice)]
        [TestCase("SoddenPassagePost", 36, 2, SecondExplorationSites.RoleKey, "cutbank-post", LegacyCrossingPost)]
        public void CutbankReadersClarifyTheWatchedRouteOnExistingOwners(string blueprint, int x, int y,
            string roleKey, string role, string legacyText)
        {
            var zone = new Zone(SoddenDistrictPlan.CrossingZoneID);
            var owner = Factory().CreateEntity(blueprint);
            owner.Properties[roleKey] = role;
            Assert.IsTrue(zone.AddEntity(owner, x, y));
            var cell = zone.GetCell(x, y);
            cell.IsVisible = cell.Explored = true;
            var examine = owner.GetPart<ExaminablePart>();
            examine.Text = legacyText;

            string corrected = examine.GetDescriptionText();
            Assert.That(corrected, Does.Match("(?i)north[^.!?]*board"));
            Assert.That(corrected, Does.Match("(?i)watch"));
            Assert.That(corrected, Does.Match("(?i)south[^.!?]*bank"));
            Assert.That(corrected, Does.Match("(?i)wet"));
            Assert.That(corrected, Does.Match("(?i)dry"));
            if (role == "notice")
            {
                Assert.That(corrected, Does.Match("(?i)\\b(if|when)\\b"), "Old worlds can have no staffed post.");
                Assert.That(corrected, Does.Contain("Heating mire can release poisonous marsh gas."));
                Assert.That(corrected, Does.Contain("Leather boots are armor, not protection from the mire."));
            }
            else
            {
                Assert.That(corrected, Does.Match("(?i)four drams"));
                Assert.That(corrected, Does.Not.Contain("A short dry crossing"));
            }

            Assert.That(examine.BuildWorldExamineLine(zone, cell), Does.Contain(corrected));
            var document = ExamineDocumentBuilder.BuildWorld(owner, zone, cell);
            Assert.IsNotNull(document);
            var description = document.Sections.Single(section => section.Heading == "Description");
            Assert.AreEqual(corrected, description.Text);
            Assert.AreEqual(legacyText, examine.Text, "Reading must preserve the saved description.");

            const string custom = "This reader has a traveler's handwritten instructions.";
            examine.Text = custom;
            Assert.AreEqual(custom, examine.GetDescriptionText());
        }

        [TestCase("Overworld.15.7.0", 18, 11, "notice")]
        [TestCase(SoddenDistrictPlan.CrossingZoneID, 19, 11, "notice")]
        [TestCase(SoddenDistrictPlan.CrossingZoneID, 18, 11, "unrelated")]
        public void CutbankNoticeNeverCorrectsUnrelatedOwners(string zoneId, int x, int y, string role)
        {
            var zone = new Zone(zoneId);
            var owner = Factory().CreateEntity("SoddenRouteNotice");
            owner.Properties[SoddenDistrictBuilder.RoleKey] = role;
            Assert.IsTrue(zone.AddEntity(owner, x, y));
            var examine = owner.GetPart<ExaminablePart>();
            examine.Text = LegacyCrossingNotice;

            Assert.AreEqual(LegacyCrossingNotice, examine.GetDescriptionText());
        }

        [Test] public void ThreeSoddenDestinationsFormAnExactChainBelowSumphold()
        {
            CollectionAssert.AreEqual(Sites,new[]{SoddenDistrictPlan.StopZoneID,SoddenDistrictPlan.CrossingZoneID,SoddenDistrictPlan.WorksZoneID});
            for(int i=0;i<Sites.Length;i++)
            {
                Assert.IsTrue(SoddenDistrictPlan.IsSupportedZone(Sites[i]));var at=WorldMap.FromZoneID(Sites[i]);
                Assert.AreEqual(BiomeType.Sodden,WorldMapAuthoring.BiomeAt(at.x,at.y));Assert.AreEqual(2,WorldMapAuthoring.TierAt(at.x,at.y));
                for(int seed=1;seed<=20;seed++)Assert.IsNull(WorldGenerator.Generate(seed).GetPOI(at.x,at.y),Sites[i]);
            }
            Assert.AreEqual(BiomeType.Spread,WorldMapAuthoring.BiomeAt(15,6));
            Assert.IsFalse(SoddenDistrictPlan.IsSupportedZone("Overworld.16.6.0"),"Existing oil shore is preserved.");
        }
        [TestCase(null)] [TestCase("")] [TestCase("Overworld.15.07.0")] [TestCase("Overworld.15.7.1")]
        [TestCase("Overworld.17.5.0")] [TestCase("Overworld.15.6.0")] [TestCase("Overworld.18.7.0")]
        public void UnsupportedAddressesNeverAcquireDistrictLayouts(string id)
        {Assert.IsFalse(SoddenDistrictPlan.IsSupportedZone(id));Assert.Throws<ArgumentException>(()=>SoddenDistrictPlan.Create(id,64));}

        [TestCase(1)] [TestCase(64)] [TestCase(1729)]
        public void LayoutsHaveDistinctSeedStableSignaturesAndRealWetTerrain(int seed)
        {
            var signatures=new List<string>();
            foreach(string id in Sites)
            {
                var p=SoddenDistrictPlan.Create(id,seed);signatures.Add(p.Signature());
                Assert.AreEqual(p.Signature(),SoddenDistrictPlan.Create(id,seed).Signature());
                Assert.AreNotEqual(p.Signature(),SoddenDistrictPlan.Create(id,seed+1).Signature());
                int wet=0,approach=0;
                for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
                {
                    if(p.IsWet(x,y)){wet++;Assert.AreEqual("MirePool",p.ObjectAt(x,y));Assert.IsFalse(p.IsApproach(x,y));}
                    if(p.IsApproach(x,y)){approach++;Assert.IsTrue(p.IsReserved(x,y));Assert.IsFalse(p.IsWet(x,y));}
                }
                Assert.Greater(wet,80,id);Assert.Greater(approach,60,id);
            }
            Assert.AreEqual(3,signatures.Distinct().Count());
        }
        [TestCase(1)] [TestCase(64)] [TestCase(1729)]
        public void CrossingOffersAnActuallyShorterWetRouteAndConnectedDryDetour(int seed)
        {
            var plan=SoddenDistrictPlan.Create(SoddenDistrictPlan.CrossingZoneID,seed);
            int wet=Distance(plan,(20,12),(60,12),false),dry=Distance(plan,(20,12),(60,12),true,blocked:(x,y)=>y<12);
            Assert.AreEqual(40,wet,"Unobstructed native wet shortcut.");Assert.GreaterOrEqual(dry,wet+12,"Dry alternative must cost meaningful distance.");
            Assert.Less(dry,85,"Detour remains a local choice.");
            foreach(var exit in new[]{(0,12),(79,12),(40,0),(40,24)})
                Assert.GreaterOrEqual(Distance(plan,(20,12),exit,true),0,"Required dry exit "+exit);
        }
        [TestCase(1)][TestCase(64)][TestCase(1729)]
        public void EightWayPlayerMovementStillMakesTheWetShortcutMateriallyShorter(int seed)
        {
            var plan=SoddenDistrictPlan.Create(SoddenDistrictPlan.CrossingZoneID,seed);
            int wet=Distance(plan,(20,12),(60,12),false,true),dry=Distance(plan,(20,12),(60,12),true,true,(x,y)=>y<12);
            Assert.AreEqual(40,wet);Assert.GreaterOrEqual(dry,wet+12);Assert.Less(dry,85);
        }

        [TestCase(18,11,"SoddenRouteNotice")]
        [TestCase(20,12,"Duckboard")]
        [TestCase(60,12,"Duckboard")]
        public void CutbankExplainsBothDryOptionsAndTheRiskBeforeTheFirstWetStep(int x,int y,string blueprint)
        {
            var zone=new Zone(SoddenDistrictPlan.CrossingZoneID);
            Assert.True(new SoddenDistrictBuilder(64).BuildZone(zone,Factory(),new Random(1)));
            var reader=zone.GetCell(x,y).Objects.Single(e=>e.BlueprintName==blueprint);
            string words=reader.GetPart<ExaminablePart>().GetDescriptionText();
            foreach (var cue in new[] { "north boards", "shorter", "four drams", "before", "if", "south bank", "free",
                "acid", "frog", "skin", "gas", "heat", "armor", "shelter", "works" })
                Assert.That(words,Does.Contain(cue).IgnoreCase);
        }

        [Test]
        public void WatcherAndPostAgreeOnTheFreeOption()
        {
            using var scope = new HaulingContentScope();
            scope.Seed(64);
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            var zone = manager.GetZone(SoddenDistrictPlan.CrossingZoneID);
            foreach(string name in new[]{"SoddenPassagePost","SoddenPassageGuard"})
            {
                var owner=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName==name);
                var text=owner.GetPart<ExaminablePart>().GetDescriptionText();
                Assert.That(text, Does.Contain("south bank").IgnoreCase);
                Assert.That(text, Does.Contain("free").IgnoreCase);
                Assert.That(text, Does.Not.Contain("longer board"));
            }
        }

        [TestCase(5)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(64)]
        public void CutbankPaidBendBeatsEveryFreeDryRouteEvenFromTheZoneEdges(int seed)
        {
            using var scope = new HaulingContentScope();
            scope.Seed(seed);
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, seed, true);
            var zone = manager.GetZone(SoddenDistrictPlan.CrossingZoneID);
            var plan = SoddenDistrictPlan.Create(zone.ZoneID, seed);
            var guard = zone.GetReadOnlyEntities().Single(e => e.HasPart<LocalPassagePermitPart>());
            var duty = guard.GetPart<SpreadTerritoryPart>();
            Assert.True(duty.Configured);
            foreach (int lip in new[] { 20,60 })
                Assert.True(zone.GetCell(lip,12).Objects.Any(e => e.BlueprintName == "Duckboard"));
            bool Solid(int x, int y) => zone.GetCell(x, y).BlocksMovement();
            bool FreeBlocked(int x, int y) => Solid(x, y)
                || x >= duty.Left && x <= duty.Right && y >= duty.Top && y <= duty.Bottom;
            foreach (var (start, end) in new[] { (20,60), (60,20), (0,79), (79,0), (20,79), (79,20) })
            {
                var stop = (start < end ? 39 : 41, 9);
                int approach = Distance(plan, (start,12), stop, true, true, FreeBlocked);
                int crossing = Distance(plan, stop, (end,12), true, true, Solid);
                Assert.Greater(approach, 0, "A payment stance must be reachable before entering the claim.");
                Assert.Greater(crossing, 0);
                int paid = approach + 1 + crossing;
                int free = Distance(plan, (start,12), (end,12), true, true, FreeBlocked);
                int bank = Distance(plan, (start,12), (end,12), true, true, (x,y) => y < 12 || FreeBlocked(x,y));
                Assert.GreaterOrEqual(paid, Math.Abs(end - start) + 4, "The straight mire must stay tempting.");
                Assert.GreaterOrEqual(free, paid + 5, $"Diagonal shortcut from {start} to {end}");
                Assert.That(bank, Is.InRange(free, free + 1), "The south bank is competitive and unclaimed.");
            }
        }

        [Test]
        public void CutbankAllowsPaymentFromEitherEndAndWithdrawalBeforeHostility()
        {
            using var scope = new HaulingContentScope();
            scope.Seed(64);
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            var zone = manager.GetZone(SoddenDistrictPlan.CrossingZoneID);
            var guard = zone.GetReadOnlyEntities().Single(e => e.HasPart<LocalPassagePermitPart>());
            var brain = guard.GetPart<BrainPart>();
            brain.CurrentZone = zone;
            brain.Rng = new Random(64);
            var duty = guard.GetPart<SpreadTerritoryPart>();
            var permit = guard.GetPart<LocalPassagePermitPart>();
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player, 39, 9));
            bool Offered() => WorldInteractionSystem.GatherActions(guard, player).Any(a => a.Command == "PermitPassage");
            void Step(int dx, int dy)
            {
                Assert.True(MovementSystem.TryMove(player, zone, dx, dy));
                guard.FireEvent("TakeTurn");
            }

            TradeSystem.SetDrams(player, 3);
            Assert.True(Offered());
            Assert.False(InventorySystem.PerformAction(player, guard, "PermitPassage", zone));
            Assert.AreEqual(3, TradeSystem.GetDrams(player));
            Assert.False(permit.Allows(player, zone));
            Step(0, -1);
            Assert.AreSame(player, duty.WarningTarget);
            Assert.False(Offered());
            Step(0, 1);
            Assert.IsNull(duty.WarningTarget);
            TradeSystem.SetDrams(player, 8);
            foreach (int direction in new[] { 1, -1 })
            {
                Assert.True(Offered());
                Assert.True(InventorySystem.PerformAction(player, guard, "PermitPassage", zone));
                Assert.False(Offered());
                foreach (var (dx,dy) in new[] { (0,-1), (0,-1), (direction,-1), (direction,1), (0,1) })
                {
                    Step(dx, dy);
                    Assert.True(permit.Allows(player, zone));
                    Assert.IsNull(duty.WarningTarget);
                    var at = zone.GetEntityPosition(player);
                    Assert.True(AIHelpers.HasLineOfSight(zone, duty.HomeX, duty.HomeY, at.x, at.y));
                }
                Step(0, 1);
                Assert.False(permit.Allows(player, zone));
                Assert.True(player.GetPart<LocalPassageTokenPart>().Spent);
                Assert.AreEqual(direction == 1 ? 4 : 0, TradeSystem.GetDrams(player));
            }
            Assert.AreSame(zone, manager.GetZone(zone.ZoneID));
        }
        [TestCase(1)] [TestCase(64)] [TestCase(1729)]
        public void NativeOwnersExposeFiniteWorkStockAndAnInhabitedPreparationStop(int seed)
        {
            // A blueprint factory alone can leave the fallback water coating.
            // With the game's liquids loaded, bog-mire keeps its own identity.
            using var liquids = new ShippedLiquidScope();
            Assert.AreEqual("water", LiquidRegistry.Get("bog-mire")?.GroundReactionFamily);
            var factory=Factory();
            foreach(string id in Sites)
            {
                var zone=new Zone(id);var builder=new SoddenDistrictBuilder(seed);
                Assert.IsTrue(builder.BuildZone(zone,factory,new Random(5)),id);Assert.IsTrue(builder.ValidateFinal(zone));
                Assert.AreEqual(Zone.Width*Zone.Height,zone.GetAllEntities().Count(e=>e.HasTag("Terrain")&&(e.BlueprintName=="Grass"||e.BlueprintName=="StoneFloor")));
                foreach(var e in zone.GetAllEntities().Where(e=>e.BlueprintName=="MirePool"))
                {
                    Assert.AreEqual("bog-mire",e.GetPart<LiquidPoolPart>().LiquidId);
                    Assert.IsNotNull(e.GetPart<TileStateSourcePart>());
                    var wetCell=zone.GetEntityCell(e);
                    Assert.True(zone.TileState.HasCoating(wetCell.X,wetCell.Y,"bog-mire"));
                    Assert.False(zone.TileState.HasCoating(wetCell.X,wetCell.Y,"water"));
                }
                Assert.AreEqual(1,zone.GetAllEntities().Count(e=>e.BlueprintName=="SoddenRouteNotice"));
                if(id==SoddenDistrictPlan.StopZoneID)
                {
                    Assert.AreEqual(1,zone.GetAllEntities().Count(e=>e.BlueprintName=="SoddenDressingBench"));
                    Assert.AreEqual(1,zone.GetAllEntities().Count(e=>e.BlueprintName=="PeatCutter"));
                    var bench=zone.GetAllEntities().Single(e=>e.BlueprintName=="SoddenDressingBench");
                    var keeper=zone.GetAllEntities().Single(e=>e.BlueprintName=="PeatCutter");
                    Assert.LessOrEqual(SpatialQuery.Distance(zone,bench,keeper),1);
                    Assert.AreEqual(2,zone.GetAllEntities().Count(e=>e.BlueprintName=="SumpsieveCrop"));
                    Assert.GreaterOrEqual(zone.GetAllEntities().Count(e=>e.BlueprintName=="StoneWall"),30);
                }
                else Assert.IsFalse(zone.GetAllEntities().Any(e=>e.BlueprintName=="PeatCutter"||e.BlueprintName=="SoddenDressingBench"));
                if(id==SoddenDistrictPlan.WorksZoneID)
                {
                    var stock=zone.GetAllEntities().Single(e=>e.BlueprintName=="SoddenWorksLocker").GetPart<ContainerPart>();
                    CollectionAssert.AreEquivalent(new[]{"LeatherBoots","Buckler","KnotflaxCord","KnotflaxCord","PeatMalletHeadComponent","GroundwireScreen","OakHaftComponent","LeatherBindingComponent"},stock.Contents.SelectMany(e=>Enumerable.Repeat(e.BlueprintName,e.GetPart<StackerPart>()?.StackCount??1)));
                    Assert.AreEqual(1,zone.GetAllEntities().Count(e=>e.BlueprintName=="SoddenWorksSalvage"));
                    Assert.IsTrue(stock.Contents.All(e=>e.GetPart<PhysicsPart>().InInventory!=null));
                }
                else Assert.IsFalse(zone.GetAllEntities().Any(e=>e.BlueprintName=="SoddenWorksLocker"||e.BlueprintName=="SoddenWorksSalvage"));
            }
        }
        [Test] public void DressingKeeperKeepsItsAssignedStationWhileRetainingSelfPreservation()
        {
            var z=new Zone(SoddenDistrictPlan.StopZoneID);var b=new SoddenDistrictBuilder(64);Assert.IsTrue(b.BuildZone(z,Factory(),new Random(1)));
            var keeper=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="PeatCutter");var brain=keeper.GetPart<BrainPart>();
            Assert.IsFalse(brain.Wanders);Assert.IsFalse(brain.WandersRandomly);Assert.IsTrue(brain.Staying);Assert.AreEqual((35,6),(brain.StartingCellX,brain.StartingCellY));Assert.IsTrue(keeper.HasPart<AISelfPreservationPart>());Assert.IsFalse(keeper.HasTag("AllowIdleBehavior"));
            var ordinary=Factory().CreateEntity("PeatCutter").GetPart<BrainPart>();
            Assert.IsTrue(ordinary.Wanders);Assert.IsFalse(ordinary.Staying,"Only the bound dressing keeper receives the station assignment.");
        }
        [TestCase(1)] [TestCase(64)] [TestCase(1729)]
        public void DirectCutLeavesRoomForACoatingToDryWithoutJoiningTheBanks(int seed)
        {
            var plan=SoddenDistrictPlan.Create(SoddenDistrictPlan.CrossingZoneID,seed);
            var gaps=Enumerable.Range(21,39).Where(x=>plan.IsWet(x,12)).ToList();
            Assert.That(gaps,Has.Count.InRange(4,6),"An uninterrupted wade leaves a lethal coating far beyond the far bank.");
            Assert.That(gaps.First(),Is.GreaterThanOrEqualTo(25));
            Assert.That(gaps.Last(),Is.LessThanOrEqualTo(55));
            for (int i=1;i<gaps.Count;i++)
                Assert.GreaterOrEqual(gaps[i]-gaps[i-1],7,"Give the previous coating time to dry between contacts.");
            foreach(int x in gaps)
                Assert.True(plan.IsWet(x,11) && (x==40 || plan.IsWet(x,13)), "Keep the direct line exposed.");
        }

        [Test] public void WetShortcutExposesTheNativeBandfrogWhileTheDryBowStaysClear()
        {
            var factory=Factory();var z=new Zone(SoddenDistrictPlan.CrossingZoneID);var builder=new SoddenDistrictBuilder(64);
            Assert.IsTrue(builder.BuildZone(z,factory,new Random(1)));
            var frogs=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Bandfrog").ToArray();Assert.AreEqual(1,frogs.Length);
            var cell=z.GetEntityCell(frogs[0]);Assert.AreEqual(40,cell.X);Assert.AreEqual(13,cell.Y);
            Assert.IsTrue(z.GetCell(40,12).Objects.Any(e=>e.BlueprintName=="MirePool"));
            Assert.IsFalse(z.GetReadOnlyEntities().Any(e=>e.BlueprintName=="Reedfrog"));
            int radius = frogs[0].GetPart<BrainPart>().SightRadius;
            for (int x = cell.X - radius; x <= cell.X + radius; x++)
            {
                Assert.True(AIHelpers.HasLineOfSight(z, cell.X, cell.Y, x, 12), "Direct mire stays exposed.");
                for (int y = cell.Y - radius; y <= cell.Y + radius; y++)
                    if (builder.Plan.ObjectAt(x,y) == "Duckboard" || y >= 20)
                        Assert.False(AIHelpers.HasLineOfSight(z, cell.X, cell.Y, x, y), $"Dry cover at {x},{y}");
            }
            Assert.IsTrue(frogs[0].Parts.Any(p=>p.Name=="CausticSkin"));
        }
        [Test] public void CrossingBandfrogRestsOnItsDryIslandWithoutChangingOrdinaryFrogs()
        {
            var factory=Factory();var z=new Zone(SoddenDistrictPlan.CrossingZoneID);var b=new SoddenDistrictBuilder(64);
            Assert.IsTrue(b.BuildZone(z,factory,new Random(1)));
            var frog=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="Bandfrog");var brain=frog.GetPart<BrainPart>();
            Assert.IsFalse(brain.Wanders);Assert.IsFalse(brain.WandersRandomly);Assert.IsTrue(brain.Staying);
            Assert.AreEqual((40,13),(brain.StartingCellX,brain.StartingCellY));Assert.IsFalse(b.Plan.IsWet(40,13));
            var ordinary=factory.CreateEntity("Bandfrog");var normal=ordinary.GetPart<BrainPart>();
            Assert.IsTrue(normal.Wanders);Assert.IsTrue(normal.WandersRandomly);Assert.IsFalse(normal.Staying);
            Assert.AreEqual(normal.Passive,brain.Passive);Assert.IsFalse(brain.Passive,"The resting frog still acquires real threats.");
            Assert.IsTrue(frog.HasPart<CausticSkinPart>());Assert.AreEqual(ordinary.HasPart<AISelfPreservationPart>(),frog.HasPart<AISelfPreservationPart>());
            Assert.AreEqual(ordinary.GetStatValue("AcidResistance"),frog.GetStatValue("AcidResistance"));
            brain.CurrentZone=z;brain.Rng=new Random(64);
            for(int turn=0;turn<240;turn++)frog.FireEvent("TakeTurn");
            Assert.AreEqual((40,13),z.GetEntityPosition(frog));Assert.AreEqual(9,frog.GetStatValue("Hitpoints"));
            var threat=factory.CreateEntity("Player");Assert.IsTrue(z.AddEntity(threat,40,12));
            brain.PersonalEnemies.Add(threat);frog.FireEvent("TakeTurn");
            Assert.AreSame(threat,brain.Target);Assert.IsTrue(brain.HasGoalOtherThan(nameof(BoredGoal)),"Stationing does not disable native combat goals.");
        }
        [TestCase(0),TestCase(1),TestCase(2),TestCase(3),TestCase(4)]
        public void PeatGroveReedPlacementVariesWithinTheSameRectangularCut(int cut)
        {
            var layouts = new HashSet<string>();
            for (int seed=cut; seed<200; seed+=5)
            {
                var p = SoddenDistrictPlan.Create(SoddenDistrictPlan.WorksZoneID,seed);
                var again = SoddenDistrictPlan.Create(p.ZoneID,seed);
                var reeds = new HashSet<(int x,int y)>();
                for (int y=0;y<Zone.Height;y++)
                for (int x=0;x<Zone.Width;x++)
                {
                    if (p.ObjectAt(x,y)!="Reeds") continue;
                    Assert.False(p.IsReserved(x,y));
                    Assert.AreEqual("Grass",p.GroundAt(x,y));
                    Assert.False(y==13 && x>=54 && x<=59);
                    reeds.Add((x,y));
                }
                Assert.AreEqual(p.Signature(),again.Signature());
                layouts.Add(string.Join(" ",reeds.OrderBy(a=>a.y).ThenBy(a=>a.x)));
                int colonies=0, wide=0;
                var nearBankWidths = new HashSet<int>();
                while (reeds.Count!=0)
                {
                    var bed = new List<(int x,int y)>{reeds.First()};
                    reeds.Remove(bed[0]);
                    for (int i=0;i<bed.Count;i++)
                    for (int dx=-1;dx<=1;dx++)
                    for (int dy=-1;dy<=1;dy++)
                    {
                        var next=(bed[i].x+dx,bed[i].y+dy);
                        if (reeds.Remove(next)) bed.Add(next);
                    }
                    Assert.That(bed.Count,Is.InRange(3,6));
                    Assert.Greater(bed.Max(a=>a.x),bed.Min(a=>a.x));
                    Assert.Greater(bed.Max(a=>a.y),bed.Min(a=>a.y));
                    if (bed.Max(a=>a.x)-bed.Min(a=>a.x)>=2) wide++;
                    if (bed.Any(a=>a.y==9 && p.IsWet(a.x,8)))
                    {
                        nearBankWidths.Add(bed.Max(a=>a.x)-bed.Min(a=>a.x)+1);
                        foreach (var at in bed)
                            Assert.False(Enumerable.Range(1,3).All(i=>bed.Contains((at.x+i,at.y))),
                                "Avoid uninterrupted straight fences of reeds.");
                    }
                    Assert.True(bed.Any(a=>p.IsWet(a.x+1,a.y)||p.IsWet(a.x-1,a.y)||
                        p.IsWet(a.x,a.y+1)||p.IsWet(a.x,a.y-1)||p.ObjectAt(a.x,a.y+1)=="PeatBank"));
                    colonies++;
                }
                Assert.That(colonies,Is.InRange(6,8));
                Assert.GreaterOrEqual(wide,2);
                Assert.True(nearBankWidths.Contains(5));
                Assert.True(nearBankWidths.Any(w=>w<5));
            }
            Assert.Greater(layouts.Count,30);
        }

        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(64)][TestCase(1729)]
        public void ShoreReedsFormSmallNativeColoniesWithoutOccupyingRoutesOrWater(int seed)
        {
            foreach(string id in Sites)
            {
                var z=new Zone(id);var b=new SoddenDistrictBuilder(seed);Assert.IsTrue(b.BuildZone(z,Factory(),new Random(1)));
                var reeds=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Reeds").ToArray();
                var remaining=new HashSet<(int x,int y)>(reeds.Select(e=>z.GetEntityPosition(e)));int colonies=0;
                foreach(var reed in reeds)
                {
                    var at=z.GetEntityPosition(reed);Assert.IsFalse(b.Plan.IsReserved(at.x,at.y));Assert.IsFalse(b.Plan.IsWet(at.x,at.y));
                    Assert.AreEqual("Grass",b.Plan.GroundAt(at.x,at.y));Assert.IsTrue(reed.HasTag("Vegetation"));Assert.IsFalse(reed.GetPart<PhysicsPart>().Solid);
                }
                while(remaining.Count>0)
                {
                    var first=remaining.First();var cluster=new List<(int x,int y)>{first};remaining.Remove(first);
                    for(int i=0;i<cluster.Count;i++)for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                    {var next=(cluster[i].x+dx,cluster[i].y+dy);if(remaining.Remove(next))cluster.Add(next);}
                    colonies++;Assert.That(cluster.Count,Is.InRange(3,6),id+" native colony size");
                    Assert.Greater(cluster.Select(p=>p.x).Distinct().Count(),1);Assert.Greater(cluster.Select(p=>p.y).Distinct().Count(),1);
                }
                Assert.That(colonies,Is.InRange(6,8),id+" separated shore colonies");
                if (id == SoddenDistrictPlan.CrossingZoneID) Assert.AreEqual(7, colonies);
            }
        }
        [TestCase(1)][TestCase(64)][TestCase(1729)]
        public void ShelterPoolsHaveSteppedDryCornersButKeepTheirWetBodies(int seed)
        {
            var p=SoddenDistrictPlan.Create(SoddenDistrictPlan.StopZoneID,seed);int left=5+seed%5;
            Assert.IsFalse(p.IsWet(left,4));Assert.IsFalse(p.IsWet(left+1,4));Assert.IsTrue(p.IsWet(left+2,4));
            Assert.IsFalse(p.IsWet(left,5));Assert.IsTrue(p.IsWet(left+1,5));Assert.IsTrue(p.IsWet(left,6));
            Assert.IsTrue(p.IsWet(15,8));Assert.IsTrue(p.IsWet(65,15));
        }
        [TestCase(0), TestCase(1), TestCase(2), TestCase(3), TestCase(4)]
        public void PeatWorksKeepsStraightCutsAroundShedAndDryCrossing(int seed)
        {
            var plan = SoddenDistrictPlan.Create(SoddenDistrictPlan.WorksZoneID, seed);
            for (int x = 0; x < Zone.Width; x++)
            {
                bool north = x >= 7 + seed && x <= 35;
                bool south = x >= 17 && x <= 66 - seed && x != 40;
                Assert.AreEqual(north, plan.ObjectAt(x, 4) == "PeatBank", $"North bank at {x}");
                Assert.AreEqual(south && x > 31, plan.ObjectAt(x, 17) == "PeatBank", $"South bank at {x}");
                for (int y = 0; y < Zone.Height; y++)
                {
                    bool upper = north && y >= 5 && y <= 8;
                    // The shed covers the west end except for the last row of water.
                    bool lower = south && y >= 18 && y <= 21 && (x > 31 || y == 21);
                    Assert.AreEqual(upper || lower, plan.IsWet(x, y), $"Seed {seed} at {x},{y}");
                }
            }
        }

        [Test] public void ShelterSecondRoomProvidesActualFreeSleepAndSeatActions()
        {
            var oldClock=TurnManager.Active;
            try{using(var scope=new HaulingContentScope())
            {
                scope.Seed(64);var z=new Zone(SoddenDistrictPlan.StopZoneID);var b=new SoddenDistrictBuilder(64);
                Assert.IsTrue(b.BuildZone(z,scope.Factory,new Random(1)));
                var beds=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Bed").ToArray();
                var chairs=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Chair").ToArray();Assert.AreEqual(1,beds.Length);Assert.AreEqual(1,chairs.Length);
                var bed=beds[0];var chair=chairs[0];
                foreach(var owner in new[]{bed,chair})
                {var at=z.GetEntityPosition(owner);Assert.IsTrue(b.Plan.IsInterior(at.x,at.y));Assert.IsFalse(b.Plan.IsWet(at.x,at.y));Assert.IsFalse(owner.GetPart<PhysicsPart>().Solid);}
                Assert.IsEmpty(bed.GetPart<BedPart>().Owner);Assert.IsFalse(bed.GetPart<BedPart>().Occupied);
                Assert.IsEmpty(chair.GetPart<ChairPart>().Owner);Assert.IsFalse(chair.GetPart<ChairPart>().Occupied);
                var actor=scope.Factory.CreateEntity("Player");
                // Native player bootstrap adds this runtime effect owner.
                if(!actor.HasPart<StatusEffectsPart>())actor.AddPart(new StatusEffectsPart());
                var atBed=z.GetEntityPosition(bed);Assert.IsTrue(z.AddEntity(actor,atBed.x,atBed.y));
                var clock=new TurnManager();var hp=actor.GetStat("Hitpoints");hp.BaseValue=hp.Max-5;
                Assert.IsTrue(PlayerBedService.TryAct(actor,bed,z,PlayerBedService.RestCommand));Assert.AreEqual(hp.Max,hp.Value);Assert.AreEqual(60,clock.TickCount);
                var atChair=z.GetEntityPosition(chair);Assert.IsTrue(z.MoveEntity(actor,atChair.x,atChair.y));
                Assert.IsTrue(InventorySystem.PerformAction(actor,chair,PlayerSeatService.SitCommand,z));Assert.IsTrue(chair.GetPart<ChairPart>().Occupied);
                Assert.IsFalse(PlayerBedService.TryAct(actor,bed,z,PlayerBedService.RestCommand),"A remote bed cannot grant more rest.");Assert.AreEqual(60,clock.TickCount);
                Assert.IsTrue(InventorySystem.PerformAction(actor,chair,PlayerSeatService.StandCommand,z));Assert.IsFalse(chair.GetPart<ChairPart>().Occupied);
            }}finally{typeof(TurnManager).GetProperty("Active").SetValue(null,oldClock);}
        }
        [TestCase(1)][TestCase(64)][TestCase(1729)]
        public void DryApproachesReachEveryUsefulOwnerAndAvoidStartingHostiles(int seed)
        {
            foreach(string id in Sites)
            {
                var z=new Zone(id);var b=new SoddenDistrictBuilder(seed);Assert.IsTrue(b.BuildZone(z,Factory(),new Random(1)));
                var hostiles=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Bandfrog"||e.BlueprintName=="MawToad").ToArray();
                var seen=new HashSet<(int x,int y)>{(0,12)};var queue=new Queue<(int x,int y)>();queue.Enqueue((0,12));
                while(queue.Count>0)
                {
                    var at=queue.Dequeue();foreach(var d in new[]{(1,0),(-1,0),(0,1),(0,-1)})
                    {
                        var next=(x:at.x+d.Item1,y:at.y+d.Item2);if(!z.InBounds(next.x,next.y)||seen.Contains(next)||b.Plan.IsWet(next.x,next.y)||z.GetCell(next.x,next.y).BlocksMovement())continue;
                        if(hostiles.Any(e=>{var p=z.GetEntityPosition(e);return Math.Max(Math.Abs(p.x-next.x),Math.Abs(p.y-next.y))<=e.GetPart<BrainPart>().SightRadius;}))continue;
                        seen.Add(next);queue.Enqueue(next);
                    }
                }
                foreach(var owner in z.GetReadOnlyEntities().Where(e=>new[]{"SoddenDressingBench","SoddenRouteNotice","SoddenWorksLocker","SoddenWorksSalvage","SumpsieveCrop","Bed","Chair"}.Contains(e.BlueprintName)))
                {
                    var p=z.GetEntityPosition(owner);Assert.IsTrue(new[]{(1,0),(-1,0),(0,1),(0,-1)}.Any(d=>seen.Contains((p.x+d.Item1,p.y+d.Item2))),id+" "+owner.BlueprintName);
                }
                Assert.IsTrue(seen.Contains((79,12)),"Dry through-route outside the actors' starting sight radius.");
            }
        }
        [Test] public void BuilderRefusesMissingDependenciesAndExistingGraphsWithoutChangingThem()
        {
            var factory=Factory();factory.Blueprints.Remove("MirePool");var empty=new Zone(SoddenDistrictPlan.CrossingZoneID);
            Assert.IsFalse(new SoddenDistrictBuilder(64).BuildZone(empty,factory,new Random(1)));Assert.AreEqual(0,empty.EntityCount);
            factory=Factory();var occupied=new Zone(SoddenDistrictPlan.StopZoneID);var source=factory.CreateEntity("Reeds");occupied.AddEntity(source,40,12);
            Assert.IsFalse(new SoddenDistrictBuilder(64).BuildZone(occupied,factory,new Random(1)));CollectionAssert.AreEquivalent(new[]{source},occupied.GetAllEntities());
            Assert.IsFalse(new SoddenDistrictBuilder(64).BuildZone(new Zone("Overworld.18.7.0"),factory,new Random(1)));
        }
        [Test] public void FinalValidationRejectsAMissingRequiredOwnerAndNeverRestoresIt()
        {
            var zone=new Zone(SoddenDistrictPlan.WorksZoneID);var builder=new SoddenDistrictBuilder(64);
            Assert.IsTrue(builder.BuildZone(zone,Factory(),new Random(1)));Assert.IsTrue(builder.ValidateFinal(zone));
            var locker=zone.GetAllEntities().Single(e=>e.BlueprintName=="SoddenWorksLocker");zone.RemoveEntity(locker);
            Assert.IsFalse(builder.ValidateFinal(zone));Assert.IsFalse(zone.GetAllEntities().Contains(locker));
        }
        internal static int Distance(SoddenDistrictPlan plan,(int x,int y) start,(int x,int y) end,bool dry,bool diagonal=false,
            Func<int,int,bool> blocked=null)
        {
            var queue=new Queue<((int x,int y) at,int d)>();var seen=new HashSet<(int,int)>{start};queue.Enqueue((start,0));
            while(queue.Count>0)
            {
                var c=queue.Dequeue();if(c.at==end)return c.d;
                foreach(var step in diagonal?new[]{(1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)}:new[]{(1,0),(-1,0),(0,1),(0,-1)})
                {
                    var n=(x:c.at.x+step.Item1,y:c.at.y+step.Item2);
                    if(n.x<0||n.y<0||n.x>=Zone.Width||n.y>=Zone.Height||!seen.Add(n)||dry&&plan.IsWet(n.x,n.y))continue;
                    string bp=plan.ObjectAt(n.x,n.y);if(bp=="PeatBank"||bp=="StoneWall"||bp=="DeadTree"||bp=="SoddenRouteNotice"||blocked?.Invoke(n.x,n.y)==true)continue;
                    queue.Enqueue((n,c.d+1));
                }
            }
            return -1;
        }
    }
}
