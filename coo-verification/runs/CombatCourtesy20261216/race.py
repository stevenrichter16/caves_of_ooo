from pathlib import Path
p=Path('Assets/Tests/EditMode/Presentation/Input/VaultCursorInputTests.cs')
s=p.read_text()
a=s.index('        [TestCase("dark")]')
s=s[:a]+'''        sealed class BeforeSkill : Part
        {
            public override string Name => "BeforeSkill";
            public Action Change;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "CommandFlurry") Change();
                return true;
            }
        }

        [TestCase("replacement")] [TestCase("hide")] [TestCase("new equipment")] [TestCase("foe leaves")]
        public void EarlierEventHandlersCannotRedirectAnAttack(string change)
        {
            var replacement = AbilityClarityTestSupport.Actor("visitor");
            replacement.Tags.Remove("Player");
            if (change == "foe leaves") other.GetPart<BrainPart>().SetPersonallyHostile(actor,false);
            int observed = 0;
            var before = new BeforeSkill { Change = () => {
                observed++;
                if (change == "hide") other.GetPart<RenderPart>().Visible = false;
                else if (change == "new equipment") Equip(actor,"Piercing");
                else { zone.RemoveEntity(other); zone.AddEntity(replacement,11,10); }
            }};
            actor.AddPart(before);
            actor.Parts.Remove(before);
            actor.Parts.Insert(0,before);
            Choose(new ShortBlades_Flurry(),change == "new equipment" ? null : "Piercing");
            if (change == "hide" || change == "replacement")
            {
                Unspent("AwaitingAttackConfirm");
                Call("ResolveAttackConfirmation",true);
            }
            Assert.AreEqual(1,observed);
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual(tick,turns.TickCount);
            Assert.Zero(ability.CooldownRemaining);
            Assert.AreEqual(100,replacement.GetStatValue("Hitpoints"));
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            StringAssert.Contains("changed",MessageLog.GetLast());
        }

'''+s[a:]
s=s.replace('Assert.Greater(turns.TickCount,tick);','Assert.AreEqual(tick+10,turns.TickCount);')
p.write_text(s)
