from pathlib import Path
d=Path(__file__).parent
p=Path((d/'owned').read_text().splitlines()[1])
s=p.read_text().replace('''        [Test] public void ABlankStalagmiteExplainsTheBlockedStepWithoutChangingSavedText()
        {
            var target = factory.CreateEntity("Stalagmite");''','''        [TestCase("Stalagmite"), TestCase("HollowStump"), TestCase("BrokenCapacitor")]
        [TestCase("CompassStoneNorth"), TestCase("CompassStoneEast")]
        [TestCase("CompassStoneSouth"), TestCase("CompassStoneWest")]
        public void ABlankObstacleExplainsTheBlockedStepWithoutChangingSavedText(string blueprint)
        {
            var target = factory.CreateEntity(blueprint);''')
s=s.replace('A band of red stone crosses the spire.', 'A pale stripe runs down one side.')
s=s.replace('        [TestCase("SandstoneWall"), TestCase("Rock"), TestCase("OreCache"), TestCase("Rubble")]','''        [TestCase("SandstoneWall"), TestCase("Rock"), TestCase("OreCache"), TestCase("Rubble")]
        [TestCase("IceWall"), TestCase("Wall"), TestCase("CinderholdOilRecoveryTray")]''')
s=s.replace('ObstaclesKeepTheirOwnReadingsAndLooseStoneStaysPassable','OtherSceneryKeepsItsOwnReadings')
p.write_text(s)
