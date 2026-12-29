        [TestCase(true)] [TestCase(false)]
        public void WhileRootedOnlyActiveEnforcementPermitsDefense(bool active)
        {
            SetupGuard();
            if (active) Enforce();
            var input = Input();
            Zone.GetCell(11, 10).Explored = Zone.GetCell(11, 10).IsVisible = true;
            Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            Press(Key.D, () => Tick(input));
            Assert.AreEqual(active ? 1 : 0, playerProbe.Strikes);
            Assert.AreEqual(active ? 1 : 0, playerProbe.Ends);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.False(brain.IsPersonallyHostileTo(Player));
        }

