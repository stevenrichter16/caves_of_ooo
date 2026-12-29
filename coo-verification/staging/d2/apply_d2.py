N='/Users/steven/coo-verification/clone'
def patch(rel, old, new, count=1):
    p=f'{N}/{rel}'; s=open(p).read(); assert s.count(old)==count, (rel, s.count(old), old[:70]); open(p,'w').write(s.replace(old,new)); print('patched', rel)
patch('Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs', '''                    "DR",
                    inventoryState.Drams.ToString())
            };
''', '''                    "DR",
                    inventoryState.Drams.ToString()),
                // D.2 (Docs/DAY-TO-DAY.md): the time of day, in the zone's own vocabulary, and the day.
                TimeLine(zone)
            };
''')
patch('Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs', '''        private static string ComposeDualLine(string leftLabel, string leftValue, string rightLabel, string rightValue)''', '''        /// <summary>"TM Dusk | DY 3": the band of the world clock (surface names, or the catacomb
        /// names below ground) and the day, counted from one.</summary>
        public static string TimeLine(Zone zone)
        {
            int tick = WorldClock.CurrentTick; if (tick < 0) tick = 0;
            string band = WorldClock.BandName(WorldClock.GetBand(tick), WorldMap.GetDepth(zone?.ZoneID));
            return ComposeDualLine("TM", band, "DY", (tick / WorldClock.DayLengthTicks + 1).ToString());
        }

        private static string ComposeDualLine(string leftLabel, string leftValue, string rightLabel, string rightValue)''')
patch('Assets/Scripts/Presentation/Rendering/SidebarRenderer.cs', 'List<string> vitals = SidebarTextFormatter.FormatVitals(snapshot, contentWidth, 7);', 'List<string> vitals = SidebarTextFormatter.FormatVitals(snapshot, contentWidth, 8); // D.2: five vitals lines (time added) plus status')
# the four-line pin becomes five: a deliberate premise change (the time line is new)
patch('Assets/Tests/EditMode/Presentation/Rendering/SidebarStateBuilderTests.cs', '''            CollectionAssert.AreEqual(
                new[]
                {
                    "HP 25/30 | MP 3",
                    "LV 2 | XP 10/220",
                    "AV 0 | DV 6",
                    "WT 12/150 | DR 27"
                },
                snapshot.VitalLines);''', '''            CollectionAssert.AreEqual(
                new[]
                {
                    "HP 25/30 | MP 3",
                    "LV 2 | XP 10/220",
                    "AV 0 | DV 6",
                    "WT 12/150 | DR 27"
                },
                snapshot.VitalLines.Take(4).ToArray());
            // D.2 (Docs/DAY-TO-DAY.md): a fifth line carries the time of day.
            Assert.AreEqual(5, snapshot.VitalLines.Count); StringAssert.StartsWith("TM ", snapshot.VitalLines[4]);''')
print('D.2 applied')
