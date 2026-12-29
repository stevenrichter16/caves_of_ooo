        private sealed class DropReaction : Part
        {
            public override string Name => "DropReaction";
            public string At = "AfterUnequip";
            public Action Act;
            public int Announced, Voluntary;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "WeaponDisarmed") Announced++;
                if (e.ID == "BeforeDrop" || e.ID == "AfterDrop") Voluntary++;
                if (e.ID == At) { var one = Act; Act = null; one?.Invoke(); }
                return true;
            }
        }

        [TestCase("move")]
        [TestCase("leave")]
        [TestCase("actor moves")]
        [TestCase("redirect")]
        [TestCase("change owner")]
        [TestCase("blocked ground")]
        [TestCase("replace")]
        [TestCase("change hands")]
        public void InterruptedContactPreservesIndependentChanges(string cause)
        {
            var (atk, def, item, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            var inv = def.GetPart<InventoryPart>();
            var hands = def.GetPart<Body>().GetPartsByType("Hand");
            var replacement = MakeWeapon("replacement", "Cutting");
            var reaction = new DropReaction { At = cause == "replace" ? "BeforeUnequip" : "AfterUnequip" };
            def.AddPart(reaction);
            reaction.Act = () =>
            {
                switch (cause)
                {
                    case "move": zone.MoveEntity(def, 7, 5); break;
                    case "leave": zone.RemoveEntity(def); break;
                    case "actor moves": zone.MoveEntity(atk, 4, 5); break;
                    case "redirect": inv.RemoveObject(item); zone.AddEntity(item, 5, 5); break;
                    case "change owner": inv.RemoveObject(item); atk.GetPart<InventoryPart>().AddObject(item); break;
                    case "blocked ground": item.SetTag("Vegetation"); def.SetTag("Barren"); break;
                    case "replace":
                        inv.UnequipFromBodyPart(hands[0]);
                        inv.EquipToBodyPart(replacement, hands[0]);
                        break;
                    case "change hands": inv.EquipToBodyPart(item, hands[1]); break;
                }
            };
            var ctx = new SkillEventContext { Attacker = atk, Zone = zone, Rng = new Random(0) };
            Assert.False(skill.OnCommand(ctx), cause);
            Assert.IsNull(reaction.Act);
            Assert.Zero(reaction.Announced);
            Assert.Zero(reaction.Voluntary);
            StringAssert.Contains("interrupted", MessageLog.GetLast().ToLowerInvariant());
            Assert.False(MessageLog.GetMessages().Any(s => s.Contains("unequips ") || s.Contains("to the ground")));
            Assert.AreSame(zone.GetCell(cause == "actor moves" ? 4 : 5, 5), zone.GetEntityCell(atk));
            Assert.AreSame(cause == "leave" ? null : zone.GetCell(cause == "move" ? 7 : 6, 5), zone.GetEntityCell(def));
            Assert.AreSame(cause == "redirect" ? zone.GetCell(5, 5) : null, zone.GetEntityCell(item));
            bool detached = cause == "redirect" || cause == "change owner";
            Assert.AreSame(cause == "replace" ? replacement : detached || cause == "change hands" ? null : item, hands[0].Equipped);
            Assert.AreSame(cause == "change hands" ? item : null, hands[1].Equipped);
            Assert.AreEqual(cause == "replace", inv.Objects.Contains(item));
            Assert.AreEqual(cause == "change owner", atk.GetPart<InventoryPart>().Objects.Contains(item));
            Assert.AreSame(cause == "change owner" ? atk : cause == "replace" ? def : null, item.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(detached || cause == "replace" ? null : def, item.GetPart<PhysicsPart>().Equipped);
        }

        [TestCase("BeforeUnequip")]
        [TestCase("AfterUnequip")]
        [TestCase("BeforeDrop")]
        public void OrdinaryEquippedDropDoesNotFollowAnInterruptedOwner(string at)
        {
            var (_, def, item, zone, _) = Fixture();
            zone.AddEntity(def, 6, 5);
            var reaction = new DropReaction { At = at, Act = () => zone.MoveEntity(def, 7, 5) };
            def.AddPart(reaction);
            Assert.False(InventorySystem.Drop(def, item, zone));
            Assert.AreSame(zone.GetCell(7, 5), zone.GetEntityCell(def));
            Assert.IsNull(zone.GetEntityCell(item));
            Assert.True(InventorySystem.IsEquipped(def, item));
            Assert.False(MessageLog.GetMessages().Any(s => s.Contains("unequips ") || s.Contains("drops ")));
        }

        [Test]
        public void AllHeldMeleeTypesKeepTheirExactSlotsOrDropOnce()
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
            int eligible = 0;
            foreach (var pair in factory.Blueprints.Where(p => p.Value.Parts.ContainsKey("Equippable")))
            {
                var item = factory.CreateEntity(pair.Key);
                if (item?.GetPart<MeleeWeaponPart>() == null || item.HasPart<SpatialFootprintPart>()
                    || item.GetPart<EquippablePart>()?.GetSlotArray().Any(s => s.Trim() == "Hand") != true) continue;
                eligible++;
                var (atk, _, _, zone, skill) = Fixture();
                var def = factory.CreateEntity("Player");
                var inv = def.GetPart<InventoryPart>();
                Assert.True(inv.AddObject(item), pair.Key);
                Assert.True(InventorySystem.Equip(def, item), pair.Key);
                var parts = def.GetPart<Body>().GetParts();
                var exact = parts.Where(p => p.Equipped == item).ToList();
                Assert.IsNotEmpty(exact);
                zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
                var reaction = new DropReaction { Act = () => zone.MoveEntity(def, 7, 5) };
                def.AddPart(reaction);
                var context = new SkillEventContext { Attacker = atk, Zone = zone, Rng = new Random(0) };
                Assert.False(skill.OnCommand(context), pair.Key);
                CollectionAssert.AreEqual(exact, parts.Where(p => p.Equipped == item).ToList(), pair.Key);
                Assert.False(inv.Objects.Contains(item), pair.Key);
                Assert.IsNull(zone.GetEntityCell(item));
                Assert.Zero(reaction.Announced);
                Assert.True(zone.MoveEntity(def, 6, 5));
                Assert.True(skill.OnCommand(context), pair.Key);
                Assert.AreSame(zone.GetCell(6, 5), zone.GetEntityCell(item));
                Assert.False(inv.Contains(item), pair.Key);
                Assert.False(parts.Any(p => p.Equipped == item), pair.Key);
                Assert.AreEqual(1, reaction.Announced);
                Assert.Zero(reaction.Voluntary);
            }
            TestContext.WriteLine($"Checked {eligible} held melee definitions, interrupted and stationary.");
            Assert.Positive(eligible);
        }

