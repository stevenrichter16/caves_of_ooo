from pathlib import Path
t=Path('Assets/Tests/EditMode/Gameplay')
def before(p,anchor,s):
 p=t/p;a=p.read_text();assert a.count(anchor)==1; p.write_text(a.replace(anchor,s+anchor))
before('Effects/BerserkEffectTests.cs','        [Test]\n        public void Berserk_OnApply_', '''        [TestCase(5, " for 5 turns")]
        [TestCase(1, " for 1 turn")]
        [TestCase(Effect.DURATION_INDEFINITE, "")]
        public void FocusDescribesTheModifiersAndControl(int duration, string time)
        {
            var effect = new BerserkEffect(duration);
            string expected = "Berserk" + time + ". +5 Strength, -2 dodge. No forced attacks.";
            Assert.AreEqual(expected, EffectDescriber.Describe(effect));
            Assert.True(MakeFighter().ApplyEffect(effect));
            Assert.AreEqual(expected, EffectDescriber.Describe(effect));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void FocusOmitsMissingAttributes(bool strength, bool dodge)
        {
            var actor = MakeFighter();
            if (!strength) actor.Statistics.Remove("Strength");
            if (!dodge) actor.Statistics.Remove("DV");
            var effect = new BerserkEffect();
            Assert.True(actor.ApplyEffect(effect));
            string text = EffectDescriber.Describe(effect);
            Assert.AreEqual(strength, text.Contains("+5 Strength"));
            Assert.AreEqual(dodge, text.Contains("-2 dodge"));
            StringAssert.Contains("No forced attacks.", text);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        public void VisibilityIsCheckedAtEachBoundary(bool start, bool end)
        {
            var actor = MakeFighter();
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 4, 5));
            var cell = zone.GetCell(4, 5);
            cell.IsVisible = start;
            Assert.True(actor.ApplyEffect(new BerserkEffect(), null, zone));
            Assert.AreEqual(15, actor.GetStatValue("Strength"));
            Assert.AreEqual(start ? 1 : 0, MessageLog.GetRecent(10).Count);
            MessageLog.Clear();
            cell.IsVisible = end;
            actor.RemoveEffect<BerserkEffect>();
            Assert.AreEqual(10, actor.GetStatValue("Strength"));
            Assert.AreEqual(end ? 1 : 0, MessageLog.GetRecent(10).Count);
        }

        [TestCase(-1, 5)]
        [TestCase(5, -1)]
        public void RefreshDoesNotShortenAnIndefiniteEffect(int original, int incoming)
        {
            var actor = MakeFighter();
            Assert.True(actor.ApplyEffect(new BerserkEffect(original)));
            Assert.True(actor.ApplyEffect(new BerserkEffect(incoming)));
            Assert.AreEqual(Effect.DURATION_INDEFINITE, actor.GetEffect<BerserkEffect>().Duration);
            Assert.AreEqual(15, actor.GetStatValue("Strength"));
            Assert.AreEqual(-2, actor.GetStatValue("DV"));
        }

''')
before('Skills/SkillActiveAbilityBehaviorTests.cs','        [Test]\n        public void Berserk_WithAxeEquipped_', '''        private sealed class RefuseStatus : Part
        {
            public override string Name => "RefuseTrialStatus";
            public bool Enabled = true;
            public int Attempts;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeApplyEffect") return true;
                Attempts++;
                return !Enabled;
            }
        }

        [TestCase("Berserk", "CommandAxeBerserk")]
        [TestCase("Hibernate", "CommandHibernate")]
        [TestCase("Hearthwarm", "CommandHearthwarm")]
        public void ADeclinedPrimaryEffectKeepsTheActionAndAllowsAnImmediateRetry(string name, string command)
        {
            var actor = MakeBodiedCreature("you");
            actor.SetTag("Player");
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 7, 7));
            var receiver = MakeBodiedCreature("neighbor");
            receiver.AddPart(new ThermalPart());
            Assert.True(zone.AddEntity(receiver, 8, 7));
            EquipInPrimary(actor, MakeWeaponEntity("hatchet", "1d6", "Cutting Axe"));
            BaseSkillPart skill = name switch
            {
                "Berserk" => new Axe_Berserk(),
                "Hibernate" => new Cryomancy_Hibernate(),
                _ => new Pyromancy_Hearthwarm()
            };
            var skills = actor.GetPart<SkillsPart>();
            Assert.True(skills.AddSkill(skill, source: "test"));
            var ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            var veto = new RefuseStatus();
            actor.AddPart(veto);
            bool Cast(out bool blocks) => skills.TryRouteSkillCommand(command, zone, new Random(32),
                1, 0, zone.GetCell(7, 7), zone.GetCell(8, 7), 1, out blocks);
            MessageLog.Clear();
            Assert.False(Cast(out var blocked));
            Assert.False(blocked);
            Assert.AreEqual(1, veto.Attempts);
            Assert.AreEqual(0, ability.CooldownRemaining);
            Assert.IsEmpty(actor.GetPart<StatusEffectsPart>().GetAllEffects());
            Assert.AreEqual(16, actor.GetStatValue("Strength"));
            Assert.AreEqual(0, actor.GetStatValue("DV"));
            Assert.AreEqual(1, MessageLog.GetRecent(10).Count);
            StringAssert.Contains(name, MessageLog.GetLast());
            veto.Enabled = false;
            Assert.True(Cast(out _));
            Assert.AreEqual(2, veto.Attempts);
            Assert.AreEqual(ability.MaxCooldown, ability.CooldownRemaining);
            Assert.Greater(ability.CooldownRemaining, 0);
            Assert.AreEqual(1, actor.GetPart<StatusEffectsPart>().GetAllEffects().Count);
            Assert.False(Cast(out _));
            Assert.AreEqual(2, veto.Attempts);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingRequirementOnlyAddressesAnObserver(bool player)
        {
            var actor = MakeBodiedCreature(player ? "you" : "scout");
            if (player) actor.SetTag("Player");
            var skills = actor.GetPart<SkillsPart>();
            Assert.True(skills.AddSkill(new Axe_Berserk(), source: "test"));
            MessageLog.Clear();
            Assert.False(skills.TryRouteSkillCommand("CommandAxeBerserk"));
            if (player) Assert.AreEqual("Equip an axe to use Berserk.", MessageLog.GetLast());
            else Assert.IsEmpty(MessageLog.GetRecent(10));
        }

''')
before('AI/DensityCombatTacticsTests.cs','        [Test] public void BerserkRequiresEquippedAxeAndNearbyEnemy()', '''        [TestCase("Hatchet")]
        [TestCase("Battleaxe")]
        [TestCase("BreacherCleaver")]
        public void BerserkHasTheSameCostAndStatTradeAcrossAllAuthoredAxes(string item)
        {
            var actor = f.Actor(skills: "Axe_Berserk");
            f.Equip(actor, item);
            var target = f.Target(11, 10);
            int str = actor.GetStatValue("Strength");
            int dodge = CombatSystem.GetDV(actor);
            int hp = target.GetStatValue("Hitpoints");
            Assert.True(f.Cast(actor, target));
            Assert.AreEqual(hp, target.GetStatValue("Hitpoints"));
            Assert.AreEqual(str + BerserkEffect.STR_BONUS, actor.GetStatValue("Strength"));
            Assert.AreEqual(dodge - BerserkEffect.DV_PENALTY, CombatSystem.GetDV(actor));
            Assert.AreEqual(Axe_Berserk.COOLDOWN, DensityCombatFixture.Ability(actor).CooldownRemaining);
            Assert.False(f.Cast(actor, target));
            Assert.AreEqual(hp, target.GetStatValue("Hitpoints"));
        }

''')
