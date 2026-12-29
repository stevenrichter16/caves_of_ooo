from pathlib import Path
import sys
test,core,view=map(Path,sys.argv[1:])
s=test.read_text().replace('int selected = rows.FindIndex(row => row.Item2 == contents.IndexOf(item));','Assert.True(contents.Contains(item), "Select a physical stack, not a merged-away donor.");\n            int selected = rows.FindIndex(row => row.Item2 == contents.IndexOf(item));')
s=s.replace('var clay = Enumerable.Range(0, 3).Select(i => Stock(box, "FireClay")).OrderBy(i => i.ID, StringComparer.Ordinal).ToArray();','''// As in the loaded Sill box, keep three distinct physical units.
            // AddItem would merge these fixtures before we opened the menu.
            var clay = Enumerable.Range(0, 3).Select(i => Factory.CreateEntity("FireClay")).OrderBy(i => i.ID, StringComparer.Ordinal).ToArray();
            foreach (var unit in clay)
            {
                box.GetPart<ContainerPart>().Contents.Add(unit);
                unit.GetPart<PhysicsPart>().InInventory = box;
                unit.GetPart<StackerPart>().StackCount = 1;
            }''')
s=s.replace('[TestCase("late pack limit")] [TestCase("other clay")]','[TestCase("item hidden")] [TestCase("different viewer")] [TestCase("different zone")]\n        [TestCase("late pack limit")] [TestCase("other clay")]').replace('case "claimed": clay.SetTag("Owned"); break;', '''case "claimed": clay.SetTag("Owned"); break;
                case "item hidden": clay.GetPart<RenderPart>().Visible = false; break;
                case "different viewer": picker.PlayerEntity = Factory.CreateEntity("Dagger"); break;
                case "different zone": picker.CurrentZone = null; break;''')
test.write_text(s)
s=core.read_text().replace('internal bool Current(Entity selected)\n                => selected == item && stock.ToolBoxAccessible()', '''internal bool Current(Entity selected, Entity viewer, Zone scene)
                => viewer == actor && scene == zone && selected == item && !MaterialProcessService.IsProtected(stock.Box)
                    && stock.ToolBoxAccessible()''').replace('!Current(item)) return false;', '!Current(item, actor, zone)) return false;')
core.write_text(s)
s=view.read_text().replace('private bool CanShowCraftWith()', '''private bool SourceCurrent()
        {
            var item = BoxItem();
            return item != null && _boxSource.Current(item, PlayerEntity, CurrentZone)
                && InventoryDecisionDetails.CanInspectLoot(PlayerEntity, CurrentZone, item, _sourceContainer);
        }

        private bool CanShowCraftWith()''')
s=s.replace('_boxSource.Current(BoxItem())','SourceCurrent()').replace('bool current = _boxSource.Current(item);','bool current = SourceCurrent();').replace('if (!SourceCurrent()) { Render(); return; }','''var pointer = ReadLedgerPointer(out bool clicked);
            Vector2 point = default;
            bool pressed = clicked && _ledgerView.TryPoint(pointer, out point);
            if (pressed && BackButton.Contains(point)) { BackFromBoxRecipes(); return; }
            // The pickup modal pauses play. Validate on a decision or redraw,
            // without walking all the stock in the zone every idle frame.
            if (_boxRefusal == BoxChanged) return;''')
s=s.replace('''            var pointer = ReadLedgerPointer(out bool clicked);
            if (!clicked || !_ledgerView.TryPoint(pointer, out var point)) return;
            if (BackButton.Contains(point)) { BackFromBoxRecipes(); return; }
            if (MakeButton.Contains(point))''','''            if (!pressed) return;
            if (MakeButton.Contains(point))''')
s=s.replace('bool ready = current &&', 'if (!current) _boxRefusal = BoxChanged;\n            bool ready = current &&')
view.write_text(s)
