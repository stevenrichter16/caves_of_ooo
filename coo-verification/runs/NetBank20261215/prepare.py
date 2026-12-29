from pathlib import Path
r=Path(__file__).parent
*_,t,x=map(Path,(r/'owned').read_text().splitlines())
s=x.read_text().replace('Assert.That(longerRest.Display, Does.Contain("next time of day").IgnoreCase);','''Assert.That(shortRest.Display, Does.Contain("about 1 hour"));
            Assert.That(longerRest.Display, Does.Contain("until Height").And.Contain("about 4 hours"));''')
x.write_text(s)
s=t.read_text()
i=s.index('        [Test] public void RestRowsNameTheTimeOfDayYouWakeIn()')
s=s[:i]+'''        [TestCase(0, "Height", "6 hours")]
        [TestCase(250, "Height", "1 hour")]
        [TestCase(299, "Height", "less than an hour")]
        [TestCase(300, "Dusk", "6 hours")]
        [TestCase(760, "Dark", "about 3 hours")]
        [TestCase(1199, "Dawn", "less than an hour")]
        public void SleepingAndWaitingShowTheirActualIntervals(int tick, string wake, string duration)
        {
            Clock.AdvanceClock(tick);
            var fire = Place("Campfire");
            var bed = Place("Bedroll", 10, 10);
            Assert.AreEqual("rest (about 1 hour)", Row(fire, "Rest").Display);
            Assert.AreEqual($"rest until {wake} ({duration})", Row(fire, "RestNextBand").Display);
            Assert.That(Row(bed, "Sleep").Display, Does.Contain("about 1 hour"));
            Assert.AreEqual($"sleep until {wake} ({duration})", Row(bed, "SleepNextBand").Display);
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.True(Act(fire, "RestUntilNextBand"));
            Assert.AreEqual((tick / 300 + 1) * 300, Clock.TickCount);
        }

        [TestCase("guest-bed-west")] [TestCase("guest-bed-east")]
        public void AFreeBedStillCostsTime(string id)
        {
            var guest = Place("Grass");
            guest.AddPart(new MorrowfastQuestPropPart { ComponentId = id });
            Clock.AdvanceClock(590);
            Assert.That(Row(guest, "RestGuest").Display, Does.Contain("free").And.Contain("about 1 hour"));
            Assert.That(Row(guest, "RestGuestNextBand").Display, Does.Contain("until Dusk").And.Contain("free").And.Contain("less than an hour"));
            Assert.AreEqual(590, Clock.TickCount);
        }

        [Test]
        public void UseLocalTimeAndDoNotPromiseAWakePeriodAfterTheClockLimit()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.2.3.1");
            SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            var fire = Place("Campfire");
            var bed = Place("Bedroll", 11, 11);
            Assert.That(Row(fire, "RestNextBand").Display, Does.Contain("Half-Bright"));
            var adjacent = Row(bed, "SleepNextBand");
            Assert.True(adjacent.IsDisabled);
            Assert.That(adjacent.DisabledReason, Does.Contain("Step onto"));
            Assert.That(adjacent.Display, Does.Contain("Half-Bright"));
            Clock.AdvanceClock(int.MaxValue - 1);
            Assert.That(Row(fire, "RestNextBand").Display, Does.Not.Contain("Bright").And.Not.Contain("hours"));
            Assert.That(Row(bed, "SleepNextBand").Display, Does.Not.Contain("Bright").And.Not.Contain("hours"));
        }

        [Test]
        public void FiniteFireRetainsFuelAndHealthAlongsideTheInterval()
        {
            Clock.AdvanceClock(280);
            var hearth = Hearth(30, 450);
            Actor.GetStat("Hitpoints").BaseValue = 3;
            var rest = Row(hearth, "HearthRest");
            var wait = Row(hearth, "HearthRestBand");
            Assert.That(rest.Display, Does.Contain("heals").And.Contain("fuel"));
            Assert.That(rest.Hint, Does.Contain("about 1 hour").And.Not.Contain("night"));
            Assert.That(wait.Display, Does.Contain("until Height").And.Contain("fuel"));
            Assert.That(wait.Hint, Does.Contain("less than an hour"));
            Assert.AreEqual(30f, Fuel(hearth));
            Assert.AreEqual(280, Clock.TickCount);
        }

'''+s[i:]
t.write_text(s)
