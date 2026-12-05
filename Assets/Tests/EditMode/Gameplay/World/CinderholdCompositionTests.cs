using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>CoO-original working-town contract: the layout must lead to
    /// native work, trade and the pruning errand, rather than simulate them in art.</summary>
    public class CinderholdCompositionTests
    {
        public const string Id="Overworld.6.6.0";
        public static EntityFactory Factory()=>GrovelandsCompositionTests.Factory();
        public static ZoneGenerationPipeline Pipeline(OverworldZoneManager m,string id)=>
            (ZoneGenerationPipeline)typeof(OverworldZoneManager).GetMethod("GetPipelineForZone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(m,new object[]{id});
        public static IEnumerable<(int x,int y)> Neighbors(int x,int y)
        {yield return(x-1,y);yield return(x+1,y);yield return(x,y-1);yield return(x,y+1);}
        // One real border entry, not seeding every interior pocket independently.
        public static bool[,] Flood(Zone z)
        {
            var seen=new bool[80,25];var q=new Queue<(int x,int y)>();
            for(int y=0;y<25;y++)if(!z.GetCell(0,y).BlocksMovement()){q.Enqueue((0,y));seen[0,y]=true;break;}
            Assert.Greater(q.Count,0,"A west entry must exist.");
            while(q.Count>0){var c=q.Dequeue();foreach(var n in Neighbors(c.x,c.y))if(z.InBounds(n.x,n.y)&&!seen[n.x,n.y]&&!z.GetCell(n.x,n.y).BlocksMovement()){seen[n.x,n.y]=true;q.Enqueue(n);}}
            return seen;
        }
        public static void AssertConnected(Zone z)
        {
            var seen=Flood(z);
            for(int y=0;y<25;y++)for(int x=0;x<80;x++)if(!z.GetCell(x,y).BlocksMovement())Assert.IsTrue(seen[x,y],"Unreachable open cell "+x+","+y);
            Assert.IsTrue(Enumerable.Range(0,80).Any(x=>seen[x,0]));Assert.IsTrue(Enumerable.Range(0,80).Any(x=>seen[x,24]));Assert.IsTrue(Enumerable.Range(0,25).Any(y=>seen[79,y]));
        }
        public static void LoadLoot()=>LootTableRegistry.Initialize(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Data/Loot/LootTables.json")));

        [Test] public void ExactTownHasRepeatableButSeedDependentSemanticArchitecture()
        {
            Assert.IsTrue(CinderholdCompositionPlan.IsSupportedZone(Id));
            Assert.AreEqual(CinderholdCompositionPlan.Create(Id,64).Signature(),CinderholdCompositionPlan.Create(Id,64).Signature());
            Assert.AreNotEqual(CinderholdCompositionPlan.Create(Id,64).Signature(),CinderholdCompositionPlan.Create(Id,1729).Signature());
            Assert.AreEqual(BiomeType.Grovelands,WorldMapAuthoring.BiomeAt(6,6));Assert.AreEqual(3,WorldMapAuthoring.TierAt(6,6));
            Assert.IsTrue(WorldMapAuthoring.IsRoad(6,6));Assert.IsFalse(WorldMapAuthoring.IsRiver(6,6));
        }
        [TestCase(null)] [TestCase("")] [TestCase("Overworld.6.6.1")] [TestCase("Overworld.6.6.-1")]
        [TestCase("Overworld.06.6.0")] [TestCase("Overworld.6.6.00")] [TestCase(" Overworld.6.6.0")]
        [TestCase("Overworld.6.6.0 ")] [TestCase("overworld.6.6.0")] [TestCase("Overworld.5.6.0")]
        [TestCase("Overworld.18.18.0")] [TestCase("Overworld.999999999999.6.0")]
        public void NoncanonicalAndForeignAddressesCannotAuthorTheNamedTown(string id)
        {Assert.IsFalse(CinderholdCompositionPlan.IsSupportedZone(id));Assert.Throws<ArgumentException>(()=>CinderholdCompositionPlan.Create(id,64));}

        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)]
        public void FourUnequalStoneRoomsServeWorkPublicBusinessAndQuietHomes(int seed)
        {
            var f=Factory();var z=new Zone(Id);var b=new CinderholdCompositionBuilder(seed);Assert.AreEqual(1000,b.Priority);
            Assert.IsTrue(b.BuildZone(z,f,new Random(1)));var p=b.Plan;Assert.NotNull(p);
            Assert.AreEqual(4,p.Rooms.Count);Assert.GreaterOrEqual(p.Rooms.Select(r=>r.Role).Distinct().Count(),3);
            Assert.GreaterOrEqual(p.Rooms.Select(r=>r.Width*r.Height).Distinct().Count(),3);
            foreach(var r in p.Rooms)
            {
                Assert.GreaterOrEqual(r.Width,8);Assert.GreaterOrEqual(r.Height,5);
                Assert.IsTrue(p.IsApproach(r.DoorX,r.DoorY));Assert.IsFalse(z.GetCell(r.DoorX,r.DoorY).BlocksMovement());
                for(int y=r.Y+1;y<r.Y+r.Height-1;y++)for(int x=r.X+1;x<r.X+r.Width-1;x++)
                {Assert.IsTrue(p.IsInterior(x,y));Assert.IsTrue(z.GetCell(x,y).IsInterior);Assert.AreEqual("StoneFloor",p.GroundAt(x,y));}
            }
            foreach(var c in new[]{(40,12),(39,12),(41,12),(40,11),(40,13)})
            {Assert.IsFalse(z.GetCell(c.Item1,c.Item2).BlocksMovement());Assert.IsFalse(p.IsInterior(c.Item1,c.Item2));Assert.IsTrue(p.IsReserved(c.Item1,c.Item2));}
            AssertConnected(z);
            int trees=z.GetAllEntities().Count(e=>e.BlueprintName=="Tree");Assert.That(trees,Is.InRange(8,45));
            Assert.Greater(z.GetAllEntities().Count(e=>e.BlueprintName=="Bed"),0);Assert.Greater(z.GetAllEntities().Count(e=>e.BlueprintName=="Chair"),0);
            for(int y=0;y<25;y++)for(int x=0;x<80;x++)
            {
                var c=z.GetCell(x,y);Assert.AreEqual(1,c.Objects.Count(e=>e.BlueprintName==p.GroundAt(x,y)));
                Assert.IsFalse(c.Objects.GroupBy(e=>e.BlueprintName).Any(g=>g.Count()>1));
                if(p.IsApproach(x,y)){Assert.IsFalse(c.BlocksMovement());Assert.IsTrue(z.GenReservedCells.Contains((x,y)));}
                if(!p.IsInterior(x,y))Assert.AreNotEqual("StoneFloor",p.GroundAt(x,y),"Outdoor work and road surfaces must not masquerade as native indoor population cells.");
            }
        }

        [Test] public void LateProfilePreservesThePostAndAddsARealDistinctWorkshopOnce()
        {
            LoadLoot();try
            {
                var f=Factory();var z=new Zone(Id);var b=new CinderholdCompositionBuilder(64);Assert.IsTrue(b.BuildZone(z,f,new Random(1)));
                var expected = new[]
                {
                    "ConcordFactor", "CinderholdNoticeBoard", "Chest", "Campfire", "TinkersForge",
                    "SmithAnvil", "Weaponsmith", "CinderholdOilRecoveryTray", "ReleasedExtractionTool",
                    "CinderholdFireMossPatch", "CinderholdWorkshopPorter"
                };
                CollectionAssert.AreEquivalent(expected,b.Plan.Profile.Select(p=>p.Blueprint));
                foreach(var bp in expected)Assert.IsFalse(z.GetAllEntities().Any(e=>e.BlueprintName==bp));
                var late=new CinderholdProfileBuilder(b);Assert.AreEqual(3860,late.Priority);Assert.IsTrue(late.BuildZone(z,f,new Random(2)));
                foreach(var bp in expected)Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName==bp),bp);
                foreach (var p in b.Plan.Profile)
                {
                    var owner = z.GetCell(p.X, p.Y).Objects.Single(entity => entity.BlueprintName == p.Blueprint);
                    if (p.Blueprint == "ReleasedExtractionTool")
                    {
                        Assert.IsTrue(owner.GetPart<PhysicsPart>().Takeable);
                        Assert.IsTrue(string.IsNullOrEmpty(owner.GetProperty("SettlementId")));
                    }
                    else
                        Assert.AreEqual(Id, owner.GetProperty("SettlementId"));
                }
                var chest=z.GetAllEntities().Single(e=>e.BlueprintName=="Chest");Assert.Greater(chest.GetPart<ContainerPart>().Contents.Count,0);
                var forge=z.GetAllEntities().Single(e=>e.BlueprintName=="TinkersForge");var anvil=z.GetAllEntities().Single(e=>e.BlueprintName=="SmithAnvil");
                Assert.NotNull(forge.GetPart<ForgePart>());Assert.IsFalse(forge.GetPart<PhysicsPart>().Solid);Assert.IsFalse(forge.HasPart<LightSourcePart>());
                Assert.IsFalse(anvil.HasPart<ForgePart>());Assert.IsTrue(anvil.GetPart<PhysicsPart>().Solid);Assert.AreEqual(120,anvil.GetPart<HandlingPart>().Weight);
                Assert.IsNotNull(anvil.GetPart<AnvilWorkPart>());
                Assert.IsFalse(z.GetAllEntities().Any(e=>e.BlueprintName=="LastCounterSign"));
                var before=z.GetAllEntities().ToArray();Assert.IsFalse(late.BuildZone(z,f,new Random(3)));CollectionAssert.AreEquivalent(before,z.GetAllEntities());
            }finally{LootTableRegistry.ResetForTests();}
        }

        [TestCase(64)]
        [TestCase(1729)]
        [TestCase(729490642)]
        public void WorkshopYardHasOneReachableFiniteMossPatch(int seed)
        {
            var factory = Factory();
            var oldHarvestFactory = HarvestablePart.Factory;
            HarvestablePart.Factory = factory;
            try
            {
                var manager = new OverworldZoneManager(factory, seed);
                var zone = manager.GetZone(Id);
                manager.SetActiveZone(zone);
                var source = zone.GetAllEntities().Single(e => e.BlueprintName == "CinderholdFireMossPatch");
                var notice = zone.GetAllEntities().Single(e => e.BlueprintName == "CinderholdNoticeBoard");
                string posting = notice.GetPart<ExaminablePart>().GetDescriptionText();
                StringAssert.Contains("eastern end of the yard", posting);
                var (x, y) = zone.GetEntityPosition(source);
                var footprint = zone.GetCell(x, y);
                Assert.IsFalse(footprint.IsInterior);
                Assert.IsFalse(footprint.BlocksMovement());
                Assert.IsTrue(Flood(zone)[x, y]);
                Assert.That(source.GetPart<PhysicsPart>(), Is.Not.Null);
                Assert.IsFalse(source.GetPart<PhysicsPart>().Takeable);
                Assert.AreEqual("FireMoss", source.GetPart<HarvestablePart>().YieldBlueprint);

                var actor = Player();
                Assert.IsTrue(zone.AddEntity(actor, x, y));
                var action = new PerformInventoryActionCommand(source, "Harvest");
                Assert.IsTrue(InventorySystem.ExecuteCommand(action, actor, zone).Success);
                Assert.IsNull(zone.GetEntityCell(source));
                Assert.AreEqual(posting, notice.GetPart<ExaminablePart>().GetDescriptionText(), "The posting does not observe a distant harvest.");
                Assert.IsFalse(InventorySystem.ExecuteCommand(action, actor, zone).Success);
                var moss = actor.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == "FireMoss");
                Assert.AreEqual(3, moss.GetPart<StackerPart>().StackCount);
                var smith = zone.GetAllEntities().Single(e => e.BlueprintName == "Weaponsmith");
                Assert.IsTrue(TradeSystem.CanBeTraded(moss, actor, smith, "Sell"));
                manager.UnloadZone(Id);
                Assert.AreSame(zone, manager.GetZone(Id));
                Assert.IsFalse(zone.GetAllEntities().Any(e => e.BlueprintName == "CinderholdFireMossPatch"));
            }
            finally { HarvestablePart.Factory = oldHarvestFactory; }
        }

        [TestCase("CinderholdFireMossPatch")]
        [TestCase("FireMoss")]
        public void MissingOptionalMossContentStillRealizesTheWorkshop(string missing)
        {
            var factory = Factory();
            Assert.IsTrue(factory.Blueprints.Remove(missing));
            var zone = new OverworldZoneManager(factory, 64).GetZone(Id);
            Assert.AreEqual(1, zone.GetAllEntities().Count(e => e.BlueprintName == "Weaponsmith"));
            Assert.IsFalse(zone.GetAllEntities().Any(e => e.BlueprintName == "CinderholdFireMossPatch"));
            var notice = zone.GetAllEntities().Single(e => e.BlueprintName == "CinderholdNoticeBoard");
            string posting = notice.GetPart<ExaminablePart>().GetDescriptionText();
            StringAssert.Contains("follow the road east", posting);
            StringAssert.DoesNotContain("eastern end of the yard", posting);
        }

        [Test]
        public void BothBoardReadersGiveTheHistoricWorkshopRouteBeforeAnyAvailablePickup()
        {
            var factory = Factory();
            var manager = new OverworldZoneManager(factory, 84);
            var zone = manager.GetZone(Id);
            manager.SetActiveZone(zone);
            var board = zone.GetAllEntities().Single(e => e.BlueprintName == "CinderholdNoticeBoard");
            var cell = zone.GetEntityCell(board);
            cell.Explored = cell.IsVisible = true;
            var examine = board.GetPart<ExaminablePart>();
            const string original = "The Concord's old posted line.\n"
                + "The workshop's opening shelf includes a cinderhook axe head, an oak haft and a leather binding. The broad head strikes hard but is inaccurate. Its kilnfelt apron offers 50 heat resistance while worn, at the cost of little physical armor and slower movement. Both are for sale. The smith lists them as the last pieces from a shuttered extraction crew.\n"
                + "Fire-moss grows on the warm stone at the far end of the workshop yard. The smith buys it for flame quenching.\n"
                + "Leave a stack of fire-moss in your camp box and speak to the smith to book pickup.\nAn unrelated margin note.";
            examine.Text = original;
            var patch = zone.GetAllEntities().Single(e => e.BlueprintName == "CinderholdFireMossPatch");
            string posted = examine.GetDescriptionText();
            Assert.True(zone.RemoveEntity(patch));
            Assert.AreEqual(posted, examine.GetDescriptionText());
            CheckReaders(true);
            var worker = zone.GetAllEntities().Single(e => e.BlueprintName == "CinderholdWorkshopPorter");
            Assert.True(zone.RemoveEntity(worker));
            CheckReaders(false);
            Assert.AreEqual(original, examine.Text, "Reading the historic board leaves the stored inscription unchanged.");

            void CheckReaders(bool pickup)
            {
                var document = ExamineDocumentBuilder.BuildWorld(board, zone, cell);
                Assert.NotNull(document);
                foreach (var text in new[] { examine.BuildWorldExamineLine(zone, cell), string.Join("\n", document.Sections.Select(s => s.Text)) })
                {
                    Assert.That(text, Does.Contain("follow the road east").And.Contain("eastern end of the yard")
                        .And.Contain("carry fire-moss straight to the weaponsmith").And.Contain("Ask the smith what remains")
                        .And.Contain("The Concord's old posted line.").And.Contain("An unrelated margin note."));
                    Assert.That(text, Does.Not.Contain("Fire-moss grows").And.Not.Contain("Both are for sale").And.Not.Contain("book pickup"));
                    int box = text.IndexOf("For porter pickup", StringComparison.Ordinal);
                    if (pickup) Assert.Greater(box, text.IndexOf("carry fire-moss", StringComparison.Ordinal));
                    else Assert.AreEqual(-1, box);
                }
            }
        }

        [Test]
        public void ForeignAndCustomNoticesKeepTheirOwnInscription()
        {
            const string historic = "Fire-moss grows on the warm stone at the far end of the workshop yard. The smith buys it for flame quenching.";
            var factory = Factory();
            var manager = new OverworldZoneManager(factory, 84);
            var zone = manager.GetZone(Id);
            var board = zone.GetAllEntities().Single(e => e.BlueprintName == "CinderholdNoticeBoard");
            var examine = board.GetPart<ExaminablePart>();
            examine.Text = "An old visitor quoted: " + historic;
            Assert.AreEqual(examine.Text, examine.GetDescriptionText(), "Only a complete authored paragraph is replaced.");
            examine.Text = historic;
            var away = new Zone("Overworld.5.6.0");
            Assert.True(zone.TryTransferEntityTo(board, away, 5, 5));
            Assert.AreEqual(historic, examine.GetDescriptionText());
            Assert.True(away.TryTransferEntityTo(board, zone, 5, 5));
            board.Properties["SettlementId"] = away.ZoneID;
            Assert.AreEqual(historic, examine.GetDescriptionText(), "A visiting object does not speak for this workshop.");
        }

        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)]
        public void RealVillagePipelineKeepsResidentsAndServicesWithoutTheUnmappedRiver(int seed)
        {
            LoadLoot();try
            {
                var m=new OverworldZoneManager(Factory(),seed);var pipeline=Pipeline(m,Id);
                Assert.AreEqual(1,pipeline.Builders.OfType<CinderholdCompositionBuilder>().Count());Assert.AreEqual(1,pipeline.Builders.OfType<CinderholdProfileBuilder>().Count());
                Assert.AreEqual(1,pipeline.Builders.OfType<CinderholdArrivalReservationBuilder>().Count());Assert.IsFalse(pipeline.Builders.OfType<RiverChunkBuilder>().Any());
                Assert.IsTrue(pipeline.Builders.OfType<VillagePopulationBuilder>().Any());Assert.IsTrue(pipeline.Builders.OfType<CaveEntranceBuilder>().Any());Assert.IsTrue(pipeline.Builders.OfType<TradeStockBuilder>().Any());
                var z=m.GetZone(Id);foreach(var bp in new[]{"ConcordFactor","CinderholdNoticeBoard","Weaponsmith","TinkersForge","SmithAnvil","Elder","Merchant","Quartermaster","Scribe","Innkeeper"})Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName==bp),bp);
                Assert.AreEqual(1,z.GetCell(40,12).Objects.Count(e=>e.BlueprintName=="Well"));Assert.IsFalse(z.GetAllEntities().Any(e=>e.HasPart<LiquidPoolPart>()));
                Assert.IsTrue(z.GetAllEntities().Any(e=>e.BlueprintName=="Shrine"));
                Assert.IsNull(m.SettlementManager.GetSite(Id,SettlementSiteDefinitions.MainWellSiteId),"This composition does not expand Wellmeet's repair economy.");
                // Last Counter is now composed. Flip its actual profile to an
                // ordinary village before asking for the legacy control pipeline.
                m.WorldMap.SetPOI(18,18,new PointOfInterest(POIType.Village,"Ordinary village control",tier:3));
                Assert.IsTrue(Pipeline(m,"Overworld.18.18.0").Builders.OfType<VillageBuilder>().Any());
                Assert.IsTrue(Pipeline(m,"Overworld.18.18.0").Builders.OfType<RiverChunkBuilder>().Any(),"An ordinary village keeps its native pipeline.");
            }finally{LootTableRegistry.ResetForTests();}
        }

        [TestCase(true)] [TestCase(false)]
        public void ActualWeaponsmithStockCanBeBoughtOnlyWithPaymentAndRefills(bool funded)
        {
            var oldTrader=TraderPart.Factory;var oldRestock=TraderRestockSystem.Factory;var oldRng=TraderPart.Rng;
            LoadLoot();try
            {
                var f=Factory();TraderPart.Factory=f;TraderRestockSystem.Factory=f;TraderPart.Rng=new Random(64);
                var z=new OverworldZoneManager(f,64).GetZone(Id);var smith=z.GetAllEntities().Single(e=>e.BlueprintName=="Weaponsmith");
                Assert.AreEqual("WeaponsmithStock",smith.GetPart<TraderPart>().StockTable);Assert.AreEqual("WeaponsmithStock",smith.GetProperty("ShopStockTable"));
                var shelf=smith.GetPart<InventoryPart>();Assert.Greater(shelf.Objects.Count,0);var item=shelf.Objects.First(e=>e.HasPart<MeleeWeaponPart>());
                var player=Player();TradeSystem.SetDrams(player,funded?10000:0);int purse=TradeSystem.GetDrams(smith);
                Assert.AreEqual(funded,TradeSystem.BuyFromTrader(player,smith,item));Assert.AreEqual(funded,player.GetPart<InventoryPart>().Objects.Contains(item));Assert.AreEqual(!funded,shelf.Objects.Contains(item));
                Assert.AreEqual(funded,TradeSystem.GetDrams(smith)>purse);
                foreach(var e in shelf.Objects.ToArray())shelf.RemoveObject(e);
                TraderRestockSystem.RestockZone(z,TraderRestockSystem.RestockIntervalTurns+1);Assert.Greater(shelf.Objects.Count,0);
            }finally{TraderPart.Factory=oldTrader;TraderRestockSystem.Factory=oldRestock;TraderPart.Rng=oldRng;LootTableRegistry.ResetForTests();}
        }

        [Test] public void NativeFactorErrandPostsAtTheChoirThenReportsForPaymentWithoutPrematureCompletion()
        {
            WithQuest((f,z,player)=>
            {
                var factor=z.GetAllEntities().Single(e=>e.BlueprintName=="ConcordFactor");
                ConversationManager.StartConversation(factor,player);Assert.IsFalse(ChoiceVisible("[Report]"));Assert.IsTrue(Choose("Is there work?"));Assert.IsTrue(Choose("I will post it."));
                Assert.IsTrue(StoryletPart.Current.IsQuestActive("PruningContract"));Assert.IsTrue(HasItem(player,"PruningWrit"));Assert.AreEqual(0,TradeSystem.GetDrams(player));
                ConversationManager.EndConversation();var tendril=f.CreateEntity("ChoirTendril");
                ConversationManager.StartConversation(tendril,player);Assert.IsTrue(Choose("[Post]"));Assert.IsFalse(HasItem(player,"PruningWrit"));Assert.AreEqual(-9,PlayerReputation.Get("RotChoir"));
                StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);Assert.IsTrue(StoryletPart.Current.IsQuestActive("PruningContract"));
                ConversationManager.EndConversation();ConversationManager.StartConversation(factor,player);Assert.IsTrue(Choose("[Report]"));
                Assert.AreEqual(20,TradeSystem.GetDrams(player));Assert.AreEqual(10,PlayerReputation.Get("SaccharineConcord"));Assert.IsTrue(StoryletPart.Current.IsQuestCompleted("PruningContract"));
                ConversationManager.EndConversation();ConversationManager.StartConversation(factor,player);Assert.IsFalse(ChoiceVisible("[Report]"));Assert.IsFalse(ChoiceVisible("Is there work?"));
            });
        }
        [Test] public void RefusalCostsConcordStandingOnceAndNeverHandsOutAContract()
        {
            WithQuest((f,z,p)=>
            {
                var factor=z.GetAllEntities().Single(e=>e.BlueprintName=="ConcordFactor");
                for(int i=0;i<2;i++)
                {ConversationManager.StartConversation(factor,p);Assert.IsTrue(Choose("Is there work?"));Assert.IsTrue(Choose(i==0?"No -- and I say it aloud.":"Still no."));ConversationManager.EndConversation();}
                Assert.AreEqual(-5,PlayerReputation.Get("SaccharineConcord"));Assert.IsFalse(HasItem(p,"PruningWrit"));Assert.IsFalse(StoryletPart.Current.IsQuestActive("PruningContract"));Assert.AreEqual(0,TradeSystem.GetDrams(p));
            });
        }
        [TestCase("install")]
        [TestCase("authority changed")]
        [TestCase("ground changed")]
        [TestCase("neighbour changed after placement")]
        [TestCase("installation changed after placement")]
        public void WorkshopLoadingVergeUsesOrdinaryBoxPlacement(string outcome)
        {
            var factory = Factory();
            var manager = new OverworldZoneManager(factory, 65);
            var zone = manager.GetZone(Id);
            manager.SetActiveZone(zone);
            var player = Player();
            player.AddPart(new PhysicsPart { Solid = true, Takeable = false });
            var pack = player.GetPart<InventoryPart>();
            var box = factory.CreateEntity("CampBox");
            var moss = factory.CreateEntity("FireMoss");
            moss.GetPart<StackerPart>().StackCount = 2;
            Assert.True(box.GetPart<ContainerPart>().AddItem(moss));
            Assert.True(pack.AddObject(box));
            Assert.True(zone.AddEntity(player, 34, 14));

            var target = zone.GetCell(34, 15);
            target.Explored = target.IsVisible = true;
            var grass = target.Objects.Single(e => e.BlueprintName == "Grass");
            var spec = PackableFixtureRegistry.Get(CampKinds.Box).Spec;
            Assert.That(PlacementCheck.Evaluate(manager, zone, 33, 15, spec, box).Reasons, Does.Contain(PlacementCheck.PoiZone));
            Assert.That(PlacementCheck.Evaluate(manager, zone, 35, 15, spec, box).Reasons, Does.Contain(PlacementCheck.PoiZone));
            Assert.That(PlacementCheck.Evaluate(manager, zone, 34, 15, spec, factory.CreateEntity("CampHearth")).Reasons,
                Does.Contain(PlacementCheck.PoiZone));
            var decision = PlacementCheck.Evaluate(manager, zone, 34, 15, spec, box);
            Assert.That(decision.Ok, Is.True, string.Join(", ", decision.Reasons));
            var row = WorldInteractionSystem.GatherCellActions(grass, target, player)
                .SingleOrDefault(action => action.Name == "SetDownFixture" && action.Via == box);
            Assert.NotNull(row, "Ordinary Interact should offer the loaded box here.");
            StringAssert.Contains("loading verge", CellStatusReadout.GroundLine(zone, target));
            var notice = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "CinderholdNoticeBoard");
            var noticeCell = zone.GetEntityCell(notice);
            noticeCell.Explored = noticeCell.IsVisible = true;
            var document = ExamineDocumentBuilder.BuildWorld(notice, zone, noticeCell, player);
            Assert.NotNull(document);
            var directions = document.Sections.Single(section => section.Text?.Contains("southwest corner") == true);
            StringAssert.Contains("arrange pickup with the weaponsmith", directions.Text);
            StringAssert.Contains("4 sound salvaged timber", directions.Text);

            if (outcome == "authority changed")
            {
                var worker = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "CinderholdWorkshopPorter");
                box.AddPart(new BeforeVergeInstall { Change = () => worker.GetPart<MerchantPickupCarrierPart>().Buyer = null });
            }
            if (outcome == "ground changed")
                box.AddPart(new BeforeVergeInstall { Change = () => zone.AddEntity(factory.CreateEntity("SandstoneWall"), 34, 15) });
            if (outcome == "neighbour changed after placement")
                player.AddPart(new BeforeVergeInstall { Event = "AfterInventoryAction",
                    Change = () => zone.AddEntity(factory.CreateEntity("SandstoneWall"), 33, 15) });
            if (outcome == "installation changed after placement")
                player.AddPart(new BeforeVergeInstall { Event = "AfterInventoryAction",
                    Change = () => box.GetPart<InstallablePart>().State = InstallablePart.Loose });

            bool success = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(box, row.Command), player, zone).Success;
            Assert.That(success, Is.EqualTo(outcome == "install"));
            Assert.That(zone.GetEntityCell(box), Is.EqualTo(success ? target : null));
            Assert.That(pack.Objects.Contains(box), Is.EqualTo(!success));
            Assert.That(box.GetPart<PackableFixturePart>().PlacementSerial, Is.EqualTo(success ? 1 : 0));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.EqualTo(new[] { moss }));
        }

        private sealed class BeforeVergeInstall : Part
        {
            public string Event = InstallEvents.BeforeInstall;
            public Action Change;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == Event) Change();
                return true;
            }
        }

        public static Entity Player()
        {
            var p=new Entity{BlueprintName="Player"};p.SetTag("Player");p.SetTag("Creature");p.AddPart(new RenderPart());p.AddPart(new InventoryPart{MaxWeight=1000});
            p.Statistics["Hitpoints"]=new Stat{Owner=p,Name="Hitpoints",BaseValue=40,Min=0,Max=40};p.Statistics["Strength"]=new Stat{Owner=p,Name="Strength",BaseValue=20};return p;
        }
        private static bool HasItem(Entity p,string bp)=>p.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName==bp);
        public static bool ChoiceVisible(string prefix)=>ConversationManager.VisibleChoices.Any(c=>c.Text.StartsWith(prefix));
        public static bool Choose(string prefix)
        {for(int i=0;i<ConversationManager.VisibleChoices.Count;i++)if(ConversationManager.VisibleChoices[i].Text.StartsWith(prefix)){ConversationManager.SelectChoice(i);return true;}return false;}
        public static void WithQuest(Action<EntityFactory,Zone,Entity> run)
        {
            var oldFactory=ConversationActions.Factory;LoadLoot();
            try
            {
                ConversationActions.Reset();ConversationPredicates.Reset();ConversationLoader.Reset();StoryletRegistry.Reset();ConversationManager.EndConversation();
                StoryletPart.Current=new StoryletPart();StoryletPart.LocalPlayer=null;NarrativeStatePart.Current=new NarrativeStatePart();PlayerReputation.Reset();
                foreach(var file in new[]{"FriendlyNPCs","RotChoir"})ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Conversations/"+file+".json")));
                StoryletRegistry.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Data/Storylets/PruningContract.json")));
                var f=Factory();ConversationActions.Factory=f;run(f,new OverworldZoneManager(f,64).GetZone(Id),Player());
            }
            finally{ConversationManager.EndConversation();ConversationLoader.Reset();StoryletRegistry.Reset();StoryletPart.Current=null;StoryletPart.LocalPlayer=null;NarrativeStatePart.Current=null;PlayerReputation.Reset();ConversationActions.Factory=oldFactory;LootTableRegistry.ResetForTests();}
        }
    }
}
