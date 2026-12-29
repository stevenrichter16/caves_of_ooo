from pathlib import Path
m=Path(__file__).parent
test,fx,grp,pick,inp,ctrl,iu,fld=map(Path,(m/'owned').read_text().splitlines())
def apply(p, pairs):
 s=p.read_text()
 for prev,nex in pairs:
  assert s.count(prev)==1,(p,prev)
  s=s.replace(prev,nex)
 p.write_text(s)
apply(fld,[('            Assert.AreEqual(12, kits.Length);','''            var names = kits.Select(bp => bp.Name).ToArray();
            CollectionAssert.AreEquivalent(PackableFixtureRegistry.All.Select(k => k.Blueprint), names);
            CollectionAssert.IsSubsetOf(new[] { "TimberWallPanel", "HingedTimberDoor" }, names);''')])
apply(fx,[('            readonly int hp;', '            int hp;'),
('''                var (piece, id, serial) = pieces[next];
                return piece.ID == id && piece.GetPart<PackableFixturePart>()?.PlacementSerial == serial
                    && InventoryItemGroups.PackedPanelKey(actor, piece) == key;''','''                for (int i = next; i < pieces.Count; ++i)
                {
                    var (piece, id, serial) = pieces[i];
                    if (piece.ID != id || piece.GetPart<PackableFixturePart>()?.PlacementSerial != serial
                        || InventoryItemGroups.PackedPanelKey(actor, piece) != key) return false;
                }
                return true;'''),
('''                next++;
                return Current(actor, zone);''','''                next++;
                if (!Current(actor, zone)) return false;
                hp = actor.GetStatValue("Hitpoints", 0);
                // A warning should never disclose a creature behind the wall.
                foreach (var d in Directions)
                {
                    var cell = zone.GetCell(origin.X + d.x, origin.Y + d.y);
                    if (!RouteWorkMenu.Visible(cell)) continue;
                    foreach (var e in cell.Occupants)
                        if (e != actor && e.HasTag("Creature") && e.GetStatValue("Hitpoints", 0) > 0
                            && WorldResourceActions.DisclosedGroundOccupant(e, zone, cell)
                            && FactionManager.IsHostile(e, actor)) return false;
                }
                return true;''')])
apply(grp,[('|| !LooseStock.IsFree(item) || !StorageLabels.CanEdit(actor, item)','|| !LooseStock.IsFree(item) || !WorldResourceActions.Carried(actor, item) || !StorageLabels.CanEdit(actor, item)'),
('''                    && (packedTray || panel && (type == typeof(PackableFixturePart) || type == typeof(InstallablePart)) || (type != typeof(PackableFixturePart) && type != typeof(InstallablePart) && type != typeof(SettlingTrayPart)));''','''                    && (packedTray || (type == typeof(PackableFixturePart) || type == typeof(InstallablePart)
                            ? panel : type != typeof(SettlingTrayPart)));''')])
apply(pick,[('_panels.Left + " in pack · 1 turn per panel"', '_panels.Left + " in pack | 1 turn each"'),
('A to place · B to finish','A to place | B to finish'),('Enter to place · Esc to finish','Enter to place | Esc to finish'),
('cursor.Y, "Build wall", _panels.Name, lines','cursor.Y, _panels.Name, "Build wall", lines'),
('''                && panels.Advance(target) && panels.Current(PlayerEntity, CurrentZone)
                && !StairTravel.ShouldInterrupt(CurrentZone, PlayerEntity))''','''                && _panels == panels && panels.AtOrigin(PlayerEntity, CurrentZone) && panels.Advance(target))''')])
