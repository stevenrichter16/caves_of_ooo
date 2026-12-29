using System;
using System.Linq;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Tests
{
    public sealed class SkillImpactTests
    {
        [SetUp] public void Setup() { MessageLog.Clear(); SkillRegistry.ResetForTests(); Diag.ResetAll(); }

        sealed class Observe : Part
        {
            public Func<GameEvent,bool> OnEvent;
            public override string Name => "ObserveImpact";
            public override bool HandleEvent(GameEvent e) => OnEvent(e);
        }

        private static Entity Add(Zone zone, string name, int x, int y, int hp = 100)
        {
            var e = CudgelChargingStrikeTests.MakeBodied(name, hp);
            zone.AddEntity(e, x, y);
            zone.GetCell(x, y).IsVisible = zone.GetCell(x, y).Explored = true;
            return e;
        }

        private static void Equip(Entity actor, Entity item)
        {
            var hand = actor.GetPart<Body>().GetParts().Find(p => p.Type == "Hand");
            actor.GetPart<InventoryPart>().EquipToBodyPart(item, hand);
        }

        private static (Zone zone, Entity actor, Entity target, BaseSkillPart skill) Scene(string kind, int hp = 100)
        {
            var zone = new Zone();
            var actor = Add(zone, "runner", 5, 5);
            actor.Tags["Player"] = "";
            var target = Add(zone, "victim", 6, 5, hp);
            if (kind == "back" || kind == "slam") Add(zone, "far side", 7, 5);
            Equip(actor, CudgelChargingStrikeTests.MakeWeapon(kind == "back" ? "Piercing" : "Bludgeoning Cudgel"));
            BaseSkillPart skill;
            switch (kind)
            {
                case "back": skill = new ShortBlades_Backstab(); break;
                case "slam": skill = new Cudgel_Slam(); break;
                case "pound": skill = new Cudgel_GroundPound(); break;
                default: skill = new Cudgel_ChargingStrike(); break;
            }
            return (zone, actor, target, skill);
        }

        private static void Act((Zone zone, Entity actor, Entity target, BaseSkillPart skill) scene)
        {
            Assert.True(scene.skill.OnCommand(new SkillEventContext {
                Attacker = scene.actor, Defender = scene.actor, Zone = scene.zone, DirectionX = 1,
                TargetCell = scene.zone.GetCell(6, 5), Rng = new Random(42)
            }));
        }

        private static string[] Reports(string label)
            => MessageLog.GetMessages().Where(s => s.Contains(label + " damage")).ToArray();

        [TestCase("charge", "momentum", 2)]
        [TestCase("back", "extra Backstab", 2)]
        [TestCase("slam", "impact", 1)]
        [TestCase("pound", "Ground Pound", 1)]
        public void LethalLossIsVisibleBeforeDeathAndClamped(string kind, string label, int hit)
        {
            var scene = Scene(kind, hit == 2 ? 9 : 1);
            int calls = 0, deaths = 0;
            string[] atDeath = null;
            scene.target.AddPart(new Observe { OnEvent = e => {
                if (e.ID == "BeforeTakeDamage") e.GetParameter<Damage>("Damage").Amount = ++calls == hit ? 5 : 8;
                if (e.ID == "Died") { deaths++; atDeath = Reports(label); }
                return true;
            }});
            Act(scene);
            Assert.AreEqual(hit, calls);
            Assert.AreEqual(1, deaths);
            CollectionAssert.AreEqual(new[] { "victim takes 1 " + label + " damage." }, atDeath);
            CollectionAssert.AreEqual(atDeath, Reports(label));
        }

        [TestCase("back")]
        [TestCase("charge")]
        public void NestedLossCannotTurnVetoIntoAHit(string kind)
        {
            var scene = Scene(kind);
            int calls = 0;
            scene.target.AddPart(new Observe { OnEvent = e => {
                if (e.ID == "BeforeTakeDamage" && ++calls == 2)
                {
                    CombatSystem.ApplyDamage(scene.target, 2, null, scene.zone);
                    return false;
                }
                return true;
            }});
            Act(scene);
            Assert.AreEqual(3, calls);
            Assert.False(MessageLog.GetMessages().Any(s => s.Contains("momentum") || s.Contains("from a flank") || s.Contains("extra Backstab")));
        }

        [TestCase("charge", "momentum")]
        [TestCase("back", "extra Backstab")]
        public void ReportOnlyThisLossBeforeAHealingResponse(string kind, string label)
        {
            var scene = Scene(kind);
            int hits = 0, reactions = 0;
            scene.target.AddPart(new Observe { OnEvent = e => {
                if (e.ID == "BeforeTakeDamage" && ++hits == 2) e.GetParameter<Damage>("Damage").Amount = 2;
                return true;
            }});
            scene.actor.AddPart(new Observe { OnEvent = e => {
                if (e.ID == "DamageDealt" && ++reactions == 2) scene.target.GetStat("Hitpoints").BaseValue += 1;
                return true;
            }});
            Act(scene);
            Assert.AreEqual(2, reactions);
            CollectionAssert.AreEqual(new[] { "victim takes 2 " + label + " damage." }, Reports(label));
        }

        [TestCase("charge", "momentum")]
        [TestCase("back", "extra Backstab")]
        [TestCase("slam", "impact")]
        [TestCase("pound", "Ground Pound")]
        public void InvisibleVictimDoesNotDiscloseBonusOrIdentity(string kind, string label)
        {
            var scene = Scene(kind);
            scene.target.GetPart<RenderPart>().Visible = false;
            Act(scene);
            Assert.Less(scene.target.GetStatValue("Hitpoints"), 100);
            Assert.IsEmpty(Reports(label));
            StringAssert.DoesNotContain("victim", string.Join(" ", MessageLog.GetMessages()));
        }

        [TestCase(false)] [TestCase(true)]
        public void SlamReportsTheOtherBodyOnlyIfDisclosed(bool hidden)
        {
            var scene = Scene("slam");
            var second = scene.zone.GetCell(7,5).Occupants.First(e => e.HasTag("Creature"));
            second.GetPart<RenderPart>().Visible = !hidden;
            Act(scene);
            int loss = 100 - second.GetStatValue("Hitpoints");
            Assert.Positive(loss);
            if (hidden)
            {
                Assert.IsEmpty(Reports("collision"));
                StringAssert.DoesNotContain("far side", string.Join(" ", MessageLog.GetMessages()));
            }
            else
            {
                CollectionAssert.AreEqual(new[] { $"far side takes {loss} collision damage." }, Reports("collision"));
                StringAssert.Contains("into far side", string.Join(" ", MessageLog.GetMessages()));
            }
        }

        private static Entity SameNameBlocker(Zone zone, Entity pushed)
        {
            var blocker = zone.GetCell(7, 5).Occupants.Single(e => e.HasTag("Creature"));
            pushed.GetPart<RenderPart>().DisplayName = blocker.GetPart<RenderPart>().DisplayName = "sari-snake";
            return blocker;
        }

        [TestCase("pair")]
        [TestCase("step")]
        [TestCase("crowd")]
        [TestCase("defeat")]
        [TestCase("witness")]
        public void SlamDistinguishesBodiesAtContact(string mode)
        {
            var s = Scene("slam");
            var blocker = SameNameBlocker(s.zone, s.target);
            if (mode == "step")
            {
                s.zone.GetCell(8, 5).IsVisible = s.zone.GetCell(8, 5).Explored = true;
                s.zone.MoveEntity(blocker, 8, 5);
            }
            if (mode == "crowd")
                Add(s.zone, "third", 5, 6).GetPart<RenderPart>().DisplayName = "sari-snake";
            if (mode == "witness")
            {
                s.actor.Tags.Remove("Player");
                Add(s.zone, "traveler", 4, 4).SetTag("Player");
            }
            int before = mode == "defeat" ? 1 : 100;
            blocker.GetStat("Hitpoints").BaseValue = before;
            Act(s);
            int first = before - blocker.GetStatValue("Hitpoints");
            int next = 100 - s.target.GetStatValue("Hitpoints");
            Assert.Positive(first);
            Assert.Positive(next);
            var lines = MessageLog.GetMessages().Where(x => x.Contains("collision damage") || x.Contains("impact damage"));
            CollectionAssert.AreEqual(new[] {
                $"sari-snake (in the way) takes {first} collision damage.",
                $"sari-snake (slammed) takes {next} impact damage."
            }, lines);
            Assert.AreEqual(mode == "step" ? 7 : 6, s.zone.GetEntityCell(s.target).X);
            Assert.True(s.target.HasEffect<StunnedEffect>());
            if (before == 1) Assert.IsNull(s.zone.GetEntityCell(blocker));
        }

        [TestCase("reveal")]
        [TestCase("hide")]
        [TestCase("veto")]
        [TestCase("missing")]
        [TestCase("unseen")]
        public void SlamRolesRequireASeenPairAndAnObservedLoss(string change)
        {
            var s = Scene("slam");
            var other = SameNameBlocker(s.zone, s.target);
            if (change == "missing") s.zone.GetCell(7, 5).Explored = false;
            if (change == "reveal") s.target.GetPart<RenderPart>().Visible = false;
            if (change == "unseen")
            {
                s.actor.Tags.Remove("Player");
                s.actor.GetPart<RenderPart>().Visible = false;
                Add(s.zone, "traveler", 4, 4).SetTag("Player");
            }
            other.AddPart(new Observe { OnEvent = e => {
                if (e.ID == "BeforeTakeDamage")
                {
                    if (change == "veto") return false;
                    if (change == "hide" || change == "reveal")
                        s.target.GetPart<RenderPart>().Visible = change == "reveal";
                }
                return true;
            }});
            Act(s);
            var log = string.Join(" ", MessageLog.GetMessages());
            Assert.AreEqual(change == "hide", log.Contains("(in the way)"), log);
            Assert.AreEqual(change == "veto", log.Contains("(slammed)"), log);
            Assert.AreEqual(change == "hide" || change == "unseen" ? 0 : 1, Reports("impact").Length);
            Assert.AreEqual(change == "missing" || change == "veto" || change == "unseen" ? 0 : 1, Reports("collision").Length);
            if (change == "unseen") StringAssert.DoesNotContain("runner", log);
        }

        [Test]
        public void ShippedItemsUseTheSameLossMessageForEachEligibleSkill()
        {
            using var scope = new HaulingContentScope();
            int items = 0, actions = 0;
            foreach (var bp in scope.Factory.Blueprints.Values.ToArray())
            {
                if (!bp.Parts.ContainsKey("MeleeWeapon")) continue;
                var attrs = scope.Factory.CreateEntity(bp.Name)?.GetPart<MeleeWeaponPart>()?.Attributes;
                if (attrs == null || !(attrs.Contains("Cudgel") || attrs.Contains("Piercing"))) continue;
                items++;
                foreach (string kind in new[] { "back", "charge", "slam", "pound" })
                {
                    if (!attrs.Contains(kind == "back" ? "Piercing" : "Cudgel")) continue;
                    var scene = Scene(kind);
                    var hand = scene.actor.GetPart<Body>().GetParts().Find(p => p.Type == "Hand");
                    scene.actor.GetPart<InventoryPart>().UnequipFromBodyPart(hand);
                    Equip(scene.actor, scope.Factory.CreateEntity(bp.Name));
                    if (kind == "slam") SameNameBlocker(scene.zone, scene.target);
                    string label = kind == "charge" ? "momentum" : kind == "pound" ? "Ground Pound"
                        : kind == "slam" ? "impact" : "extra Backstab";
                    int hits = 0;
                    scene.target.AddPart(new Observe { OnEvent = e => {
                        // Isolate the losses from different item dice and resistances.
                        if (e.ID == "BeforeTakeDamage") e.GetParameter<Damage>("Damage").Amount = ++hits == 1 ? 8 : 2;
                        return true;
                    }});
                    MessageLog.Clear();
                    Act(scene);
                    Assert.AreEqual(1, Reports(label).Length, bp.Name + " " + kind + " " + string.Join(" ", MessageLog.GetMessages()));
                    if (kind == "slam")
                    {
                        StringAssert.StartsWith("sari-snake (slammed)", Reports("impact").Single(), bp.Name);
                        StringAssert.StartsWith("sari-snake (in the way)", Reports("collision").Single(), bp.Name);
                    }
                    actions++;
                }
            }
            TestContext.WriteLine($"Authored items {items}, skill and item pairs {actions}");
            Assert.Greater(items, 8);
            Assert.Greater(actions, items);
        }

        [Test]
        public void HiddenSourceCannotBeIdentifiedByItsSkill()
        {
            var scene = Scene("pound");
            scene.actor.Tags.Remove("Player");
            scene.actor.GetPart<RenderPart>().Visible = false;
            scene.target.Tags["Player"] = "";
            Act(scene);
            Assert.Less(scene.target.GetStatValue("Hitpoints"), 100);
            string text = string.Join(" ", MessageLog.GetMessages());
            StringAssert.DoesNotContain("runner", text);
            StringAssert.DoesNotContain("Ground Pound", text);
            StringAssert.Contains(" damage.", text);
        }

        [Test]
        public void PoundReportsEachVisibleBodyBeforeItMoves()
        {
            var scene = Scene("pound");
            var other = Add(scene.zone, "other", 5, 4);
            var hidden = Add(scene.zone, "hidden", 4, 5);
            hidden.GetPart<RenderPart>().Visible = false;
            Act(scene);
            var lines = Reports("Ground Pound");
            Assert.AreEqual(2, lines.Length);
            foreach (var e in new[] { scene.target, other })
                CollectionAssert.Contains(lines, e.GetDisplayName() + " takes " + (100 - e.GetStatValue("Hitpoints")) + " Ground Pound damage.");
            Assert.Less(hidden.GetStatValue("Hitpoints"), 100);
        }
    }
}
