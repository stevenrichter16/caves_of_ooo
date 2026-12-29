using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WSP8.3 — RootedEffect tests. Pins the "blocks movement but
    /// not action" semantic.
    /// </summary>
    public class RootedEffectTests
    {
        [SetUp] public void Setup() { MessageLog.Clear(); }

        private static Entity MakeBodied()
        {
            var e = new Entity { ID = "actor", BlueprintName = "actor" };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = 50, Min = 0, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = "actor" });
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Rooted_ExplainsRefusedStepsOnlyToThePlayerAndNeverSpendsTheHold(bool player)
        {
            var actor = MakeBodied();
            if (player) actor.Tags["Player"] = "";
            actor.ApplyEffect(new RootedEffect(1), null, null);
            if (player) Assert.That(MessageLog.GetLast(), Does.Contain("1 turn.").And.Contain("wait"));
            MessageLog.Clear(); // also works when the initial warning has scrolled off
            void Step()
            {
                var move = GameEvent.New("BeforeMove");
                move.SetParameter("Actor", (object)actor);
                try { Assert.IsFalse(actor.FireEvent(move)); }
                finally { move.Release(); }
            }
            Step();
            Step();
            Assert.AreEqual(player ? 1 : 0, MessageLog.GetRecent(5).Count);
            Assert.AreEqual(1, actor.GetEffect<RootedEffect>().Duration);
            actor.ApplyEffect(new RootedEffect(3), null, null);
            Step();
            Assert.AreEqual(4, actor.GetEffect<RootedEffect>().Duration);
            if (player) Assert.That(MessageLog.GetLast(), Does.Contain("4 turns").And.Contain("item"));
        }

        [Test]
        public void HoldReportsAvailableActionsAndWhichAttemptIsFree()
        {
            var actor = MakeBodied(); actor.Tags["Player"] = "";
            var root = new RootedEffect(2);
            actor.ApplyEffect(root, null, null);
            Assert.That(MessageLog.GetLast(), Does.Contain("2 turns").And.Contain("adjacent foe").And.Contain("free"));
            Assert.That(EffectDescriber.Describe(root), Does.Contain("attack").And.Contain("2 turns"));
        }

        [Test]
        public void CombinedIncapacitationDoesNotAdvertiseAResponse()
        {
            var actor = MakeBodied(); actor.Tags["Player"] = "";
            actor.ApplyEffect(new StunnedEffect(2), null, null);
            var root = new RootedEffect(1);
            actor.ApplyEffect(root, null, null);
            Assert.That(EffectDescriber.Describe(root), Does.Contain("1 turn -").And.Not.Contain("attack"));
            Assert.That(MessageLog.GetLast(), Does.Not.Contain("adjacent foe"));
            Assert.That(EffectDescriber.Describe(new GrappledEffect()), Does.Contain("Strength").And.Contain("once"));
        }

        [TestCase("you catches in the cord loop.", "You catch in the cord loop.")]
        [TestCase("you catches fire!", "You catch fire!")]
        [TestCase("You breaks through the cord loop.", "You break through the cord loop.")]
        [TestCase("Ressa catches fire!", "Ressa catches fire!")]
        public void HoldAndFireMessagesAgreeWithTheSubject(string before, string after)
            => Assert.AreEqual(after, PlayerMessageGrammar.Normalize(before));

        [Test]
        public void Rooted_AllowMovement_ReturnsFalse()
        {
            var rooted = new RootedEffect();
            var target = MakeBodied();
            Assert.IsFalse(rooted.AllowMovement(target),
                "Rooted must block movement — that's the defining mechanic.");
        }

        [Test]
        public void Rooted_AllowAction_ReturnsTrue()
        {
            var rooted = new RootedEffect();
            var target = MakeBodied();
            Assert.IsTrue(rooted.AllowAction(target),
                "Rooted leaves AllowAction at default true — actor can still attack/cast.");
        }

        [Test]
        public void Rooted_Stacks_ExtendsDuration()
        {
            var first = new RootedEffect(duration: 4);
            var second = new RootedEffect(duration: 3);
            bool stacked = first.OnStack(second);
            Assert.IsTrue(stacked);
            Assert.AreEqual(7, first.Duration);
        }

        [Test]
        public void Rooted_DefaultDuration_Is4()
        {
            Assert.AreEqual(4, new RootedEffect().Duration);
        }

        [Test]
        public void Rooted_GetEffectType_IsNegative()
        {
            var rooted = new RootedEffect();
            Assert.IsTrue(rooted.IsOfType(Effect.TYPE_NEGATIVE));
        }

        [Test]
        public void Rooted_BlocksBeforeMoveEvent_ViaStatusEffectsPart()
        {
            var actor = MakeBodied();
            actor.ApplyEffect(new RootedEffect(4), null, null);
            var beforeMove = GameEvent.New("BeforeMove");
            beforeMove.SetParameter("Actor", (object)actor);
            bool allowed = actor.FireEvent(beforeMove);
            beforeMove.Release();
            Assert.IsFalse(allowed,
                "BeforeMove on a rooted entity must be rejected (Handled=true, FireEvent returns false).");
        }
    }
}
