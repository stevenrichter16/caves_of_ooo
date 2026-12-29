using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Day to day D.1 (Docs/DAY-TO-DAY.md): the log speaks to you. A message built from
    /// the player's display name ("you") reads in the second person with a capital; a
    /// message about anyone else, or an authored second-person line, is unchanged.
    /// </summary>
    public sealed class PlayerGrammarTests
    {
        [SetUp] public void SetUp() => MessageLog.Clear();

        [TestCase("you is confused!", "You are confused!")]
        [TestCase("you is drenched.", "You are drenched.")]
        [TestCase("you is stunned and cannot act!", "You are stunned and cannot act!")]
        [TestCase("you picks up tepuibone.", "You pick up tepuibone.")]
        [TestCase("you misses the snapjaw!", "You miss the snapjaw!")]
        [TestCase("you tries to flee.", "You try to flee.")]
        [TestCase("you catches fire!", "You catch fire!")]
        [TestCase("you pushes the crate.", "You push the crate.")]
        [TestCase("you fixes the lamp.", "You fix the lamp.")]
        [TestCase("you freezes.", "You freeze.")]
        [TestCase("you loses 3 HP.", "You lose 3 HP.")]
        [TestCase("you has no room.", "You have no room.")]
        [TestCase("you was hit.", "You were hit.")]
        [TestCase("you goes north.", "You go north.")]
        [TestCase("you dies.", "You die.")]
        [TestCase("you's overload finds no conductors.", "Your overload finds no conductors.")]
        [TestCase("you feel better.", "You feel better.")]
        public void AMessageAboutYou_ReadsInTheSecondPerson(string raw, string expected)
        {
            Assert.AreEqual(expected, PlayerGrammar.Normalize(raw));
            MessageLog.Add(raw); Assert.AreEqual(expected, MessageLog.GetLast(), "applied where every message enters the log");
        }

        [TestCase("You see a tepuibone.")] [TestCase("your pack is full.")] [TestCase("youth is wasted on the young.")] [TestCase("The snapjaw hits you!")]
        [TestCase("snapjaw is confused!")] [TestCase("you")] [TestCase("")] [TestCase("y")] [TestCase("Hollin: 'you is not the first.'")]
        public void EveryOtherMessage_IsUnchanged(string raw)
        {
            Assert.AreEqual(raw, PlayerGrammar.Normalize(raw));
        }

        [Test]
        public void Null_IsSafe() => Assert.IsNull(PlayerGrammar.Normalize(null));

        [Test]
        public void TheSameStringIsReturned_WhenNothingChanges()
        {
            // No allocation for the common case: the log sees the very same string.
            const string line = "The snapjaw misses you!"; Assert.AreSame(line, PlayerGrammar.Normalize(line));
        }

        [Test]
        public void ARealEffectOnThePlayer_ReadsInTheSecondPerson()
        {
            var factory = new EntityFactory(); factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            var player = factory.CreateEntity("Player"); Assert.AreEqual("you", player.GetDisplayName());
            Assert.IsTrue(player.ApplyEffect(new ConfusedEffect(2)));
            Assert.AreEqual("You are confused!", MessageLog.GetLast());
            var snapjaw = factory.CreateEntity("Snapjaw"); snapjaw.ApplyEffect(new ConfusedEffect(2));
            StringAssert.EndsWith(" is confused!", MessageLog.GetLast(), "counter-check: a creature's line keeps the third person");
        }
    }
}
