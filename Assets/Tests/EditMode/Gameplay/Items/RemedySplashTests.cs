using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class RemedySplashTests : FiftyWorldFixture
    {
        readonly List<string> notes = new List<string>();

        void Throw(int x)
        {
            using var log = new DensityPetRetrievalTests.LogScope();
            notes.Clear();
            var dose = Carry("Panacea");
            MessageLog.OnMessage = notes.Add;
            var cmd = new ThrowItemCommand(dose, ThrowIntent.Ground(x, 10), new Random(17));
            var result = InventorySystem.ExecuteCommand(cmd, Actor, Zone);
            Assert.True(result.ActionCommitted, string.Join(" / ", notes));
            Assert.False(Pack.Objects.Contains(dose));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnInjuryAndAnAilmentGiveDifferentResults(bool poison)
        {
            var hp = Actor.GetStat("Hitpoints");
            hp.BaseValue -= 5;
            int before = Actor.GetStatValue("Hitpoints");
            var skin = new StoneskinEffect();
            Assert.True(Actor.ApplyEffect(skin));
            if (poison) Assert.True(Actor.ApplyEffect(new PoisonedEffect(5, "1")));
            Zone.GetEntityCell(Actor).IsVisible = Zone.GetCell(11, 10).IsVisible = true;
            Throw(11);
            Assert.AreEqual(before, Actor.GetStatValue("Hitpoints"));
            Assert.AreSame(skin, Actor.GetEffect<StoneskinEffect>());
            Assert.False(Actor.HasEffect<PoisonedEffect>());
            string transcript = string.Join(" / ", notes);
            Assert.AreEqual(1, notes.Count(s => s.Contains("reaching you")), transcript);
            Assert.AreEqual(poison ? 0 : 1, notes.Count(s => s.Contains("no ailment to clear")), transcript);
            Assert.AreEqual(poison, notes.Any(s => s.IndexOf("poison", StringComparison.OrdinalIgnoreCase) >= 0), transcript);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AnyoneElseInTheSplashMustBeVisibleToBeReported(bool seen)
        {
            var other = Place("Villager", 11, 11);
            var square = Zone.GetEntityCell(other);
            square.IsVisible = seen;
            Zone.GetCell(10, 10).IsVisible = Zone.GetCell(11, 10).IsVisible = true;
            Assert.True(other.ApplyEffect(new PoisonedEffect(5, "1")));
            Throw(11);
            Assert.False(other.HasEffect<PoisonedEffect>(), "Hidden effects must still resolve.");
            var words = string.Join(" / ", notes);
            string end = seen ? "reaching you and 1 other target." : "reaching you.";
            Assert.AreEqual(1, notes.Count(s => s.EndsWith(end, StringComparison.Ordinal)), words);
            Assert.AreEqual(seen, words.IndexOf("poison", StringComparison.OrdinalIgnoreCase) >= 0, words);
        }

        [TestCase("empty")]
        [TestCase("unseen")]
        [TestCase("invisible")]
        [TestCase("seen")]
        public void AThrowBeyondReachDoesNotRevealHiddenRecipients(string target)
        {
            Zone.GetCell(14, 10).IsVisible = true;
            var other = target == "empty" ? null : Place("Villager", 14, 11);
            if (other != null)
            {
                Zone.GetEntityCell(other).IsVisible = target != "unseen";
                other.GetPart<RenderPart>().Visible = target != "invisible";
                Assert.True(other.ApplyEffect(new PoisonedEffect(5, "1")));
            }
            Throw(14);
            if (other != null) Assert.False(other.HasEffect<PoisonedEffect>());
            string text = string.Join(" / ", notes);
            string expected = target == "seen" ? "shatters, reaching 1 target." : "shatters.";
            Assert.AreEqual(1, notes.Count(s => s.EndsWith(expected, StringComparison.Ordinal)), text);
            Assert.AreEqual(target == "seen", text.IndexOf("poison", StringComparison.OrdinalIgnoreCase) >= 0, text);
            Assert.False(text.Contains("no ailment to clear"), text);
        }
    }
}
