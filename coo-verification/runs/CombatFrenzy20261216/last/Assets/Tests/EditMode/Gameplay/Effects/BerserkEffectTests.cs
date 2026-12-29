using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WSP3.6 — BerserkEffect contract: +Strength bonus, -DV penalty
    /// while owned. OnStack refreshes duration (doesn't accumulate).
    /// </summary>
    public class BerserkEffectTests
    {
        [SetUp] public void Setup() => MessageLog.Clear();

        private static Entity MakeFighter()
        {
            var e = new Entity { ID = "fighter" };
            e.Statistics["Strength"] = new Stat
                { Owner = e, Name = "Strength", BaseValue = 10, Min = 1, Max = 30 };
            e.Statistics["DV"] = new Stat
                { Owner = e, Name = "DV", BaseValue = 0, Min = -50, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = "fighter" });
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        [TestCase(5, " for 5 turns")]
        [TestCase(1, " for 1 turn")]
        [TestCase(Effect.DURATION_INDEFINITE, "")]
        public void FocusDescribesTheModifiersAndControl(int duration, string time)
        {
            var effect = new BerserkEffect(duration);
            string expected = "Berserk" + time + ". +5 Strength, -2 dodge. No forced attacks.";
            Assert.AreEqual(expected, EffectDescriber.Describe(effect));
            Assert.True(MakeFighter().ApplyEffect(effect));
            Assert.AreEqual(expected, EffectDescriber.Describe(effect));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void FocusOmitsMissingAttributes(bool strength, bool dodge)
        {
            var actor = MakeFighter();
            if (!strength) actor.Statistics.Remove("Strength");
            if (!dodge) actor.Statistics.Remove("DV");
            var effect = new BerserkEffect();
            Assert.True(actor.ApplyEffect(effect));
            string text = EffectDescriber.Describe(effect);
            Assert.AreEqual(strength, text.Contains("+5 Strength"));
            Assert.AreEqual(dodge, text.Contains("-2 dodge"));
            StringAssert.Contains("No forced attacks.", text);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        public void VisibilityIsCheckedAtEachBoundary(bool start, bool end)
        {
            var actor = MakeFighter();
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 4, 5));
            var cell = zone.GetCell(4, 5);
            cell.IsVisible = start;
            Assert.True(actor.ApplyEffect(new BerserkEffect(), null, zone));
            Assert.AreEqual(15, actor.GetStatValue("Strength"));
            Assert.AreEqual(start ? 1 : 0, MessageLog.GetRecent(10).Count);
            MessageLog.Clear();
            cell.IsVisible = end;
            actor.RemoveEffect<BerserkEffect>();
            Assert.AreEqual(10, actor.GetStatValue("Strength"));
            Assert.AreEqual(end ? 1 : 0, MessageLog.GetRecent(10).Count);
        }

        [TestCase(-1, 5)]
        [TestCase(5, -1)]
        public void RefreshDoesNotShortenAnIndefiniteEffect(int original, int incoming)
        {
            var actor = MakeFighter();
            Assert.True(actor.ApplyEffect(new BerserkEffect(original)));
            Assert.True(actor.ApplyEffect(new BerserkEffect(incoming)));
            Assert.AreEqual(Effect.DURATION_INDEFINITE, actor.GetEffect<BerserkEffect>().Duration);
            Assert.AreEqual(15, actor.GetStatValue("Strength"));
            Assert.AreEqual(-2, actor.GetStatValue("DV"));
        }

        [Test]
        public void Berserk_OnApply_AddsStrengthBonus_AndDVPenalty()
        {
            var target = MakeFighter();
            int strBefore = target.GetStatValue("Strength");
            int dvBefore = target.GetStatValue("DV");
            target.ApplyEffect(new BerserkEffect(5), source: null, zone: null);
            Assert.AreEqual(strBefore + BerserkEffect.STR_BONUS, target.GetStatValue("Strength"),
                "Berserk should add STR_BONUS to Strength.");
            Assert.AreEqual(dvBefore - BerserkEffect.DV_PENALTY, target.GetStatValue("DV"),
                "Berserk should subtract DV_PENALTY from DV.");
        }

        [Test]
        public void Berserk_OnRemove_RestoresStats()
        {
            var target = MakeFighter();
            int strBefore = target.GetStatValue("Strength");
            int dvBefore = target.GetStatValue("DV");
            var effect = new BerserkEffect(5);
            target.ApplyEffect(effect, source: null, zone: null);
            target.GetPart<StatusEffectsPart>().RemoveEffect(effect);
            Assert.AreEqual(strBefore, target.GetStatValue("Strength"));
            Assert.AreEqual(dvBefore, target.GetStatValue("DV"));
        }

        [Test]
        public void Berserk_OnStack_RefreshesDuration_NotStacks()
        {
            // Duration of 5 first, then 10 second. Result: max(5, 10) = 10.
            // Second (longer) refreshes; doesn't sum.
            var target = MakeFighter();
            target.ApplyEffect(new BerserkEffect(5), source: null, zone: null);
            target.ApplyEffect(new BerserkEffect(10), source: null, zone: null);
            var b = target.GetPart<StatusEffectsPart>().GetEffect<BerserkEffect>();
            Assert.AreEqual(10, b.Duration,
                "Re-applying Berserk while active should pick the longer duration, " +
                "not sum durations.");
            // Strength bonus should not double-stack either.
            Assert.AreEqual(10 + BerserkEffect.STR_BONUS, target.GetStatValue("Strength"),
                "Strength bonus should not double-stack on re-apply.");
        }
    }
}
