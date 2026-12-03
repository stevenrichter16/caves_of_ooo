using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    // Controlled geometry, electrical supply and starting XP. All player actions,
    // liquid owners, conductivity, damage and elapsed time come from the game.
    public sealed class DesignLabHydromancyCrossingTests : FiftyWorldFixture
    {
        const string Root = "HydromancySkill";
        const string Breeze = "Hydromancy_DryingBreeze";
        const string Conjure = "Hydromancy_ConjureWater";
        const int FilmTurns = 4;
        const BindingFlags StaticPrivate = BindingFlags.NonPublic | BindingFlags.Static;
        static readonly FieldInfo Rules = typeof(TileReactionSystem).GetField("_reactions", StaticPrivate);
        static readonly FieldInfo Initialized = typeof(TileReactionSystem).GetField("<IsInitialized>k__BackingField", StaticPrivate);
        List<TileReactionSystem.TileReaction> previousRules;
        bool previousInitialized;
        int inputs, start, startHp;
        SkillsPart Skills => Actor.GetPart<SkillsPart>();
        int Hp => Actor.GetStatValue("Hitpoints");

        [SetUp]
        public void PrepareComparison()
        {
            previousRules = new List<TileReactionSystem.TileReaction>((List<TileReactionSystem.TileReaction>)Rules.GetValue(null));
            previousInitialized = TileReactionSystem.IsInitialized;
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json")));
            SkillRegistry.ResetForTests();
            Assert.True(TileReactionSystem.IsInitialized);
            // Same two levels of setup XP on every arm, including banking both points.
            Actor.GetStat("Experience").BaseValue = LevelingSystem.XPToNextLevel(1) + LevelingSystem.XPToNextLevel(2);
            LevelingSystem.CheckLevelUp(Actor, Zone);
            Assert.AreEqual(2, Actor.GetStatValue("SP"));
            Assert.False(Skills.HasSkill(Root));
            Clock.AddEntity(Actor);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            start = Clock.TickCount;
            startHp = Hp;
            inputs = 0;
        }

        [TearDown]
        public void RestoreRules()
        {
            TileReactionSystem.ResetForTests();
            ((List<TileReactionSystem.TileReaction>)Rules.GetValue(null)).AddRange(previousRules);
            Initialized.SetValue(null, previousInitialized);
            SkillRegistry.ResetForTests();
        }

        void Learn(string power)
        {
            Assert.True(BuySkillAction.Execute(Actor, Root, expectedCost: 1).Succeeded);
            Assert.AreEqual(1, Actor.GetStatValue("SP"));
            Assert.True(BuySkillAction.Execute(Actor, power, expectedCost: 1).Succeeded);
            Assert.True(Skills.HasSkill(power));
            Assert.Zero(Actor.GetStatValue("SP"));
        }

        void Room(int left, int top, int right, int bottom)
        {
            for (int x = left; x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                var cell = Zone.GetCell(x, y);
                cell.IsVisible = cell.Explored = true;
                if (x == left || x == right || y == top || y == bottom) Place("StoneWall", x, y);
            }
        }

        // Same scheduler, material and floor boundary order as EndTurnAndProcess.
        void Pay(string action)
        {
            Assert.AreSame(Actor, Clock.CurrentActor);
            int before = Clock.TickCount;
            Clock.EndTurn(Actor, Zone);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            MaterialSimSystem.TickMaterialEntities(Zone);
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            inputs++;
            Assert.Greater(Clock.TickCount, before);
            TestContext.WriteLine($"WATERWORKS action={action} t={Clock.TickCount} pos={Zone.GetEntityPosition(Actor)} hp={Hp} crossingWater={Zone.TileState.CoatingTurns(11, 10, "water")} crossingCharge={Zone.TileState.Charge(11, 10)}");
        }

        void Step(int dx, int dy)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var move = MovementSystem.TryMoveDetailed(Actor, Zone, dx, dy);
                if (move.Moved) { Pay($"step({dx},{dy})"); return; }
                Assert.True(Actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true, "unexpected blocked footing");
                Pay("movement input spent while incapacitated");
            }
            Assert.Fail("movement never reopened during the bounded crossing");
        }

        void Cast(string power, string command, int range)
        {
            Assert.True(Skills.TryRouteSkillCommand(command, Zone, new System.Random(29), 1, 0,
                Zone.GetEntityCell(Actor), null, range, out _));
            var ability = Actor.GetPart<ActivatedAbilitiesPart>().GetAbility(Skills.GetSkill(power).ActivatedAbilityID);
            Assert.Greater(ability.CooldownRemaining, 0);
            TestContext.WriteLine($"WATERWORKS cast={command} t={Clock.TickCount} cooldown={ability.CooldownRemaining} crossingChargeBeforeSettlement={Zone.TileState.Charge(11, 10)}");
            Pay(command);
        }

        [TestCase("direct", false)] [TestCase("wait one", false)] [TestCase("breeze", false)]
        [TestCase("direct", true)] [TestCase("wait one", true)] [TestCase("wait for dry", true)]
        [TestCase("dry bypass", true)] [TestCase("breeze", true)]
        public void TravelerCrossesAnInitiallyChargedTemporaryFilm(string policy, bool continuousSupply)
        {
            Room(9, 7, 13, 11);
            Place("StoneWall", 11, 9); // straight crossing at y=10, dry bypass at y=8
            if (continuousSupply)
            {
                // A test installation of the shipped per-round source component.
                // Its off-walkway pipe can feed only conductive neighbors.
                Place("CopperPipe", 11, 11).AddPart(new TileStateSourcePart { Charge = 1 });
            }
            Zone.TileState.WriteCoating(11, 10, "water", FilmTurns);
            Zone.TileState.AddCharge(11, 10, 1);
            if (policy == "breeze")
            {
                Learn(Breeze);
                Cast(Breeze, "CommandDryingBreeze", Hydromancy_DryingBreeze.RADIUS);
                Assert.False(Zone.TileState.HasCoating(11, 10, "water"));
            }
            else if (policy == "wait one") Pay("wait off film");
            else if (policy == "wait for dry")
            {
                for (int i = 0; i < FilmTurns && Zone.TileState.HasCoating(11, 10, "water"); i++) Pay("wait for dry");
                Assert.False(Zone.TileState.HasCoating(11, 10, "water"));
            }
            int crossingEntryHp = Hp;
            if (policy == "dry bypass")
            {
                Step(0, -1); Step(1, -1); Step(1, 1); Step(0, 1);
            }
            else
            {
                Step(1, 0);
                TestContext.WriteLine($"WATERWORKS first landing tick={Clock.TickCount} hp={crossingEntryHp}->{Hp} electrified={Actor.HasEffect<ElectrifiedEffect>()}");
                Step(1, 0);
            }
            Assert.AreEqual((12, 10), Zone.GetEntityPosition(Actor));
            TestContext.WriteLine($"CROSSING policy={policy} continuousSupply={continuousSupply} inputs={inputs} duration={Clock.TickCount-start} hp={startHp}->{Hp} SP={Actor.GetStatValue("SP")}");
            if (policy == "direct" || policy == "wait one" && continuousSupply) Assert.Less(Hp, startHp);
            else Assert.AreEqual(startHp, Hp);
        }

        [TestCase("dry gap")] [TestCase("conjure")] [TestCase("pour")] [TestCase("throw water tonic")]
        public void ActualWaterActionsCompeteToConductAcrossOneDryCell(string policy)
        {
            Room(8, 7, 15, 13);
            var receiver = Place("CopperPipe", 12, 9);
            var isolated = Place("CopperPipe", 9, 8); // beyond the broad tonic footprint
            var flask = Flask(1);
            var tonic = Carry("WaterTonic");
            Assert.False(TilePropagationSystem.IsConductive(Zone, 12, 10));
            // Source (12,11) and receiver (12,9) have one empty square between
            // them. The traveler starts two squares west of that gap in every arm.
            if (policy == "conjure")
            {
                Learn(Conjure);
                Cast(Conjure, "CommandConjureWater", Hydromancy_ConjureWater.RANGE);
                var puddle = Zone.GetCell(12, 10).Objects.Single(e => e.BlueprintName == "WaterPuddle");
                Assert.AreEqual(120, puddle.GetPart<LiquidPoolPart>().Volume);
                Assert.AreEqual(ZoneTileState.Permanent, Zone.TileState.CoatingTurns(12, 10, "water"));
            }
            else if (policy == "pour")
            {
                Step(1, 0);
                Assert.True(Act(flask, Pour(flask, false, 12, 10)));
                Pay("pour one stocked dram");
                Assert.Zero(Units(flask));
                Assert.AreEqual(1, PoolUnits(12, 10));
            }
            else if (policy == "throw water tonic")
            {
                var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(tonic, 12, 10, new System.Random(29)), Actor, Zone);
                Assert.True(result.ActionCommitted, result.ErrorMessage);
                Pay("ordinary broad water tonic");
                Assert.False(Pack.Contains(tonic));
            }
            else Pay("leave gap dry");
            bool connected = TilePropagationSystem.IsConductive(Zone, 12, 10);
            int receiverPeak = 0, isolatedPeak = 0;
            // Observe the real write before the reaction consumes the wave. Use
            // the normal full resolution pass exactly once for the fixture pulse.
            Zone.TileState.OnCellChanged += (x, y) =>
            {
                if (x == 12 && y == 9) receiverPeak = Math.Max(receiverPeak, Zone.TileState.Charge(x, y));
                if (x == 9 && y == 8) isolatedPeak = Math.Max(isolatedPeak, Zone.TileState.Charge(x, y));
            };
            Zone.TileState.AddCharge(12, 11, 1);
            ZoneTileStateSystem.ResolveWorld(Zone);
            TestContext.WriteLine($"CIRCUIT policy={policy} inputs={inputs} duration={Clock.TickCount-start} hp={startHp}->{Hp} SP={Actor.GetStatValue("SP")} flask={Units(flask)} tonic={Pack.Contains(tonic)} gapWater={Zone.TileState.CoatingTurns(12, 10, "water")} peak={receiverPeak} afterReaction={Zone.TileState.Charge(12, 9)} isolatedPeak={isolatedPeak}");
            Assert.AreEqual((12, 9), Zone.GetEntityPosition(receiver));
            Assert.AreEqual((9, 8), Zone.GetEntityPosition(isolated));
            Assert.AreEqual(policy != "dry gap", connected, "actual pre-pulse conductivity at the break");
            Assert.AreEqual(connected, receiverPeak > 0, "live downstream receiver reacted to the native wave");
            Assert.Zero(isolatedPeak);
            Assert.AreEqual(policy == "pour" ? 0 : 1, Units(flask));
        }
    }
}
