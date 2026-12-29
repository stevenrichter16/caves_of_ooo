        [TestCase(false, false, null)]
        [TestCase(true, false, null)]
        [TestCase(false, true, null)]
        [TestCase(true, true, "marlback (east) slips on the ice!")]
        public void LandingOnIceOnlyNamesAVisibleMoverAtItsContact(bool seen, bool shown, string expected)
        {
            AuthorLiquid("ice", true, 100);
            var zone = new Zone("Z");
            foreach (var c in zone.Cells) c.IsVisible = c.Explored = seen;
            Creature(zone, 10, 10, "you").Tags["Player"] = "";
            Creature(zone, 10, 9);
            var mover = Creature(zone, 12, 10);
            mover.GetPart<RenderPart>().Visible = shown;
            Ice(zone, 11, 10);
            Assert.True(MovementSystem.ForceMoveTo(mover, zone, 11, 10));
            Assert.AreEqual(1, Recs("Slipped").Count);
            CollectionAssert.AreEqual(expected == null ? new string[0] : new[] { expected },
                MessageLog.GetMessages().Where(s => s.Contains("slips on")).ToArray());
        }
