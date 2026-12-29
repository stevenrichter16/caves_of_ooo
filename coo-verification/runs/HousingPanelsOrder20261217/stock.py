from pathlib import Path
import sys
stock,g,obj,save,plan=map(Path,sys.argv[1:])
s=plan.read_text().replace('        static readonly (char mark,','        internal static int WallCount => Hut.Sum(row => row.Count(c => c == '+"'#'"+'));\n        static readonly (char mark,')
plan.write_text(s)
s=obj.read_text()
i=s.index('        { "Name": "Examinable"',s.index('"Name": "TimberWallPanel"'))
obj.write_text(s[:i]+'''        { "Name": "Commerce", "Params": [
          { "Key": "Value", "Value": "3" }
        ] },
'''+s[i:])
s=save.read_text().replace('RestoreDoorPrice','RestoreStructurePrice').replace('Keep the door and its actual','Keep each piece and its actual').replace('absent from early doors.','absent from early walls and doors.')
s=s.replace('''            if (entity.BlueprintName != "HingedTimberDoor" || entity.HasPart<CommercePart>()
                || entity.GetPart<PackableFixturePart>()?.Kind != CampKinds.Door''','''            string kind = entity.BlueprintName switch
            {
                "HingedTimberDoor" => CampKinds.Door,
                "TimberWallPanel" => CampKinds.Wall,
                _ => null
            };
            if (kind == null || entity.HasPart<CommercePart>()
                || entity.GetPart<PackableFixturePart>()?.Kind != kind''')
save.write_text(s)
g.write_text(g.read_text().replace('merchantExtras && item.BlueprintName is "HingedTimberDoor" or "CampBox"', 'merchantExtras && item.BlueprintName is "HingedTimberDoor" or "CampBox" or "TimberWallPanel"'))
s=stock.read_text();i=s.index('        // Fresh supply must')
s=s[:i]+'''        // Only standardized new pieces can share a counter row. A used wall
        // has a history even when it would work just as well for building.
        internal static string PanelKey(Entity owner, Entity item)
            => item?.BlueprintName == "TimberWallPanel" && !string.IsNullOrEmpty(item.ID)
                && ValidFreshPayload(item) && LooseStock.IsFree(item) && !IsSpecial(owner, item)
                ? Key(owner, item) : null;

'''+s[i:]
s=s.replace('''            if (item.BlueprintName == "HingedTimberDoor")''','''            if (item.BlueprintName == "TimberWallPanel")
                return FreshFixture(item, CampKinds.Wall, 1, 3) && SoundWood(item, 12, 0);
            if (item.BlueprintName == "HingedTimberDoor")''')
i=s.index('                // Factory callbacks may have changed')
s=s[:i]+'''                // A wall is never a stack. Fill spare space after ordinary goods,
                // with at most one hut's worth of distinct new pieces on hand.
                var panels = new List<Entity>();
                string panelKey = null;
                int heldPanels = 0;
                int CountPanels() => pack.Objects.Count(i => PanelKey(merchant, i) == panelKey);
                if (staplesDue && profile == Provisioner)
                {
                    int target = ShelterPlanPart.WallCount;
                    long room = pack.MaxWeight < 0 ? target : (long)pack.MaxWeight - pack.GetCarriedWeight()
                        - products.Sum(i => (long)InventoryPart.GetItemWeight(i));
                    if (room > 0)
                    {
                        var example = create("TimberWallPanel");
                        panelKey = PanelKey(staging, example);
                        if (panelKey == null) return false;
                        heldPanels = CountPanels();
                        int requested = (int)Math.Min(target - heldPanels, room);
                        for (int n = 0; n < requested; n++)
                        {
                            var piece = n == 0 ? example : create(example.BlueprintName);
                            if (PanelKey(staging, piece) != panelKey) return false;
                            panels.Add(piece); products.Add(piece);
                            productKeys.Add(piece, panelKey); productCounts.Add(piece, 1); productIds.Add(piece, piece.ID);
                        }
                    }
                }
'''+s[i:]
s=s.replace('                    || products.Any(i => i.ID != productIds[i]', '''                    || panelKey != null && CountPanels() != heldPanels
                    || products.Any(i => i.ID != productIds[i]''')
s=s.replace('                    && newSpecials.All(i => pack.Objects.Contains(i)', '''                    && (panelKey == null || CountPanels() == heldPanels + panels.Count
                        && panels.All(i => i.ID == productIds[i] && PanelKey(merchant, i) == panelKey))
                    && newSpecials.All(i => pack.Objects.Contains(i)''')
stock.write_text(s)
