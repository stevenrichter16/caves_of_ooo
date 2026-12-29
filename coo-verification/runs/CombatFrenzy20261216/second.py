from pathlib import Path
p=Path("Assets/Tests/EditMode/Gameplay/Skills/SkillActiveAbilityBehaviorTests.cs")
s=p.read_text().replace('''        [TestCase("Berserk", "CommandAxeBerserk")]''','''        [TestCase(false)]
        [TestCase(true)]
        public void UnseenWarmthKeepsItsAnchorWithoutAnnouncingTheCaster(bool seen)
        {
            var actor = MakeBodiedCreature("scout");
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 2, 3));
            zone.GetCell(2, 3).IsVisible = seen;
            Assert.True(actor.ApplyEffect(new HearthAuraEffect(1, 3), actor, zone));
            Assert.True(actor.ApplyEffect(new HearthAuraEffect(3, 3), actor, zone));
            Assert.AreEqual(3, actor.GetEffect<HearthAuraEffect>().TargetX);
            Assert.AreEqual(seen ? 1 : 0, MessageLog.GetRecent(10).Count);
        }

        [TestCase("Berserk", "CommandAxeBerserk")]''')
s=s.replace('public void UnseenWarmthKeepsItsAnchorWithoutAnnouncingTheCaster', 'public void HearthwarmUpdatesItsAnchorAndOnlyAnnouncesAVisibleCaster')
p.write_text(s)
