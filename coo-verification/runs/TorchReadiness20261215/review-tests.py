from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/World/FlintStrikerTests.cs')
s=p.read_text()
i=s.rindex('\n    }')
assert 'ChangedStrikeBalance' not in s
p.write_text(s[:i]+'''
        [Test]
        public void LightPreviewChangedStrikeBalanceKeepsOnlyTheIndependentDebit()
        {
            var torch = DarkTorch();
            var flint = Striker(3);
            var row = Actions(torch).Single(a => a.Name == "Light");
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID == "AfterInventoryAction") flint.GetPart<FlintStrikerPart>().Strikes--;
                }
            });
            Assert.False(Act(torch, row.Command));
            Assert.AreEqual(2, Strikes(flint));
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LightPreviewCannotSubstituteAnotherStrikerForTheQuotedSource(bool freeFire)
        {
            var torch = DarkTorch();
            var flint = Striker(2);
            var spare = Striker(5);
            var fire = freeFire ? Place("SpreadCookingCoals", 9, 10) : null;
            var row = Actions(torch).Single(a => a.Name == "Light");
            Assert.False(row.IsDisabled);
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID != "BeforeInventoryAction") return;
                    if (fire != null) Zone.RemoveEntity(fire);
                    else flint.ApplyEffect(new WetEffect(1));
                }
            });
            Assert.False(Act(torch, row.Command));
            Assert.AreEqual(2, Strikes(flint));
            Assert.AreEqual(5, Strikes(spare));
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
        }
''' +s[i:])
