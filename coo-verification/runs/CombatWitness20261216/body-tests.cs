        [TestCase(true)] [TestCase(false)]
        public void Bystander_BodyChangesDoNotDiscloseAConcealedSurvivor(bool hidden)
        {
            var other = f.Actor(x:11, y:11);
            other.GetPart<RenderPart>().DisplayName = "Copperstripe";
            other.GetPart<RenderPart>().Visible = !hidden;
            var body = other.GetPart<Body>();
            var part = body.GetPartByType("Hand");
            Assert.NotNull(part);
            MessageLog.Clear();
            Assert.True(body.Dismember(part, f.Zone, east));
            Assert.AreEqual(!hidden, Log.Contains("Copperstripe"), Log);
            Assert.AreEqual(!hidden, Log.Contains("severed"), Log);
            MessageLog.Clear();
            Assert.True(body.RegenerateLimb("Hand"));
            Assert.AreEqual(!hidden, Log.Contains("regenerates"), Log);
            Assert.AreEqual(!hidden, Log.Contains("Copperstripe"), Log);
        }

