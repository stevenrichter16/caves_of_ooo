using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class ComposableRiposteTests
    {
        FiftySecondCombatFixture f;Entity a,d;MeleeWeaponPart attack,sword;
        [SetUp] public void Setup()
        {
            f=new FiftySecondCombatFixture();a=f.Actor(x:11);d=f.Actor(new LongBlades_Deflect());
            attack=BladeDefense.FindLongBlade(a);sword=BladeDefense.FindLongBlade(d);
            attack.Attributes="TestWeapon";sword.PenBonus=3;
        }
        [TearDown] public void Cleanup()=>f.Dispose();
        void Learn(int rank=1)
        {var s=new LongBlades_Riposte();FiftySecondCombatFixture.Learn(d,s);s.Rank=rank;}
        internal sealed class Rolls : Random
        {
            readonly Queue<int> percent;
            public int Draws;
            public Rolls(params int[] rolls) {percent=new Queue<int>(rolls);}
            public override int Next(int max) {if(max!=100)return 0;Draws++;return percent.Count>0?percent.Dequeue():99;}
            public override int Next(int min,int max)=>max==21?10:min;
        }
        MeleeStrikeResult Strike(Rolls rng)=>CombatSystem.PerformSingleAttack(a,d,attack,true,f.Zone,rng);
        [TestCase(1,44,true)] [TestCase(1,45,false)] [TestCase(2,64,true)]
        [TestCase(2,65,false)] [TestCase(3,79,true)] [TestCase(3,80,false)]
        public void ConditionalRankBoundaries(int rank,int roll,bool counter)
        {
            Learn(rank);var rng=new Rolls(0,roll);Assert.AreEqual(MeleeStrikeOutcome.FullParry,Strike(rng).Outcome);
            Assert.AreEqual(counter?999:1000,a.GetStatValue("Hitpoints"));
            Assert.AreEqual(counter,d.GetPart<RiposteAllowancePart>().Spent);
        }
        [Test] public void FailedProcPreservesBudget_IssuedMissSpendsIt()
        {
            Learn();sword.HitBonus=-100;
            Strike(new Rolls(0,99));Assert.False(d.GetPart<RiposteAllowancePart>().Spent);
            Strike(new Rolls(0,0));Assert.True(d.GetPart<RiposteAllowancePart>().Spent);
            var rng=new Rolls(0,0);Strike(rng);Assert.AreEqual(1,rng.Draws,"Spent allowance skips proc RNG.");
            Assert.AreEqual(1000,a.GetStatValue("Hitpoints"));
        }
        [Test] public void RiposteWithoutSourceNeverRolls_EnGardeAloneIsSource()
        {
            Learn();d.GetPart<SkillsPart>().RemoveSkill(d.GetPart<LongBlades_Deflect>());
            var noSource=new Rolls(0,0);Strike(noSource);Assert.Zero(noSource.Draws);
            d.ApplyEffect(new EnGardeEffect(),d,f.Zone);Strike(new Rolls(0,0));
            Assert.True(d.GetPart<RiposteAllowancePart>().Spent);Assert.AreEqual(999,a.GetStatValue("Hitpoints"));
        }
        [Test] public void SkillRemovalAndReacquisitionDoesNotRefillAllowance()
        {
            Learn();Strike(new Rolls(0,0));var budget=d.GetPart<RiposteAllowancePart>();
            d.GetPart<SkillsPart>().RemoveSkill(d.GetPart<LongBlades_Riposte>());Learn();
            Assert.AreSame(budget,d.GetPart<RiposteAllowancePart>());Assert.True(budget.Spent);
        }
        [TestCase(true)] [TestCase(false)] public void CurrentSavePreservesAllowance(bool spent)
        {
            Learn();if(spent)Strike(new Rolls(0,0));
            var loaded=PartRoundTripHelper.RoundTripEntityViaTokenGraph(d);
            Assert.AreEqual(spent,loaded.GetPart<RiposteAllowancePart>().Spent);
        }
        [Test] public void OnlyScheduledOwnerCompletionResets_AfterItsEndEffects()
        {
            Learn();Strike(new Rolls(0,0));var budget=d.GetPart<RiposteAllowancePart>();
            var turns=new TurnManager();turns.AddEntity(d);turns.AddEntity(a);
            turns.EndTurn(d,f.Zone);Assert.True(budget.Spent,"Unscheduled EndTurn is not an owner boundary.");
            bool sawSpent=false;d.AddPart(new ComposableBladeAdversarialTests.DamageProbe{Callback=e=>{if(e.ID=="EndTurn")sawSpent=budget.Spent;}});
            turns.RestoreSavedState(0,true,d,new List<TurnManager.SavedTurnEntry>{new TurnManager.SavedTurnEntry{Entity=d,Energy=1000}});
            turns.EndTurn(d,f.Zone);Assert.True(sawSpent);Assert.False(budget.Spent);
            budget.Spent=true;turns.EndTurn(d,f.Zone);Assert.True(budget.Spent,"Duplicate completion cannot renew allowance.");
        }
        [Test] public void CounterMissCannotSpawnRejoinderOrBackswing()
        {
            Learn();sword.Attributes="LongBlades Cudgel";sword.HitBonus=-100;
            FiftySecondCombatFixture.Learn(d,new Cudgel_Backswing());
            attack.Attributes="Piercing";FiftySecondCombatFixture.Learn(a,new ShortBlades_Rejoinder());
            var rng=new Rolls(0,0,0,0,0);Strike(rng);
            Assert.AreEqual(2,rng.Draws,"Reaction follow-up gates run before RNG.");
        }
        [Test] public void BothSidesCanParryButCounterNeverCountersCounter()
        {
            Learn();FiftySecondCombatFixture.Learn(a,new LongBlades_Deflect());FiftySecondCombatFixture.Learn(a,new LongBlades_Riposte());
            attack.Attributes="LongBlades";var rng=new Rolls(0,0,0,0);Strike(rng);
            Assert.AreEqual(3,rng.Draws);Assert.True(d.GetPart<RiposteAllowancePart>().Spent);
            Assert.False(a.GetPart<RiposteAllowancePart>().Spent);Assert.AreEqual(1000,a.GetStatValue("Hitpoints"));
        }
    }

    public sealed class VisibleCombatContactTests
    {
        FiftySecondCombatFixture f;
        Entity player, east;
        MeleeWeaponPart incoming, reply;
        string Log => string.Join("\n", MessageLog.GetMessages());

        [SetUp] public void SetUp()
        {
            f = new FiftySecondCombatFixture();
            player = f.Actor();
            player.SetTag("Player");
            player.GetPart<RenderPart>().DisplayName = "you";
            east = f.Actor(x:11);
            east.GetPart<RenderPart>().DisplayName = "adder";
            incoming = BladeDefense.FindLongBlade(east);
            reply = BladeDefense.FindLongBlade(player);
            reply.PenBonus = 3;
            for (int y = 9; y <= 11; y++)
                for (int x = 9; x <= 11; x++)
                    f.Zone.GetCell(x,y).IsVisible = f.Zone.GetCell(x,y).Explored = true;
            MessageLog.Clear();
        }

        [TearDown] public void TearDown() => f.Dispose();

        Entity Neighbor(int x = 10, int y = 11, string name = "adder")
        {
            var other = f.Target(x,y);
            other.GetPart<RenderPart>().DisplayName = name;
            return other;
        }

        void Miss()
        {
            incoming.HitBonus = -100;
            CombatSystem.PerformSingleAttack(east,player,incoming,true,f.Zone,new ComposableRiposteTests.Rolls(0));
        }

        [TestCase("hit")] [TestCase("lethal")] [TestCase("miss")]
        public void MissAndAutomaticReplyIdentifyTheSameAttacker(string outcome)
        {
            var bystander = Neighbor();
            FiftySecondCombatFixture.Learn(player,new ShortBlades_Rejoinder());
            reply.Attributes = "Piercing";
            if (outcome == "lethal") east.GetStat("Hitpoints").BaseValue = 1;
            if (outcome == "miss") reply.HitBonus = -100;
            int before = CombatHistory.Count;
            Miss();
            Assert.AreEqual(before + 1, CombatHistory.Count);
            var record = CombatHistory.At(before);
            Assert.AreEqual(CombatChange.Miss, record.Facts[0].Kind);
            Assert.AreEqual("Rejoinder", record.Facts.Single(f => f.Kind == CombatChange.Counter).Text);
            StringAssert.Contains("adder (east) misses you!", Log);
            StringAssert.Contains("You (Rejoinder) " + (outcome == "miss" ? "miss" : "hit") + " adder (east)", Log);
            if (outcome == "lethal") StringAssert.Contains("adder (east) is killed by you!", Log);
            Assert.AreEqual(1000, bystander.GetStatValue("Hitpoints"));
            Assert.AreEqual(outcome == "miss" ? 1000 : outcome == "lethal" ? 0 : 999, east.GetStatValue("Hitpoints"));
            Assert.AreEqual(1000, player.GetStatValue("Hitpoints"));
            Assert.AreEqual(1, MessageLog.GetMessages().FindAll(m => m.Contains("(Rejoinder)")).Count);
        }

        [TestCase("no other")] [TestCase("unseen")] [TestCase("concealed")]
        [TestCase("different")] [TestCase("far")] [TestCase("removed")]
        public void NoDirectionWithoutASecondDisclosedNeighbor(string kind)
        {
            if (kind != "no other")
            {
                var other = Neighbor(10,kind == "far" ? 12 : 11,kind == "different" ? "frog" : "adder");
                if (kind == "unseen") f.Zone.GetCell(10,11).IsVisible = false;
                if (kind == "concealed") other.GetPart<RenderPart>().Visible = false;
                if (kind == "removed") f.Zone.RemoveEntity(other);
                if (kind == "far") f.Zone.GetCell(10,12).Explored = f.Zone.GetCell(10,12).IsVisible = true;
            }
            Miss();
            StringAssert.Contains("adder misses you!", Log);
        }

        [TestCase(true)] [TestCase(false)]
        public void HiddenAttackerGivesNeitherNameNorBearing(bool hideActor)
        {
            Neighbor();
            if (hideActor) east.GetPart<RenderPart>().Visible = false;
            else f.Zone.GetCell(11,10).IsVisible = false;
            incoming.HitBonus = -100;
            CombatSystem.PerformSingleAttack(east,player,incoming,true,f.Zone,new ComposableRiposteTests.Rolls(0),"[hand: secret]");
            StringAssert.DoesNotContain("secret", Log);
            StringAssert.DoesNotContain("adder", Log);
            StringAssert.DoesNotContain("east", Log);
            StringAssert.Contains("misses you!", Log);
        }

        [TestCase(false)] [TestCase(true)]
        public void AutomaticReplyCannotInspectAConcealedOpponent(bool resist)
        {
            FiftySecondCombatFixture.Learn(player,new ShortBlades_Rejoinder());
            reply.Attributes = "Piercing";
            east.GetPart<RenderPart>().Visible = false;
            if (resist) east.GetPart<ArmorPart>().AV = 100;
            Miss();
            StringAssert.Contains("You (Rejoinder) hit something",Log);
            StringAssert.DoesNotContain("adder",Log);
            StringAssert.DoesNotContain(" in the ",Log);
            StringAssert.DoesNotContain("HP remaining",Log);
            Assert.AreEqual(resist ? 1000 : 999,east.GetStatValue("Hitpoints"));
        }

        [Test]
        public void OnlyDisclosedFootprintContactsCountAndOneWideActorNeverDuplicatesItself()
        {
            f.Zone.RemoveEntity(east);
            east.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;0,1;0,2" });
            Assert.True(f.Zone.AddEntity(east,11,9));
            f.Zone.GetCell(11,9).IsVisible = false;
            Miss();
            StringAssert.Contains("adder misses you!", Log);
            Neighbor();
            MessageLog.Clear();
            Miss();
            StringAssert.Contains("adder (east) misses you!", Log);
            StringAssert.DoesNotContain("northeast", Log);
        }

        [Test]
        public void ParryAndRiposteKeepTheirOwnOriginAndAllowance()
        {
            Neighbor();
            FiftySecondCombatFixture.Learn(player,new LongBlades_Deflect());
            FiftySecondCombatFixture.Learn(player,new LongBlades_Riposte());
            var rolls = new ComposableRiposteTests.Rolls(0,0);
            var result = CombatSystem.PerformSingleAttack(east,player,incoming,true,f.Zone,rolls);
            Assert.AreEqual(MeleeStrikeOutcome.FullParry,result.Outcome);
            StringAssert.Contains("You parry adder (east)'s strike.",Log);
            StringAssert.Contains("adder (east)",MessageLog.GetMessages().Find(m => m.Contains("Riposte")));
            // Deflect, Riposte, then the ordinary Cutting bleed roll.
            Assert.AreEqual(3,rolls.Draws);
            Assert.True(player.GetPart<RiposteAllowancePart>().Spent);
        }

        [TestCase(true)] [TestCase(false)]
        public void SeeingADuplicateCannotChangeTheRolls(bool duplicate)
        {
            if (duplicate) Neighbor();
            FiftySecondCombatFixture.Learn(player,new LongBlades_Deflect());
            FiftySecondCombatFixture.Learn(player,new LongBlades_Riposte());
            var rolls = new ComposableRiposteTests.Rolls(0,0,99);
            CombatSystem.PerformSingleAttack(east,player,incoming,true,f.Zone,rolls);
            Assert.AreEqual(3,rolls.Draws);
            Assert.AreEqual(999,east.GetStatValue("Hitpoints"));
            Assert.AreEqual(duplicate,Log.Contains("adder (east)"));
        }

        [TestCase(true)] [TestCase(false)]
        public void Bystander_AConcealedParryKeepsItsOutcomePrivate(bool hidden)
        {
            var other = f.Actor(new LongBlades_Deflect(), x:11, y:11);
            other.GetPart<RenderPart>().DisplayName = "Copperstripe";
            other.GetPart<RenderPart>().Visible = !hidden;
            var strike = CombatSystem.PerformSingleAttack(east, other, incoming, true, f.Zone, new ComposableRiposteTests.Rolls(0));
            Assert.AreEqual(MeleeStrikeOutcome.FullParry, strike.Outcome);
            Assert.AreEqual(!hidden, Log.Contains("Copperstripe"), Log);
            Assert.AreEqual(!hidden, Log.Contains("parries"), Log);
            if (hidden) StringAssert.Contains("attacks something", Log);
        }

        [Test] public void Bystander_EquipmentStillDropsWhenItsOwnerDiesUnseen()
        {
            var other = f.Actor(x:11, y:11);
            var item = BladeDefense.FindLongBlade(other).ParentEntity;
            other.GetPart<RenderPart>().DisplayName = "Copperstripe";
            other.GetPart<RenderPart>().Visible = false;
            other.GetStat("Hitpoints").BaseValue = 1;
            incoming.PenBonus = 3;
            CombatSystem.PerformSingleAttack(east, other, incoming, true, f.Zone, new ComposableRiposteTests.Rolls());
            Assert.True(CombatSystem.IsDeathHandled(other));
            Assert.AreSame(f.Zone.GetCell(11,11), f.Zone.GetEntityCell(item));
            StringAssert.DoesNotContain("Copperstripe", Log);
            StringAssert.DoesNotContain("falls to the ground", Log);
        }

        [TestCase(true)] [TestCase(false)]
        public void Bystander_BodyChangesDoNotDiscloseAConcealedSurvivor(bool hidden)
        {
            var other = f.Actor(x:11, y:11);
            other.GetPart<RenderPart>().DisplayName = "Copperstripe";
            other.GetPart<RenderPart>().Visible = !hidden;
            var body = other.GetPart<Body>();
            var part = body.GetPartByType("Hand");
            Assert.NotNull(part);
            MessageLog.Clear();
            Assert.True(body.Dismember(part, f.Zone, east));
            Assert.AreEqual(!hidden, Log.Contains("Copperstripe"), Log);
            Assert.AreEqual(!hidden, Log.Contains("severed"), Log);
            MessageLog.Clear();
            Assert.True(body.RegenerateLimb("Hand"));
            Assert.AreEqual(!hidden, Log.Contains("regenerates"), Log);
            Assert.AreEqual(!hidden, Log.Contains("Copperstripe"), Log);
        }

        [Test] public void Bystander_AHiddenThrowerDoesNotRevealItsLoadout()
        {
            var other = Neighbor(11, 11, "Copperstripe");
            var stone = Stone(east);
            east.GetPart<RenderPart>().Visible = false;
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(stone,11,11,new Random(42)), east, f.Zone);
            Assert.True(result.Success, Log);
            StringAssert.Contains("Copperstripe", Log);
            StringAssert.DoesNotContain("adder", Log);
            StringAssert.DoesNotContain("stone", Log);
            Assert.AreSame(f.Zone.GetCell(11,11), f.Zone.GetEntityCell(stone));
        }

        Entity Stone(Entity owner = null)
        {
            var stone = MultiCellAbilityConsumerTests.Owner();
            stone.SetTag("Item");
            stone.GetPart<PhysicsPart>().Takeable = true;
            stone.GetPart<RenderPart>().DisplayName = "stone";
            stone.AddPart(new HandlingPart { GripType = GripType.OneHand, Throwable = true, Carryable = true });
            stone.AddPart(new MeleeWeaponPart { BaseDamage = "1d1+8", HitBonus = 100, PenBonus = 20 });
            (owner ?? player).GetPart<InventoryPart>().AddObject(stone);
            return stone;
        }

        [Test]
        public void PhysicalThrowNamesItsActualNeighborEvenOnLethalImpact()
        {
            Neighbor();
            var stone = Stone();
            east.GetStat("Hitpoints").BaseValue = 1;
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(stone,11,10,new Random(42)),player,f.Zone);
            Assert.True(result.Success,result.ErrorMessage + Log);
            const string impact = "You throw stone at adder (east) for 1 damage!";
            const string death = "adder (east) is killed by you!";
            StringAssert.Contains(impact,Log);
            StringAssert.Contains(death,Log);
            Assert.Less(Log.IndexOf(impact,StringComparison.Ordinal),Log.IndexOf(death,StringComparison.Ordinal),Log);
            Assert.AreEqual(1,MessageLog.GetMessages().Count(m => m.Contains(impact)));
            Assert.True(result.ActionCommitted);
        }

        sealed class ImpactReaction : Part
        {
            public override string Name => "ImpactReaction";
            public Entity Target, Source;
            public Zone Zone;
            public bool Reflect;
            public int Loss;
            public override bool HandleEvent(GameEvent e)
            {
                if (Reflect && e.ID == "BeforeTakeDamage")
                    CombatSystem.ApplyDamage(Source,1001,null,Zone);
                if (!Reflect && e.ID == "DamageDealt")
                {
                    Loss = 1000 - Target.GetStatValue("Hitpoints");
                    MessageLog.Add("The target recovers.");
                    Target.GetStat("Hitpoints").BaseValue = 1000;
                }
                return true;
            }
        }

        [TestCase("veto")] [TestCase("heal")] [TestCase("reflect")]
        public void PhysicalImpactIsReportedOnceAtItsOwnHpChange(string kind)
        {
            Neighbor();
            var stone = Stone();
            var reaction = new ImpactReaction { Target = east, Source = player, Zone = f.Zone, Reflect = kind == "reflect" };
            if (kind == "veto") east.AddPart(new BeforeTakeDamageVetoProbe());
            else (reaction.Reflect ? east : player).AddPart(reaction);
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(stone,11,10,new Random(42)),player,f.Zone);
            Assert.True(result.ActionCommitted,result.ErrorMessage + Log);
            Assert.NotNull(f.Zone.GetEntityCell(stone));
            Assert.AreEqual(1,MessageLog.GetMessages().Count(m => m.Contains("throw stone")),Log);
            int lost = kind == "heal" ? reaction.Loss : 1000 - east.GetStatValue("Hitpoints");
            Assert.AreEqual(kind != "veto",lost > 0,Log);
            StringAssert.Contains("You throw stone at adder (east) for " + lost + " damage!",Log);
            if (kind == "heal")
            {
                Assert.AreEqual(1000,east.GetStatValue("Hitpoints"));
                Assert.Less(Log.IndexOf("You throw",StringComparison.Ordinal),Log.IndexOf("The target recovers.",StringComparison.Ordinal));
            }
            if (kind == "reflect") Assert.True(CombatSystem.IsDeathHandled(player));
        }

        [Test]
        public void EveryVisibleCreatureCanBeDistinguishedFromItsNeighbor()
        {
            f.Zone.RemoveEntity(east);
            var neighbor = Neighbor();
            reply.HitBonus = -100;
            int count = 0;
            foreach (var bp in f.Factory.Blueprints.Values.ToArray())
            {
                if (!bp.Tags.ContainsKey("Creature") || !bp.Parts.ContainsKey("Physics") || !bp.Parts.ContainsKey("Render")) continue;
                var actor = f.Factory.CreateEntity(bp.Name);
                if (actor.HasTag("Player") || actor.GetStatValue("Hitpoints",0) <= 0 || actor.GetPart<RenderPart>()?.Visible != true) continue;
                neighbor.GetPart<RenderPart>().DisplayName = actor.GetDisplayName();
                Assert.True(f.Zone.AddEntity(actor,11,10),bp.Name);
                MessageLog.Clear();
                CombatSystem.PerformSingleAttack(player,actor,reply,true,f.Zone,new ComposableRiposteTests.Rolls(99));
                StringAssert.Contains(actor.GetDisplayName() + " (east)",Log,bp.Name);
                Assert.True(f.Zone.RemoveEntity(actor));
                count++;
            }
            Assert.Greater(count,0);
            TestContext.WriteLine("Visible creature variants checked: " + count);
        }
    }
}
