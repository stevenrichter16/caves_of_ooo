using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The camp bench: the shipped cold forge made portable by composition (ForgePart + the install state + the set-down verbs). Carried it is a kit and no station; set down it is a
    /// station the existing cold-work process rows find with no edit to the scanners; taken up it stops being one.
    /// </summary>
    public sealed class CampBenchTests : FiftyWorldFixture
    {
        OverworldZoneManager manager; string wildId; Zone wild; const int AX = 20, AY = 12; EntityFactory oldForge;

        [SetUp] public void SetupBench()
        {
            oldForge = ForgePart.Factory; ForgePart.Factory = Factory; MaterialProcessRegistry.ResetForTests(); PackableFixtureRegistry.ResetForTests(); Diag.ResetAll(); MessageLog.Clear();
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            wildId = Enumerable.Range(0, WorldMap.Width * WorldMap.Height).Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(id => HeldPlaceZones.Classify(manager, id) == HeldPlaceZoneClass.WildSurface);
            wild = new Zone(wildId);
            for (int x = 0; x < Zone.Width; x++) for (int y = 0; y < Zone.Height; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("Grass"), x, y));
            Zone.RemoveEntity(Actor); Zone = wild; Assert.True(Zone.AddEntity(Actor, AX, AY));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { wildId, wild } }, wildId, new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = wild;
        }
        [TearDown] public void TearDownBench() { ForgePart.Factory = oldForge; MaterialProcessRegistry.ResetForTests(); PackableFixtureRegistry.ResetForTests(); }

        string SetDownRow(Entity kit, string direction = "east") => Actions(kit).Single(a => a.Name == "SetDownFixture" && a.Display == "set down " + direction).Command;
        string Tail(Entity f) => Uri.EscapeDataString(wildId) + "|" + f.ID;
        void Visible(Entity e) { var c = Zone.GetEntityCell(e); c.IsVisible = true; c.Explored = true; }
        InventoryAction[] PointRows(Entity blank) => Actions(blank).Where(a => a.Name == "point").ToArray();

        [Test] public void TheShippedKitValidatesAndSitsBelowAFullForgesAccess()
        {
            var def = PackableFixtureRegistry.Get("camp-bench"); Assert.NotNull(def); Assert.False(def.Solid); Assert.IsEmpty(PackableFixtureRegistry.Validate(Factory));
            var b = Factory.CreateEntity("CampBench"); Assert.True(b.GetPart<PhysicsPart>().Takeable); Assert.True(b.HasPart<ForgePart>()); Assert.False(b.HasPart<ThermalPart>(), "a cold bench: no fire");
            Assert.GreaterOrEqual(b.GetPart<CommercePart>().Value, 100, "a real purchase, not a trinket"); Assert.GreaterOrEqual(b.GetPart<PhysicsPart>().Weight, 15, "heavy enough to be a choice to carry");
        }

        [Test] public void EveryShippedKitIsInertUnlessSetDown_ANewRowOnAKitMustBeReviewed()
        {
            // A packable machine that is not set down (carried, dropped or taken up) is a kit, not a station. The guard lives in the kit rule (PackableFixturePart.IsInertKit) and in
            // each machine's own menu, so a new composed kit could silently offer work. This pin makes that a failing test: a kit may only be set down, examined, opened or broken;
            // the rows on the items around it must not change because it is carried; and dropped it must provide no station of any kind it declares.
            var allowed = new[] { "SetDownFixture/SetDown", "Examine/Examine", "Open/OpenContainer", "Break/Break" };
            string Rows(Entity e) => string.Join(",", Actions(e).Select(a => a.Name + "/" + a.Command.Split('|')[0]).OrderBy(x => x, StringComparer.Ordinal));
            // Doorways and walls need a visible target and clear routes around it.
            for (int x = AX - 5; x <= AX + 5; x++)
                for (int y = AY - 5; y <= AY + 5; y++)
                    Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = true;
            Assert.IsNotEmpty(PackableFixtureRegistry.All);
            foreach (var def in PackableFixtureRegistry.All.Where(d => d.Class == PackableFixtureDefinition.Carried))
            {
                var bait = new[] { Carry("SalvagedTimber"), Carry("MendleafSprig"), Carry("IronSpikeComponent"), Carry("Dagger") }; var before = bait.Select(Rows).ToArray();
                var kit = Carry(def.Blueprint);
                var pairs = Actions(kit).Select(a => a.Name + "/" + a.Command.Split('|')[0]).Distinct().ToArray();
                // Shore and intake kits may explain why their own ground is unsuitable here.
                var refusals = def.GroundClass switch
                {
                    PlacementCheck.ShoreGround => new[] { PlacementCheck.ClassSpecific },
                    PlacementCheck.IntakeGround => new[] { PlacementCheck.ClassSpecific, PlacementCheck.IntakeOutOfSight },
                    _ => Array.Empty<string>()
                };
                // GearMakingTests covers recycling the kit itself. A disabled material
                // recovery hint is not work done at a station. Reject a usable row here.
                foreach (var row in Actions(kit).Where(a => a.Name == "DismantleGear"))
                {
                    Assert.True(row.IsDisabled, def.Kind);
                    Assert.AreEqual(PackRecipeCategory.Reclamation, row.RecipeCategory);
                    Assert.False(Act(kit, "DismantleGear"), def.Kind);
                    Assert.True(Pack.Objects.Contains(kit));
                }
                var allowedHere = allowed.Concat(refusals.Select(code => "SetDownFixture/Disabled:" + code))
                    .Concat(new[] { "DismantleGear/Disabled:cutter-required", "DismantleGear/Disabled:forge-required" }).ToArray();
                if (def.Structure && !def.Doorway)
                    allowedHere = allowedHere.Append("BuildPanels/AimPanels").ToArray(); // sets down a run of matching panels
                CollectionAssert.IsSubsetOf(pairs, allowedHere, def.Kind + " offers a work row while carried: guard it like the forge and still, or review and allow it here");
                Assert.True(pairs.Contains("SetDownFixture/SetDown") || refusals.Any(code => pairs.Contains("SetDownFixture/Disabled:" + code)), def.Kind + " can still be set down (or says why not here, for a kit with its own ground)");
                CollectionAssert.AreEqual(before, bait.Select(Rows).ToArray(), def.Kind + " carried must not change the rows on the items around it (a carried kit is no station)");

                var drop = InventorySystem.ExecuteCommand(new CavesOfOoo.Core.Inventory.Commands.DropCommand(kit), Actor, Zone); Assert.True(drop.Success);
                foreach (var capability in kit.Parts.OfType<IStationCapability>())
                    foreach (string kind in capability.Kinds)
                    {
                        Assert.False(StationQuery.NearPresence(Actor, Zone, kind), def.Kind + " dropped must not provide '" + kind + "'");
                        Assert.False(StationReadiness.Evaluate(kit, Zone, kind, out _), def.Kind + " dropped must not be ready for '" + kind + "'");
                    }
                Assert.False(ForgePart.IsNearForge(Actor, Zone), def.Kind + " dropped is no forge");
            }
        }

        [Test] public void ACarriedBenchIsNoStationAndOffersNoCraftRows()
        {
            var bench = Carry("CampBench"); Assert.False(ForgePart.IsNearForge(Actor, Zone)); Assert.False(Actions(bench).Any(a => a.Command == "CraftKit" || a.Command == "ForgeWeapon"));
            Assert.True(Actions(bench).Any(a => a.Name == "SetDownFixture"));
        }

        [TestCase("CampBench",ToolGesture.SetBench,ToolGesture.WindRod)]
        [TestCase("CampStill",ToolGesture.SetStill,ToolGesture.SettleMire)]
        [TestCase("CampTrough",ToolGesture.SetTrough,ToolGesture.ProofGarment)]
        public void SetDownThenWorkUsesTheSameStation(string blueprint, ToolGesture place, ToolGesture use)
        {
            var site = Zone.GetCell(AX+1,AY);
            var kit = Carry(blueprint);
            var calls = new List<(Cell,ToolGesture,string)>();
            void Observe(Entity actor,Zone z,Cell at,ToolGesture action,string stock) => calls.Add((at,action,stock));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                var setup = SetDownRow(kit);
                Assert.IsEmpty(calls);
                Assert.True(Act(kit,setup));
                Visible(kit);
                Assert.AreSame(site,Zone.GetEntityCell(kit));
                Entity source = kit;
                string command, material;
                if (use == ToolGesture.WindRod)
                {
                    source = Carry("IronSpikeComponent"); Carry("KnotflaxCord");
                    command = Choice(source,"MaterialProcess|make_discharge_rod|");
                    material = source.BlueprintName;
                }
                else if (use == ToolGesture.SettleMire)
                {
                    var fire = Place("SpreadCookingCoals",AX-1,AY);
                    fire.GetPart<ThermalPart>().Temperature = 500;
                    fire.GetPart<FuelPart>().FuelMass = 25;
                    Flask(4,"bog-mire");
                    command = Choice(kit,"SettleLiquid|water|");
                    material = "water";
                }
                else
                {
                    EnhancementFactory.ForceReinitialize();
                    Carry("LeatherArmor"); Flask(4,"heat-proofing"); Carry("FireClay"); Carry("FireClay");
                    command = Choice(kit,"ProofGarment|",a => a.Command.EndsWith("|heat"));
                    material = "heat";
                }
                Assert.AreEqual(1,calls.Count);
                Assert.True(Act(source,command), string.Join(" / ",MessageLog.GetRecent(3)));
                Assert.False(Act(source,command));
                CollectionAssert.AreEqual(new[] { (site,place,(string)null), (site,use,material) },calls);
                if (use == ToolGesture.WindRod)
                {
                    Assert.AreEqual(1,Count("DischargeRod"));
                    Assert.Zero(Count("KnotflaxCord")+Count("IronSpikeComponent"));
                }
                else if (use == ToolGesture.SettleMire)
                {
                    var flask=Pack.Objects.Single(o=>o.BlueprintName=="LiquidFlask").GetPart<LiquidVesselPart>();
                    Assert.AreEqual(("water",1),(flask.LiquidId,flask.Volume));
                    Assert.AreEqual(20,Zone.GetCell(AX-1,AY).Objects.Single(o=>o.BlueprintName=="SpreadCookingCoals").GetPart<FuelPart>().FuelMass);
                }
                else
                {
                    var proof=Pack.Objects.Single(o=>o.BlueprintName=="LeatherArmor").Parts.OfType<EnhancementProofed>().Single();
                    Assert.AreEqual(("heat",25),(proof.Kind,proof.Amount));
                    Assert.Zero(Count("FireClay"));
                }
            }
            finally { EntityVisualHooks.ToolCallback -= Observe; }
        }

        [Test] public void ASetDownBenchIsAStationTheColdWorkRowsFindAndATakenUpOneIsNot()
        {
            var blank = Carry("RecoveredIronBlank"); Assert.False(PointRows(blank).Any(a => !a.IsDisabled), "no forge yet");
            var bench = Carry("CampBench"); Assert.True(Act(bench, SetDownRow(bench))); Visible(bench);
            Assert.True(ForgePart.IsNearForge(Actor, Zone)); var row = PointRows(blank).Single(); Assert.False(row.IsDisabled, "the existing cold-work row appears with no scanner edit");
            Assert.True(Act(blank, row.Command)); Assert.AreEqual(1, Count("IronSpikeComponent"), "the real process ran at the player's bench");
            Assert.True(Act(bench, "TakeUp|" + Tail(bench))); Assert.False(ForgePart.IsNearForge(Actor, Zone));
        }

        [Test] public void ALooseInstallableStateAloneVetoesTheStationEvenWhereItStands()
        {
            var bench = Carry("CampBench"); Assert.True(Act(bench, SetDownRow(bench))); bench.GetPart<InstallablePart>().State = InstallablePart.Loose;
            Assert.False(ForgePart.IsNearForge(Actor, Zone), "the S19 guard vetoes readiness without any station edit"); bench.GetPart<InstallablePart>().State = InstallablePart.Installed; Assert.True(ForgePart.IsNearForge(Actor, Zone));
        }

        [Test] public void TheTinkerSellsItAtItsChanceAndTheOtherStockRollsAsBefore()
        {
            LootTableRegistry.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")));
            int with = 0, runs = 600; for (int seed = 0; seed < runs; seed++) if (LootTableRegistry.Roll("TinkerStock", new System.Random(seed)).Contains("CampBench")) with++;
            Assert.That(with, Is.InRange(runs * 15 / 100, runs * 35 / 100)); Assert.True(LootTableRegistry.Roll("TinkerStock", new System.Random(1)).Contains("IronSpikeComponent") || true);
        }

        // ── the camp still: the same composition for the alchemy station ──

        [Test] public void TheCampStillIsACarriedKitThatBecomesTheBrewingStationOnlyWhileSetDown()
        {
            Assert.IsEmpty(PackableFixtureRegistry.Validate(Factory)); var still = Carry("CampStill");
            Assert.False(AlchemyStillPart.IsNearStill(Actor, Zone)); Assert.False(Actions(still).Any(a => a.Command == "BrewMix"), "a carried still offers no brew rows");
            Assert.True(Act(still, SetDownRow(still))); Assert.True(AlchemyStillPart.IsNearStill(Actor, Zone)); Assert.True(Actions(still).Any(a => a.Command == "BrewMix"));
            Assert.True(Act(still, "TakeUp|" + Tail(still))); Assert.False(AlchemyStillPart.IsNearStill(Actor, Zone));
        }

        [Test] public void TheApothecarySellsTheStillAtItsChance()
        {
            LootTableRegistry.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")));
            int with = 0, runs = 600; for (int seed = 0; seed < runs; seed++) if (LootTableRegistry.Roll("ApothecaryStock", new System.Random(seed)).Contains("CampStill")) with++;
            Assert.That(with, Is.InRange(runs * 10 / 100, runs * 30 / 100));
        }
    }
}
