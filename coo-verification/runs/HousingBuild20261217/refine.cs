        [Test] public void HousingBuildFurtherStockCannotDisappearBehindTheCount()
        {
            RevealPanelSite();
            var first = Carry("TimberWallPanel");
            Carry("TimberWallPanel");
            var last = Carry("TimberWallPanel");
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            Assert.AreEqual(3, run.Left);
            Assert.True(Act(first, SetDownRow(first, "northwest")));
            last.SetTag("Owned", "true");
            Assert.False(run.Advance(Zone.GetEntityCell(first)));
            Assert.IsNull(run.Quote(Zone.GetCell(AX, AY - 1), out _));
            Assert.True(Pack.Objects.Contains(last));
        }

        [Test] public void HousingBuildInjuryAfterHealingStillInterrupts()
        {
            RevealPanelSite();
            var first = Carry("TimberWallPanel");
            Carry("TimberWallPanel");
            var hp = Actor.GetStat("Hitpoints");
            hp.BaseValue = 12;
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            Assert.True(Act(first, SetDownRow(first, "northwest")));
            hp.BaseValue = 16;
            Assert.True(run.Advance(Zone.GetEntityCell(first)));
            CombatSystem.ApplyDamage(Actor, new Damage(2), null, Zone);
            Assert.AreEqual(14, hp.BaseValue);
            Assert.IsNull(run.Quote(Zone.GetCell(AX, AY - 1), out _));
        }

        [TestCase(true)] [TestCase(false)]
        public void HousingBuildAVisibleThreatCanStopTheNextPlacement(bool seen)
        {
            RevealPanelSite();
            var first = Carry("TimberWallPanel");
            Carry("TimberWallPanel");
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            Assert.True(Act(first, SetDownRow(first, "northwest")));
            var threat = Place("SkySari", AX + 1, AY);
            threat.GetPart<BrainPart>().SetPersonallyHostile(Actor, false);
            Zone.GetEntityCell(threat).IsVisible = seen;
            Assert.AreEqual(!seen, run.Advance(Zone.GetEntityCell(first)));
            Assert.AreEqual(1, Held().Count);
        }

