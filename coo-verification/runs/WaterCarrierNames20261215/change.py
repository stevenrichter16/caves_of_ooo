from pathlib import Path
import sys
rw,ia,ly,g,rt=map(Path,sys.argv[1:])
def replace(p,prev,after):
 s=p.read_text();assert s.count(prev)==1,prev;p.write_text(s.replace(prev,after))
replace(ia,'        internal Entity WorldMenuInput;', '''        internal Entity WorldMenuInput;
        // Some submenus select a result (for example, a trail direction), not a different carried item.
        internal string WorldMenuChoice;''')
replace(ia,'        public const string Lay = ','''        public const string TrailMark = "mark trail";
        public const string Lay = ''')
replace(rw,'            internal Entity WorldTarget;', '''            internal Entity WorldTarget;
            internal string Group, WorldChoice;''')
replace(rw,'                if(q.WorldTarget!=null)row.AtVisibleEntity(zone,q.WorldTarget);','''                if (q.Group != null) row.InGroup(q.Group);
                row.WorldMenuChoice = q.WorldChoice;
                if(q.WorldTarget!=null)row.AtVisibleEntity(zone,q.WorldTarget);''')
replace(rw,'Hint="Leaves your own navigation note. It verifies no exit, water or danger; brushing it away returns no sand.",','''Group = ToolGroups.TrailMark, WorldChoice = note,
                    Hint="Spend 1 silver sand to leave your own note. Brushing it away returns no sand.",''')
replace(g,'            if (heading == ToolGroups.Cook)\n                return new InventoryAction("ToolGroup", "cook >>",', '''            if (heading == ToolGroups.TrailMark)
                return new InventoryAction("ToolGroup", "mark trail (1 silver sand) >>", ToolGroupPrefix + heading, '\\0', priority)
                    { Hint = "Leave a personal note here. Choose an arrow, exit, water or danger." };
            if (heading == ToolGroups.Cook)
                return new InventoryAction("ToolGroup", "cook >>",''')
replace(g,'                string name = ToolName(item);\n                if (!row.Shared', '''                if (!string.IsNullOrEmpty(row.WorldMenuChoice))
                {
                    row.Display = StorageLabels.WithMark(item, row.WorldMenuChoice);
                    continue;
                }
                string name = ToolName(item);
                if (!row.Shared''')
replace(ly,'                if (item == null || row.Shared) continue;', '                if (item == null || row.Shared || !string.IsNullOrEmpty(row.WorldMenuChoice)) continue;')
replace(rt,'        [Test] public void TrailNotePreviewReplacesStaleQuotesAndRecoversEveryChoice()', '''        [TestCase(false)] [TestCase(true)]
        public void MarkedSandKeepsTheChosenStackAndCannotPayForAPreviousTile(bool move)
        {
            var floor = Place("Rubble", 10, 10);
            var keep = Carry("SilverSand");
            keep.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 2, Text = "Keep" });
            var use = Carry("SilverSand");
            use.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 4, Text = "Trail" });
            var parent = CellMenu(10, 10).Single(row => row.Display == "mark trail (1 silver sand) >>");
            var children = WorldMenuLayout.Children(Zone.GetCell(10, 10), Actor,
                WorldInteractionSystem.ToolGroupHeading(parent.Command), floor, false);
            var exits = children.Where(row => row.Display.StartsWith("exit")).ToArray();
            Assert.AreEqual(2, exits.Length);
            var choice = exits.Single(row => row.Display.Contains("Trail"));
            Assert.AreSame(use, choice.Via);
            if (move)
            {
                Assert.True(Zone.RemoveEntity(Actor));
                Assert.True(Zone.AddEntity(Actor, 11, 10));
            }
            Assert.AreEqual(!move, ChooseRow(choice, 10, 10));
            Assert.AreEqual(move, Pack.Objects.Contains(use));
            Assert.True(Pack.Objects.Contains(keep));
        }

        [Test] public void TrailNotePreviewReplacesStaleQuotesAndRecoversEveryChoice()''')
