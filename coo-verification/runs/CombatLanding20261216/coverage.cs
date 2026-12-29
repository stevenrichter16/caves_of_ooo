        sealed class LowRoll : System.Random
        {
            public override int Next(int maxValue) => 0;
        }

        [Test] public void EveryShippedSlipperyCoatingReportsOnlyTheVisibleFootAndKeepsItsSlide()
        {
            var liquids = Directory.GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/LiquidDefinitions"), "*.json")
                .SelectMany(path => JsonUtility.FromJson<LiquidDefinitionCollection>(File.ReadAllText(path)).Liquids)
                .Select(row => row.Id).Distinct().Select(LiquidRegistry.Get)
                .Where(def => def.Slippery && def.SlipChance > 0).ToArray();
            Assert.IsNotEmpty(liquids);
            LiquidSlipSystem.TestRng = new LowRoll();
            foreach (var def in liquids)
            foreach (bool visible in new[] { true, false })
            {
                var zone = new Zone("Z");
                foreach (var cell in zone.Cells) cell.Explored = cell.IsVisible = true;
                Creature(zone, 10, 10, "you").Tags["Player"] = "";
                Creature(zone, 10, 9);
                var mover = Creature(zone, 13, 10);
                zone.RemoveEntity(mover);
                mover.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
                Assert.True(zone.AddEntity(mover, 13, 10));
                zone.TileState.WriteCoating(11, 10, def.Id, 4);
                zone.GetCell(11, 10).IsVisible = visible;
                MessageLog.Clear();
                Assert.True(MovementSystem.ForceMoveTo(mover, zone, 12, 10));
                Assert.AreEqual((13, 10), zone.GetEntityPosition(mover), def.Id);
                CollectionAssert.AreEqual(visible ? new[] { "marlback (east) slips on the " + def.DisplayName + "!" } : new string[0],
                    MessageLog.GetMessages().Where(s => s.Contains("slips on")).ToArray(), def.Id);
            }
        }

