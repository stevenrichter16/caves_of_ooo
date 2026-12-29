using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public abstract class ConnectedReserveTestBase
    {
        protected EntityFactory Factory;
        protected OverworldZoneManager Manager;
        protected Zone Reserve, Kitchen;
        protected Entity Player, Keeper, Cook, SoilA, SoilB, Tray, Pan;
        protected Part Claim, Introduction;
        EntityFactory oldCropFactory, oldSeedFactory;
        Zone oldActive;

        [SetUp] public void Setup()
        {
            oldCropFactory = CropSystem.Factory; oldSeedFactory = SeedPart.Factory; oldActive = SettlementRuntime.ActiveZone;
            Factory = new EntityFactory();
            Factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            RepairRecipeRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Repairs/Tier1Repairs.json")));
            CropSystem.Factory = SeedPart.Factory = Factory;
            Manager = OverworldZoneManager.CreateDetached(Factory, 1729, true);
            Reserve = new Zone("Overworld.11.8.0"); Kitchen = new Zone("Overworld.12.11.0");
            Manager.SetActiveZone(Kitchen); Manager.SetActiveZone(Reserve); SettlementRuntime.ActiveZone = Reserve;
            Player = Person("Player", Reserve, 5, 6, true); Keeper = Person("SpreadSeedKeeper", Reserve, 5, 5);
            Cook = Person("SpreadWaysideCook", Kitchen, 5, 5);
            SoilA = Soil(Reserve, 4, 5); SoilB = Soil(Reserve, 4, 4);
            Tray = Factory.CreateEntity("ConnectedReserveTray"); Assert.True(Reserve.AddEntity(Tray, 6, 5));
            Pan = Factory.CreateEntity("ConnectedBatchPan"); Assert.True(Kitchen.AddEntity(Pan, 4, 5));
            Claim = NewPart("LocalGatheringClaimPart"); Keeper.AddPart(Claim);
            Assert.True((bool)Invoke(Claim, "Configure", Reserve, SoilA, SoilB, Tray, 1729));
            Introduction = NewPart("CookIntroductionPart"); Cook.AddPart(Introduction);
            Assert.True((bool)Invoke(Introduction, "Configure", Kitchen, Pan, 1729));
            TradeSystem.SetDrams(Player, 40); TradeSystem.SetDrams(Keeper, 10);
        }

        [TearDown] public void Cleanup()
        {
            CropSystem.Factory = oldCropFactory; SeedPart.Factory = oldSeedFactory; SettlementRuntime.ActiveZone = oldActive;
            RepairRecipeRegistry.ResetForTests();
        }

        protected static Part NewPart(string name)
        {
            var type = typeof(Part).Assembly.GetType("CavesOfOoo.Core." + name);
            Assert.NotNull(type, name + " must exist before local access can be learned or witnessed.");
            return (Part)Activator.CreateInstance(type);
        }
        protected static object Invoke(object instance, string method, params object[] args)
        {
            var found = instance.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public).SingleOrDefault(m => m.Name == method && m.GetParameters().Length == args.Length);
            Assert.NotNull(found, instance.GetType().Name + "." + method + " is missing");
            return found.Invoke(instance, args);
        }
        protected Entity Person(string name, Zone zone, int x, int y, bool player = false)
        {
            var e = new Entity { ID = Guid.NewGuid().ToString("N"), BlueprintName = name };
            e.SetTag("Creature"); if (player) e.SetTag("Player");
            e.AddPart(new PhysicsPart()); e.AddPart(new RenderPart { DisplayName = name, Visible = true });
            e.AddPart(new InventoryPart { MaxWeight = 500 }); e.AddPart(new BrainPart { Passive = true, SightRadius = 10 });
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = 30, Max = 30 };
            e.Statistics["Strength"] = new Stat { Owner = e, Name = "Strength", BaseValue = 20, Max = 100 };
            Assert.True(zone.AddEntity(e, x, y)); return e;
        }
        protected Entity Soil(Zone zone, int x, int y)
        {
            var e = Factory.CreateEntity("Grass"); e.AddPart(new CultivatedSoilPart());
            Assert.True(zone.AddEntity(e, x, y)); return e;
        }
        protected Entity Crop(int x = 4, int y = 5)
        {
            var e = Factory.CreateEntity("MarlrootCrop"); e.GetPart<CropPart>().GrowthStage = 2;
            Assert.True(Reserve.AddEntity(e, x, y)); return e;
        }
        protected Entity Give(string blueprint, int count = 1)
        {
            Entity first = null;
            for (int i = 0; i < count; i++) { var e = Factory.CreateEntity(blueprint); Assert.True(Player.GetPart<InventoryPart>().AddObject(e)); first ??= e; }
            return first;
        }
        protected int CarriedCount(string blueprint) => Player.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == blueprint).Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
        protected string State(Entity actor = null) => Invoke(Claim, "GetState", actor ?? Player).ToString();
        protected bool Act(string action) => (bool)Invoke(Claim, "TryAct", Player, Reserve, action);
        protected bool Introduce() => (bool)Invoke(Introduction, "TryAct", Player, Kitchen, "introduction");
        protected void MovePlayer(Zone destination)
        {
            Reserve.RemoveEntity(Player); Kitchen.RemoveEntity(Player);
            Assert.True(destination.AddEntity(Player, 5, 6)); Manager.SetActiveZone(destination); SettlementRuntime.ActiveZone = destination;
        }
        protected InventoryCommandResult Harvest(Entity crop) => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(crop, "HarvestCultivatedCrop"), Player, Reserve);
        protected void RepairPan()
        {
            MovePlayer(Kitchen); Give("FireClay", 2); Assert.True(Pan.GetPart<RepairablePart>().TryRepair(Player, Kitchen));
        }
    }

    public sealed class ConnectedReserveTests : ConnectedReserveTestBase
    {
        [Test] public void TiedRowCompostRespectsActualMarlrootGrowthAndSavedProse()
        {
            Assert.True(Act("pay"));
            var plant = Crop();
            var crop = plant.GetPart<CropPart>();
            crop.GrowthStage = 0;
            var cell = Reserve.GetEntityCell(plant);
            cell.Explored = cell.IsVisible = true;
            var examine = plant.GetPart<ExaminablePart>();
            string original = examine.Text;
            Give("InertSludge");
            var offer = WorldInteractionSystem.GatherActions(plant, Player).Single(a => a.Command.StartsWith("CompostCrop|"));
            Assert.That(offer.Hint, Does.Contain("52").And.Contain("40"));
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(plant, offer.Command), Player, Reserve).Success);
            Assert.True(crop.Composted);
            Assert.AreEqual(20, crop.TicksPerStage);
            crop.MoistureTicks = 40;
            string line = examine.BuildWorldExamineLine(Reserve, cell, Player);
            Assert.That(line, Does.Contain("Without compost").And.Contain("40 growing rounds"));
            Assert.AreEqual(original, examine.Text);
            Assert.AreEqual(0, crop.TicksInStage);
            Assert.AreEqual(40, crop.MoistureTicks);
        }

        [TestCase(false), TestCase(true)]
        public void TiedRowWarnsBeforeEveryHarvestIncludingSeedOnly(bool paid)
        {
            var crop = Crop();
            Reserve.GetEntityCell(crop).IsVisible = Reserve.GetEntityCell(crop).Explored = true;
            if (paid) Assert.True(Act("pay"));
            var actions = WorldInteractionSystem.GatherActions(crop, Player);
            foreach (string verb in new[] { "HarvestCropSeeds", "GatherCrop", "HarvestCultivatedCrop" })
            {
                var row = actions.Single(a => a.Command == verb);
                Assert.AreEqual(!paid, row.Display.Contains("Nella's tied reserve"), verb);
                Assert.AreEqual(!paid, row.Hint.Contains("if she sees"), verb);
            }
            Assert.AreEqual(paid ? "Granted" : "Unknown", State());
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(crop, "HarvestCropSeeds"), Player, Reserve).Success);
            Assert.AreEqual(paid ? "Granted" : "Suspended", State());
            Assert.IsNull(Reserve.GetEntityCell(crop));
        }

        [Test] public void TiedRowLooksBeforeClearingTheOnlySeedling()
        {
            var plant = Crop();
            plant.GetPart<CropPart>().GrowthStage = 0;
            var actions = WorldInteractionSystem.GatherActions(plant, Player);
            var clear = actions.Single(a => a.Command == "ClearCrop");
            Assert.That(clear.Priority, Is.LessThan(actions.Single(a => a.Command == "Examine").Priority));
            Assert.That(clear.Hint, Does.Contain("seed").And.Contain("water"));
            Assert.AreEqual("Unknown", State());
        }

        string Talk(Entity speaker, string node = "Start")
        {
            string id = speaker.BlueprintName + "_1";
            if (!speaker.HasPart<ConversationPart>()) speaker.AddPart(new ConversationPart { ConversationID = id });
            return FirstHourGuidance.Describe(speaker, Player, id, node, "ordinary greeting");
        }

        [Test] public void TiedRowTermsAfterPaymentDontAskAgain()
        {
            Assert.That(Talk(Keeper), Does.Contain("tied").And.Contain("open"));
            Assert.True(Act("pay"));
            Assert.True(Act("terms"));
            Assert.That(MessageLog.GetRecent(1).Last(), Does.Contain("already").And.Not.Contain("Eight"));
            Assert.That(Talk(Keeper), Does.Contain("seed").And.Not.Contain("drams"));
            Assert.AreEqual(32, TradeSystem.GetDrams(Player));
            Reserve.RemoveEntity(Tray);
            Assert.AreEqual("ordinary greeting", Talk(Keeper));
        }

        [Test] public void TiedRowAnswersTheActualWitnessAndRestitution()
        {
            Assert.True(Harvest(Crop()).Success);
            Assert.That(Talk(Keeper), Does.Contain("two emberwheat").And.Contain("saw"));
            Give("Emberwheat", 2);
            Assert.True(Act("reconcile"));
            Assert.That(Talk(Keeper), Does.Contain("seed").And.Not.Contain("saw"));
        }

        [Test] public void TiedRowStoryOnlyReachesKeeperOnRelay()
        {
            RepairPan();
            Assert.True(Introduce());
            MovePlayer(Reserve);
            Assert.That(Talk(Keeper), Does.Not.Contain("Orven"));
            Assert.True(Act("introduction"));
            Assert.That(MessageLog.GetRecent(1).Last(), Does.Contain("Orven").And.Contain("clay"));
            Assert.That(Talk(Keeper), Does.Contain("seed"));
            var replacement = Person("SpreadSeedKeeper", Reserve, 6, 6);
            replacement.GetPart<RenderPart>().DisplayName = Keeper.GetPart<RenderPart>().DisplayName;
            Assert.AreEqual("ordinary greeting", Talk(replacement));
        }

        [Test] public void TiedRowCookSeesPanButDoesNotCreditAnUnreportedRepair()
        {
            MovePlayer(Kitchen);
            Assert.That(Talk(Cook), Does.Contain("split").And.Contain("oven"));
            Assert.That(Talk(Cook,"Kitchen"), Does.Contain("claspbean").And.Contain("bleeding"));
            Pan.GetPart<RepairablePart>().Repaired = true;
            Assert.That(Talk(Cook), Does.Contain("pan").And.Not.Contain("split").And.Not.Contain("your patch"));
            Assert.False(Introduce());
            Kitchen.MoveEntity(Cook, 25, 5);
            Assert.AreEqual("ordinary greeting", Talk(Cook));
            Kitchen.MoveEntity(Player, 25, 6);
            Assert.That(Talk(Cook), Does.Contain("two steps").And.Not.Contain("split").And.Not.Contain("seam"));
        }

        [Test] public void TiedRowCookDoesNotOfferTheSameIntroductionTwice()
        {
            RepairPan();
            Assert.That(Talk(Cook), Does.Contain("vouch"));
            Assert.True(Introduce());
            Assert.That(Talk(Cook), Does.Not.Contain("vouch").And.Contain("pan"));
            Assert.That(Talk(Cook), Does.Contain("one sheaf").And.Contain("toast")
                .And.Contain("two").And.Contain("claspbean").And.Contain("bleed"));
            Assert.False(Introduce());
            Kitchen.RemoveEntity(Pan);
            Assert.AreEqual("ordinary greeting", Talk(Cook));
        }

        [Test] public void PaidPermissionCostsExactlyEightDramsOnce_AndLeavesPublicGroundPublic()
        {
            Assert.AreEqual("Unknown", State()); Assert.True(Act("pay"));
            Assert.AreEqual("Granted", State()); Assert.AreEqual(32, TradeSystem.GetDrams(Player)); Assert.AreEqual(18, TradeSystem.GetDrams(Keeper));
            Assert.False(Act("pay")); Assert.AreEqual(32, TradeSystem.GetDrams(Player));
            Assert.True(Harvest(Crop(5, 7)).Success); Assert.AreEqual("Granted", State());
        }
        [Test] public void InsufficientMoneyDoesNotGrantPermissionOrCreditKeeper()
        { TradeSystem.SetDrams(Player, 7); Assert.False(Act("pay")); Assert.AreEqual("Unknown", State()); Assert.AreEqual(7, TradeSystem.GetDrams(Player)); Assert.AreEqual(10, TradeSystem.GetDrams(Keeper)); }
        [Test] public void WitnessedUnauthorizedHarvestSucceedsButSuspendsOnlyThisReserve()
        { Assert.True(Harvest(Crop()).Success); Assert.AreEqual("Suspended", State()); Assert.False(Keeper.GetPart<BrainPart>().IsPersonallyHostileTo(Player)); Assert.AreEqual(0, CarriedCount("MarlrootClod")); }
        [Test] public void GrantedHarvestDoesNotCreateABreach()
        { Assert.True(Act("pay")); Assert.True(Harvest(Crop()).Success); Assert.AreEqual("Granted", State()); }
        [Test] public void HarvestBeyondKeeperSightLeavesUnknownCulprit()
        { Reserve.MoveEntity(Keeper, 25, 5); Assert.True(Harvest(Crop()).Success); Assert.AreEqual("Unknown", State()); }
        [Test] public void ActualOpaqueCoverPreventsWitnessEvenWhenPlayerSeesKeeper()
        {
            Reserve.MoveEntity(Keeper, 8, 5); var wall = Factory.CreateEntity("StoneWall"); Assert.True(Reserve.AddEntity(wall, 6, 5));
            Reserve.GetCell(8, 5).IsVisible = true;
            Assert.True(Harvest(Crop()).Success); Assert.AreEqual("Unknown", State());
        }
        [Test] public void CalmDoesNotBlindWitnessOrGrantPermission()
        { Keeper.GetPart<BrainPart>().PushGoal(new NoFightGoal(10, wander: false)); Assert.True(Harvest(Crop()).Success); Assert.AreEqual("Suspended", State()); }
        [Test] public void TwoGrainRestitutionRestoresCurrentBreachOnce()
        {
            Assert.True(Harvest(Crop()).Success); Give("Emberwheat", 3);
            Assert.True(Act("reconcile")); Assert.AreEqual("Granted", State()); Assert.AreEqual(1, CarriedCount("Emberwheat"));
            Assert.False(Act("reconcile")); Assert.AreEqual(1, CarriedCount("Emberwheat"));
        }
        [Test] public void StolenReserveTrayGoodsSuspendAccessAfterActualTransfer()
        {
            var item = Factory.CreateEntity("FireClay"); Assert.True(Tray.GetPart<ContainerPart>().AddItem(item));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(Tray, item), Player, Reserve).Success);
            Assert.AreEqual("Suspended", State()); Assert.AreEqual(1, CarriedCount("FireClay"));
        }
        [Test] public void FutureCropOnSameBoundBedRemainsClaimed()
        {
            var first = Crop(); Reserve.RemoveEntity(first); var future = Crop();
            Assert.True(Harvest(future).Success); Assert.AreEqual("Suspended", State());
        }
        [Test] public void RepairAloneDoesNotTellKeeper_CookAcknowledgesThenPlayerRelays()
        {
            RepairPan(); Assert.AreEqual("Unknown", State()); Assert.True(Introduce()); Assert.AreEqual("Unknown", State());
            MovePlayer(Reserve); Assert.True(Act("introduction")); Assert.AreEqual("Granted", State()); Assert.AreEqual(40, TradeSystem.GetDrams(Player));
        }
        [Test] public void MereRepairedFlagWithoutCommittedCauseDoesNotEarnIntroduction()
        { MovePlayer(Kitchen); Pan.GetPart<RepairablePart>().Repaired = true; Assert.False(Introduce()); }
    }

    public sealed class ConnectedReserveThrowAfterAction : Part
    {
        public override bool HandleEvent(GameEvent e)
        { if (e.ID == "AfterInventoryAction") throw new InvalidOperationException("reserve rollback counter"); return true; }
    }
}
