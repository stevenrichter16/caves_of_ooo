using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    // Controlled room, pulse, two levels of XP and carried liquids. The owner
    // enters the real pool; the fixture never assigns acid, Wet, stun or damage.
    public sealed class DesignLabRinseShockTests : FiftyWorldFixture
    {
        const string Breeze = "Hydromancy_DryingBreeze";
        const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        static readonly FieldInfo Rules = typeof(TileReactionSystem).GetField("_reactions", PrivateStatic);
        static readonly FieldInfo Initialized = typeof(TileReactionSystem).GetField("<IsInitialized>k__BackingField", PrivateStatic);
        List<TileReactionSystem.TileReaction> oldRules;
        bool wasInitialized;
        Entity water, brine, torch;
        RinseShockWitness witness;
        string policy;
        int start, actions, blockedInputs;
        float Moisture => Actor.GetEffect<WetEffect>()?.Moisture ?? 0f;
        int Acid => Actor.GetEffect<LiquidCoveredEffect>() is LiquidCoveredEffect coat && coat.LiquidId == "acid" ? coat.Amount : 0;
        int Hp => Actor.GetStatValue("Hitpoints");

        [SetUp] public void OpenRoom()
        {
            oldRules = new List<TileReactionSystem.TileReaction>((List<TileReactionSystem.TileReaction>)Rules.GetValue(null));
            wasInitialized = TileReactionSystem.IsInitialized;
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json")));
            SkillRegistry.ResetForTests();
            Assert.True(TileReactionSystem.IsInitialized);
            for (int x=9; x<=14; x++)
            for (int y=8; y<=11; y++)
            {
                Zone.GetCell(x,y).IsVisible = Zone.GetCell(x,y).Explored = true;
                if (x==9 || x==14 || y==8 || y==11) Place("StoneWall",x,y);
            }
            Place("AcidPool",11,10);
            Place("CopperPipe",12,10);
            water=Flask(2); brine=Flask(12,"brine"); torch=Carry("Torch");
            Actor.GetStat("Experience").BaseValue = LevelingSystem.XPToNextLevel(1) + LevelingSystem.XPToNextLevel(2);
            LevelingSystem.CheckLevelUp(Actor,Zone);
            Assert.AreEqual(2, Actor.GetStatValue("SP"));
            Assert.Zero(Actor.GetStatValue("ElectricResistance"));
            witness=new RinseShockWitness();
            Actor.AddPart(witness);
            Clock.AddEntity(Actor);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            start=Clock.TickCount; actions=blockedInputs=0;
        }

        [TearDown] public void RestoreContent()
        {
            TileReactionSystem.ResetForTests();
            ((List<TileReactionSystem.TileReaction>)Rules.GetValue(null)).AddRange(oldRules);
            Initialized.SetValue(null,wasInitialized);
            SkillRegistry.ResetForTests();
        }

        void Receipt(string phase)
        {
            var shock=Actor.GetEffect<ElectrifiedEffect>();
            var cell=Zone.GetEntityCell(Actor);
            TestContext.Out.WriteLine("RINSE_SHOCK " + JsonConvert.SerializeObject(new {
                policy,phase,tick=Clock.TickCount,elapsed=Clock.TickCount-start,actions,blockedInputs,
                skippedByScheduler=witness.Ends-actions,cell.X,cell.Y,hp=Hp,acid=Acid,wet=Moisture,
                charge=shock?.Charge??0, duration=shock?.Duration??0, stunned=Actor.HasEffect<StunnedEffect>(),
                water=Units(water),brine=Units(brine),fuel=torch.GetPart<FuelPart>().FuelMass,sp=Actor.GetStatValue("SP"),
                electric=witness.Electric.ToArray(),lightning=witness.Lightning.ToArray()
            }));
        }

        // InputHandler.EndTurnAndProcess order. The room gets one external
        // unit of current at the fourth player input on every route.
        void Pay(string action, bool pulse=false)
        {
            Assert.AreSame(Actor,Clock.CurrentActor);
            actions++;
            Clock.EndTurn(Actor,Zone);
            Assert.AreSame(Actor,Clock.ProcessUntilPlayerTurn());
            MaterialSimSystem.TickMaterialEntities(Zone);
            int hpBeforeFloor=Hp;
            if (pulse)
            {
                Assert.AreEqual(4,actions);
                Assert.AreEqual(40,Clock.TickCount-start,"all routes meet the single pulse at the same paid time");
                Assert.IsNull(Actor.GetEffect<ElectrifiedEffect>());
                Assert.True(TilePropagationSystem.IsConductive(Zone,12,10));
                Assert.False(Zone.TileState.HasCoating(12,10,"water"));
                Receipt("immediately before dry conductor pulse");
                Zone.TileState.AddCharge(12,10,1);
            }
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            if (pulse) Assert.AreEqual(Zone.GetEntityPosition(Actor)==(12,10)?4:0,hpBeforeFloor-Hp,"immediate HP loss, before any later status tick");
            Receipt(action);
        }

        void Step(int dx,int dy,bool pulse=false)
        {
            var move=MovementSystem.TryMoveDetailed(Actor,Zone,dx,dy);
            Assert.True(move.Moved, "expected legal position before the initial pulse");
            Pay($"step {dx},{dy}",pulse);
        }

        void Rinse()
        {
            string row=Choice(water,"RinseAcid|",a=>a.Command.Split('|')[8]==Id(Actor));
            Assert.False(Actions(brine).Any(a=>AcidRinseActions.IsCommand(a.Command)));
            int acid=Acid;
            Assert.Greater(acid,0);
            Assert.True(Act(water,row));
            Assert.AreEqual(Math.Max(0,acid-AcidRinseActions.MaximumAmount),Acid);
            Assert.AreEqual(1f,Moisture);
            Assert.Zero(Units(water)); Assert.AreEqual("",water.GetPart<LiquidVesselPart>().LiquidId);
            Receipt("rinse committed before its paid round");
            Pay("rinse self");
        }

        void Dry()
        {
            Assert.Greater(Moisture,.2f);
            Assert.True(Actor.GetPart<SkillsPart>().TryRouteSkillCommand("CommandDryingBreeze",Zone,
                new System.Random(65),1,0,Zone.GetEntityCell(Actor),null,Hydromancy_DryingBreeze.RADIUS,out _));
            Assert.IsNull(Actor.GetEffect<WetEffect>());
            Pay("drying breeze");
        }

        [TestCase("rinse and wait")] [TestCase("rinse and dry")] [TestCase("wait without rinsing")]
        [TestCase("rinse and bypass")] [TestCase("leave acid immediately")] [TestCase("avoid both")]
        public void SameFourthInputPulseUsesActualMoistureOnArrival(string route)
        {
            policy=route;
            // The wait and Breeze arms own precisely the same purchases, so
            // the timed comparison changes only the input after the rinse.
            if (route=="rinse and wait" || route=="rinse and dry")
            {
                Assert.True(BuySkillAction.Execute(Actor,"HydromancySkill",expectedCost:1).Succeeded);
                Assert.True(BuySkillAction.Execute(Actor,Breeze,expectedCost:1).Succeeded);
                Assert.Zero(Actor.GetStatValue("SP"));
            }
            bool rinse=route.StartsWith("rinse",StringComparison.Ordinal);
            bool direct=route=="rinse and wait" || route=="rinse and dry" || route=="wait without rinsing";
            int initialHp=Hp;
            Receipt("departure");
            Step(1,route=="avoid both"?-1:0);
            if (route=="avoid both") Assert.Zero(Acid);
            else Assert.Greater(Acid,0,"stepping into the original pool physically coated the traveler");

            if (rinse) Rinse();
            else if (direct) Pay("no rinse; wait for natural acid evaporation");
            else Step(1,route=="avoid both"?0:-1);

            if (route=="rinse and dry") Dry();
            else if (direct) Pay("wait on the same footing");
            else if (rinse) Step(1,-1);
            else Step(1,1);

            int beforePulseHp=Hp;
            if (direct) Step(1,0,true);
            else if (rinse) Step(1,1,true);
            else Pay("at the dry exit",true);
            // The initial floor reaction and its stored status are observable
            // before the next BeginTakeAction can deal any lightning damage.
            Assert.Zero(witness.Lightning.Count);
            if (direct)
            {
                var shock=Actor.GetEffect<ElectrifiedEffect>();
                Assert.NotNull(shock);
                CollectionAssert.AreEqual(new[]{4},witness.Electric);
                bool wet=route=="rinse and wait";
                Assert.AreEqual(wet,Moisture>.2f);
                Assert.AreEqual(wet?2f:1f,shock.Charge);
                Assert.AreEqual(wet?3:2,shock.Duration);
            }
            else
            {
                Assert.Zero(witness.Electric.Count);
                Assert.IsNull(Actor.GetEffect<ElectrifiedEffect>());
                Assert.AreEqual(beforePulseHp,Hp);
            }
            for(int i=0;i<8 && (Actor.HasEffect<ElectrifiedEffect>() || Actor.HasEffect<StunnedEffect>()
                || Zone.GetEntityPosition(Actor)!=(13,10));i++)
            {
                if (Zone.GetEntityPosition(Actor)==(13,10)) { Pay("observe at dry exit"); continue; }
                var move=MovementSystem.TryMoveDetailed(Actor,Zone,1,0);
                if (!move.Moved)
                {
                    Assert.True(Actor.GetPart<StatusEffectsPart>().IsActionBlocked(), "only a genuine impairment may spend this movement input");
                    blockedInputs++;
                }
                Pay(move.Moved?"step off conductor":"blocked exit input");
            }
            Assert.AreEqual((13,10),Zone.GetEntityPosition(Actor)); Assert.IsNull(Actor.GetEffect<ElectrifiedEffect>());
            Assert.False(Actor.HasEffect<StunnedEffect>());
            if (direct)
            {
                Assert.IsNotEmpty(witness.Lightning);
                Assert.That(witness.Lightning,Is.All.EqualTo(route=="rinse and wait"?4:2));
            }
            else Assert.IsEmpty(witness.Lightning);
            Assert.AreEqual(rinse?0:2,Units(water)); Assert.AreEqual(12,Units(brine));
            if (route=="avoid both") Assert.AreEqual(initialHp,Hp);
            Receipt("settled at same dry exit");
        }

        // Read-only observer. Damage carries its original literal attribute
        // through resistance and TakeDamage (Electric burst versus Lightning tick).
        sealed class RinseShockWitness : Part
        {
            public int Ends;
            public readonly List<int> Electric=new List<int>(),Lightning=new List<int>();
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID=="EndTurn") Ends++;
                if (e.ID=="TakeDamage" && e.GetParameter<Damage>("Damage") is Damage hit)
                {
                    if (hit.HasAttribute("Electric")) Electric.Add(hit.Amount);
                    if (hit.HasAttribute("Lightning")) Lightning.Add(hit.Amount);
                }
                return true;
            }
        }
    }
}
