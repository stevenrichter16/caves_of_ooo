from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/World/NaturalCropRainTests.cs')
s=p.read_text()
i=s.index('        [Test] public void ShowerPreviewEveryReplanted')
s=s[:i]+'''        [Test] public void ShowerPreviewConsecutiveRainCanReachTheSameBedAgain()
        {
            // Sodden can stay visibly rainy across two separate collection windows.
            int slot = Enumerable.Range(0, WorldMap.Width * WorldMap.Height).First(n =>
                manager.WorldMap.GetBiome(n % WorldMap.Width, n / WorldMap.Width) == BiomeType.Sodden);
            Zone.ZoneID = WorldMap.ToZoneID(slot % WorldMap.Width, slot / WorldMap.Width, 0);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { [Zone.ZoneID] = Zone }, Zone.ZoneID,
                new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = Zone;
            int wet = Enumerable.Range(0, RegionalWeather.CycleWindows - 1).First(n =>
                RegionalWeather.IsRainWindow(manager.WorldSeed, BiomeType.Sodden, n)
                && RegionalWeather.IsRainWindow(manager.WorldSeed, BiomeType.Sodden, n + 1));
            GoToWindow(wet);
            var owner = Crop();
            var cell = Zone.GetEntityCell(owner);
            cell.Objects.Single(o => o.HasPart<CultivatedSoilPart>()).GetPart<CultivatedSoilPart>().LastNaturalRainWindow = wet;
            Assert.That(ReadBed(owner), Does.Contain("all the rain it can for now"));
            GoToWindow(wet + 1);
            Assert.That(ReadBed(owner), Does.Contain("open to the shower"));
            Assert.AreEqual(0, CropState(owner).MoistureTicks);
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, CropState(owner).MoistureTicks);
        }

'''+s[i:]
s=s.replace("won't water this bed again","all the rain it can for now").replace("won't water","all the rain")
p.write_text(s)
p=Path('Assets/Scripts/Gameplay/Farming/CropRain.cs');s=p.read_text().replace("This shower won't water this bed again.","This bed has caught all the rain it can for now.");p.write_text(s)
