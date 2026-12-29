from pathlib import Path
import sys
p=Path(sys.argv[1]);s=p.read_text()
pos=s.index('        [TestCase("value")] [TestCase("weight")] [TestCase("payload")]')
s=s[:pos]+'''        [Test] public void HousingPlanPackListDoesNotClaimSiteProgress()
        {
            var plan = BuyDrawing(Keeper());
            var panel = Carry("TimberWallPanel");
            Assert.True(Pack.RemoveObject(panel));
            Assert.True(Zone.AddEntity(panel, 21, 12));
            string text = ReadPlan(plan);
            StringAssert.Contains("Missing from pack", text);
            StringAssert.Contains("already placed", text);
            StringAssert.Contains("41 lb", text);
        }

        [Test] public void HousingPlanDistinguishesThinShadeFromAnIntactCanopy()
        {
            var plan = BuyDrawing(Keeper());
            var shade = Carry("CampAwning");
            Assert.True(shade.ApplyEffect(new BrokenEffect()));
            StringAssert.Contains("shade only", ReadPlan(plan));
            Carry("CampAwning");
            StringAssert.DoesNotContain("shade only", ReadPlan(plan));
        }

        [Test] public void HousingPlanPreviewIncludesStrengthEvenWithoutAHardLimit()
        {
            var plan = BuyDrawing(Keeper());
            Pack.MaxWeight = -1;
            Actor.GetStat("Strength").BaseValue = 2;
            Assert.Less(Pack.GetMaxCarryWeight(), 41);
            StringAssert.Contains("lb short", ReadPlan(plan));
        }

'''+s[pos:]
p.write_text(s)
