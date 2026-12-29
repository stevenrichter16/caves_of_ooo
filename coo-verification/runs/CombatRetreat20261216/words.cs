        [Test]
        public void HoldReportsAvailableActionsAndWhichAttemptIsFree()
        {
            var actor = MakeBodied(); actor.Tags["Player"] = "";
            var root = new RootedEffect(2);
            actor.ApplyEffect(root, null, null);
            Assert.That(MessageLog.GetLast(), Does.Contain("2 turns").And.Contain("adjacent foe").And.Contain("free"));
            Assert.That(EffectDescriber.Describe(root), Does.Contain("attack").And.Contain("2 turns"));
        }

        [TestCase("you catches in the cord loop.", "You catch in the cord loop.")]
        [TestCase("you catches fire!", "You catch fire!")]
        [TestCase("You breaks through the cord loop.", "You break through the cord loop.")]
        [TestCase("Ressa catches fire!", "Ressa catches fire!")]
        public void HoldAndFireMessagesAgreeWithTheSubject(string before, string after)
            => Assert.AreEqual(after, PlayerMessageGrammar.Normalize(before));

