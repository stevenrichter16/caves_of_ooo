from pathlib import Path
import sys
p=Path(sys.argv[1])
t=p.read_text().replace('        static string CaptureIdentity(Entity actor, InventoryScreenData.ItemDisplay display, bool merchantExtras)\n','''        static readonly FieldInfo[] PanelCondition = typeof(DestructiblePart)
            .GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();

        // A placement choice only. Never use this key to merge inventory entries
        // or to replace the exact piece on a command. History stays on the piece.
        internal static string PackedPanelKey(Entity actor, Entity item)
        {
            if (!PackableFixturePart.IsStructure(item) || PackableFixturePart.IsDoorway(item)
                || item.GetPart<PackableFixturePart>() is not { SetTick: -1, CampName: "" }
                || item.GetPart<DestructiblePart>() is not { HP: > 0, Gone: false } wood || wood.HP != wood.MaxHP
                || item.HasPart<StackerPart>() || item.HasPart<InstallationMarkerPart>()
                || item.HasPart<StatusEffectsPart>() || item.GetPart<PhysicsPart>() is not { Solid: false }
                || !LooseStock.IsFree(item) || !StorageLabels.CanEdit(actor, item)
                || item.HasPart<InstallablePart>() && item.GetPart<InstallablePart>() is not
                    { State: InstallablePart.Loose, Mode: InstallablePart.Portable }) return null;
            return CaptureIdentity(actor, new InventoryScreenData.ItemDisplay { Item = item, StackCount = 1 }, false, true);
        }

        static string CaptureIdentity(Entity actor, InventoryScreenData.ItemDisplay display, bool merchantExtras, bool panel = false)
''')
t=t.replace('                bool extra = merchantExtras ?', '''                bool extra = merchantExtras ?''').replace('&& (packedTray || (type != typeof(PackableFixturePart)', '&& (packedTray || panel && (type == typeof(PackableFixturePart) || type == typeof(InstallablePart)) || (type != typeof(PackableFixturePart)')
t=t.replace('                if ((!Known.Contains(type)', '''                if (panel && type == typeof(DestructiblePart)) { extra = true; extraFields = PanelCondition; }
                if ((!Known.Contains(type)''')
t=t.replace('                Add(key, type.FullName);','''                if (panel && type == typeof(InstallablePart)) continue; // verified loose above
                Add(key, type.FullName);''')
t=t.replace('                    if (field.Name == "ParentEntity"', '''                    if (panel && type == typeof(PackableFixturePart) && field.Name == nameof(PackableFixturePart.PlacementSerial)) continue;
                    if (field.Name == "ParentEntity"''')
assert 'PackedPanelKey' in t
p.write_text(t)
p=Path(sys.argv[2])
t=p.read_text().replace('            Assert.False(World(selected).Any(a => a.Name == "BuildPanels"));','''            var east = new List<InventoryAction>();
            WorldInteractionSystem.AppendToolActions(east, Zone.GetCell(AX + 1, AY), Actor);
            Assert.False(east.Any(a => a.Name == "BuildPanels"));''',1)
p.write_text(t)
