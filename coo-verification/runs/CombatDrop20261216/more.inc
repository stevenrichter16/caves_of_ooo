        [Test]
        public void RedirectIntoMatchingStackDoesNotRestoreASpentIdentity()
        {
            var (atk, def, item, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            var twin = MakeWeapon("longsword", "Cutting LongBlades");
            item.AddPart(new StackerPart());
            twin.AddPart(new StackerPart());
            var dest = atk.GetPart<InventoryPart>();
            var source = def.GetPart<InventoryPart>();
            Assert.True(dest.AddObject(twin));
            def.AddPart(new DropReaction { Act = () =>
            {
                source.RemoveObject(item);
                dest.AddObject(item);
            }});
            Assert.False(skill.OnCommand(new SkillEventContext { Attacker = atk, Zone = zone }));
            Assert.AreEqual(2, twin.GetPart<StackerPart>().StackCount);
            Assert.Zero(item.GetPart<StackerPart>().StackCount);
            Assert.False(source.Contains(item));
            Assert.False(dest.Contains(item));
            Assert.IsNull(item.SpatialZone);
            Assert.IsNull(item.GetPart<PhysicsPart>().Equipped);
        }

        [Test]
        public void InterruptedDispatchRestoresBonusesThenOrdinaryDropFiresOnce()
        {
            var (atk, def, item, zone, _) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            Assert.True(InventorySystem.UnequipItem(def, item));
            def.Statistics["Strength"] = new Stat { Owner = def, Name = "Strength", BaseValue = 10, Min = 0, Max = 30 };
            item.GetPart<EquippablePart>().EquipBonuses = "Strength:2";
            Assert.True(InventorySystem.Equip(def, item));
            Assert.AreEqual(12, def.GetStatValue("Strength"));
            var reaction = new DropReaction { Act = () => zone.MoveEntity(def, 7, 5) };
            def.AddPart(reaction);
            MessageLog.Clear();
            var cmd = GameEvent.New("CommandDisarm");
            cmd.SetParameter("Zone", (object)zone);
            cmd.SetParameter("SourceCell", (object)zone.GetCell(5, 5));
            cmd.SetParameter("TargetCell", (object)zone.GetCell(6, 5));
            cmd.SetParameter("DirectionX", 1);
            cmd.SetParameter("DirectionY", 0);
            atk.FireEventAndRelease(cmd);
            Assert.AreSame(zone.GetCell(7, 5), zone.GetEntityCell(def));
            Assert.AreEqual(12, def.GetStatValue("Strength"));
            Assert.True(InventorySystem.IsEquipped(def, item));
            Assert.Zero(reaction.Voluntary);
            Assert.Zero(reaction.Announced);
            Assert.True(InventorySystem.Drop(def, item, zone));
            Assert.AreEqual(10, def.GetStatValue("Strength"));
            Assert.AreSame(zone.GetCell(7, 5), zone.GetEntityCell(item));
            Assert.AreEqual(2, reaction.Voluntary);
            Assert.Zero(reaction.Announced);
            Assert.AreEqual(1, MessageLog.GetMessages().Count(x => x.Contains(" drops ")));
            Assert.False(MessageLog.GetMessages().Any(x => x.Contains(" unequips ")));
        }

