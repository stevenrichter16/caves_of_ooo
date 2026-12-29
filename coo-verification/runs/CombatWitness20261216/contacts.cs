        [TestCase(true)] [TestCase(false)]
        public void Bystander_AConcealedParryKeepsItsOutcomePrivate(bool hidden)
        {
            var other = f.Actor(new LongBlades_Deflect(), x:11, y:11);
            other.GetPart<RenderPart>().DisplayName = "Copperstripe";
            other.GetPart<RenderPart>().Visible = !hidden;
            var strike = CombatSystem.PerformSingleAttack(east, other, incoming, true, f.Zone, new ComposableRiposteTests.Rolls(0));
            Assert.AreEqual(MeleeStrikeOutcome.FullParry, strike.Outcome);
            Assert.AreEqual(!hidden, Log.Contains("Copperstripe"), Log);
            Assert.AreEqual(!hidden, Log.Contains("parries"), Log);
            if (hidden) StringAssert.Contains("attacks something", Log);
        }

        [Test] public void Bystander_EquipmentStillDropsWhenItsOwnerDiesUnseen()
        {
            var other = f.Actor(x:11, y:11);
            var item = BladeDefense.FindLongBlade(other).ParentEntity;
            other.GetPart<RenderPart>().DisplayName = "Copperstripe";
            other.GetPart<RenderPart>().Visible = false;
            other.GetStat("Hitpoints").BaseValue = 1;
            CombatSystem.PerformSingleAttack(east, other, incoming, true, f.Zone, new ComposableRiposteTests.Rolls());
            Assert.True(CombatSystem.IsDeathHandled(other));
            Assert.AreSame(f.Zone.GetCell(11,11), f.Zone.GetEntityCell(item));
            StringAssert.DoesNotContain("Copperstripe", Log);
            StringAssert.DoesNotContain("falls to the ground", Log);
        }

        [Test] public void Bystander_AHiddenThrowerDoesNotRevealItsLoadout()
        {
            var other = Neighbor(11, 11, "Copperstripe");
            var stone = Stone(east);
            east.GetPart<RenderPart>().Visible = false;
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(stone,11,11,new Random(42)), east, f.Zone);
            Assert.True(result.Success, Log);
            StringAssert.Contains("Copperstripe", Log);
            StringAssert.DoesNotContain("adder", Log);
            StringAssert.DoesNotContain("stone", Log);
            Assert.AreSame(f.Zone.GetCell(11,11), f.Zone.GetEntityCell(stone));
        }

