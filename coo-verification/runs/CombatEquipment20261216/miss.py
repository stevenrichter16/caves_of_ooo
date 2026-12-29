from pathlib import Path
d=Path(__file__).parent;tests=Path((d/'owned').read_text().splitlines()[0]);s=tests.read_text()
s=s.replace('StringAssert.DoesNotContain("distant", text);','StringAssert.Contains("N " + (range + 1) + "  distant (too far)", text);')
i=s.index('        [Test]\n        public void FirstContact_Eight')
tests.write_text(s[:i]+'''        [Test]
        public void FirstContact_DistanceNeverRevealsHiddenTargetsOrPromisesContactBeyondRange()
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var bolt = caster.GetPart<ActivatedAbilitiesPart>().GetAbility(Learn<Galvanism_ArcBolt>(caster).ActivatedAbilityID);
            Reveal(z);
            var frog = MarlbackScrabbler(z, 4, 16);
            var render = new RenderPart { DisplayName = "reedfrog" };
            frog.AddPart(render);
            StringAssert.Contains("SW 6  reedfrog (too far)", ReadAim(caster, z, bolt));
            render.Visible = false;
            StringAssert.DoesNotContain("too far", ReadAim(caster, z, bolt));
            render.Visible = true;
            z.GetCell(4, 16).IsVisible = false;
            StringAssert.DoesNotContain("reedfrog", ReadAim(caster, z, bolt));
            z.GetCell(4, 16).IsVisible = true;
            var obstacle = ThermalProp(z, 8, 12);
            obstacle.AddPart(new RenderPart { DisplayName = "mire" });
            string text = ReadAim(caster, z, bolt);
            StringAssert.Contains("SW 2  mire", text);
            StringAssert.DoesNotContain("reedfrog", text);
            z.RemoveEntity(obstacle);
            Assert.True(z.MoveEntity(frog, 5, 15));
            text = ReadAim(caster, z, bolt);
            StringAssert.Contains("SW 5  reedfrog", text);
            StringAssert.DoesNotContain("too far", text);
        }

'''+s[i:])
