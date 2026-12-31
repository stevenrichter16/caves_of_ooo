using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // Inventory commits before the next paint. Retain the exact submitted
        // tiles until contact, without retaining the consumed simulation object
        // as an occupant or guessing its shape from the blueprint.
        private struct WorkContact
        {
            public Cell Cell;
            public Entity Brine, Visitor;
            public int Remaining;
            public Tile Ground, Object, Detail;
            public Color GroundTint, ObjectTint, DetailTint;
            public Vector3Int Position;
            public ToolGesture Gesture;
            public string Blueprint;
            public Vector2 Offset;
            public bool FillingGround => Gesture is ToolGesture.PourCup or ToolGesture.HandPump or ToolGesture.PumpMire;
            public bool Placing => Gesture.IsPlacement() || Gesture == ToolGesture.PushCloud;
        }
        private WorkContact _contact;

        internal Vector2 ContactPoint(Cell cell, ToolGesture gesture, string material = null)
        {
            var aim = new Vector2(0, gesture switch
            {
                // Cinderhold's painter measures down from the top of a 24-pixel cell.
                // The anvil face is row 10 and the lip of the firebox is row 18.
                ToolGesture.DressWithHammer or ToolGesture.DressWithMallet => 14,
                ToolGesture.ShapeNozzle => 6,
                ToolGesture.SetBench or ToolGesture.WindRod => FlatPixelFallbackCatalog.BenchTop,
                ToolGesture.SetStill or ToolGesture.SettleMire or ToolGesture.BrewWardOil => FlatPixelFallbackCatalog.StillMouth,
                ToolGesture.SetTrough or ToolGesture.ProofGarment => FlatPixelFallbackCatalog.TroughRim,
                ToolGesture.PatchRig => 9, // PeatWorksPalette.Workshop, split at rows 13 to 16.
                ToolGesture.StrikeFlint => 5, // The dense centre of ZoneRenderer.SpillTile.
                // Anchor to the stable core, below the curling tip. The low
                // coals glow at row 15 and the camp hearth at row 12.
                ToolGesture.LightTorch or ToolGesture.LightCandle => material switch
                {
                    "SpreadCookingCoals" => 8,
                    "FieldCampfire" or "CampHearth" => 11,
                    "Torch" or "WickrushCandle" => 15,
                    _ => 10
                },
                ToolGesture.SetCampFixture => material switch
                {
                    "CampBedroll" => 4, "CampAwning" or "CampGuard" => 14,
                    "HingedTimberDoor" or "TimberWallPanel" => 12, _ => 9
                },
                ToolGesture.SwingDoor or ToolGesture.SpikeDoor or ToolGesture.WedgeDoor => 11,
                ToolGesture.StoreInBox or ToolGesture.StoreInChest or ToolGesture.AssignGuard => 10,
                ToolGesture.Discharge or ToolGesture.DirectHeat => 11,
                ToolGesture.BraceWall => 12,
                ToolGesture.CookMeal => 11,
                ToolGesture.PushCloud or ToolGesture.FanCloud => 10,
                ToolGesture.CrackQuartz or ToolGesture.LayHush or ToolGesture.LayTrap or ToolGesture.MarkTrail
                    or ToolGesture.FitSled or ToolGesture.PlaceLantern or ToolGesture.SoundFloor => 3,
                ToolGesture.SetIntake => FlatPixelFallbackCatalog.IntakeHeight,
                ToolGesture.CondenseSteam => 9,
                ToolGesture.Till => 9,
                ToolGesture.FillSkin or ToolGesture.FillGourd or ToolGesture.FillFlask
                    or ToolGesture.FillClayFlask or ToolGesture.FillTonicFlask => 8,
                ToolGesture.SetFishTrap or ToolGesture.TakeTrapFish => FlatPixelFallbackCatalog.CreelRim,
                ToolGesture.Scrape => 12,
                ToolGesture.Winnow => FlatPixelFallbackCatalog.ClothHeight,
                ToolGesture.SetTray or ToolGesture.GatherTray => FlatPixelFallbackCatalog.PanHeight,
                _ => 6
            });
            if (!RenderingEnabled || !FlatPixelGreyboxEnabled || cell.Level == WalkLevel.Upper
                || !_overlayTilemap || !_bgTilemap) return aim;

            if (gesture is ToolGesture.PourCup or ToolGesture.HandPump or ToolGesture.PumpMire)
            {
                var tilePos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
                _contact = new WorkContact
                {
                    Cell = cell, Gesture = gesture, Position = tilePos,
                    Detail = _flatGroundDecorationTilemap ? _flatGroundDecorationTilemap.GetTile<Tile>(tilePos) : null,
                    DetailTint = _flatGroundDecorationTilemap ? _flatGroundDecorationTilemap.GetColor(tilePos) : Color.white
                };
                return aim;
            }
            if (gesture.IsPlacement() || gesture == ToolGesture.PushCloud)
            {
                _contact = new WorkContact
                {
                    Cell = cell, Gesture = gesture, Blueprint = material,
                    Position = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0)
                };
                return aim;
            }
            var receipt = _flatPaintReceipts[cell.Y * Zone.Width + cell.X];
            if (receipt.Cell != cell || receipt.Zone != cell.ParentZone || receipt.Owner == null) return aim;
            var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
            var front = _overlayTilemap.GetTile<Tile>(pos);
            // Inventory has already changed. Keep only the last visible
            // water level until the lip dips, even at the drinker's feet.
            if (material=="brine" && gesture is (ToolGesture.FillFlask or ToolGesture.FillClayFlask or ToolGesture.FillTonicFlask)
                && PaintingFen && receipt.ClearPoolVolume is int before && before>0)
            {
                var pool=receipt.CoveredBrine ?? receipt.Owner;
                var visitor=receipt.CoveredBrine==null ? null : receipt.Owner;
                if (pool.BlueprintName=="BrinePool" && (visitor!=null || front) &&
                    ClearPool(receipt.Zone,cell.X,cell.Y,pool) is int remaining &&
                    ((before>12 && remaining is >0 and <=12) || (before<=12 && remaining==0)) &&
                    PlainSaltWater(receipt.Zone,cell,pool,visitor))
                    _contact=new WorkContact { Cell=cell, Gesture=gesture, Brine=pool, Visitor=visitor, Remaining=remaining };
                return aim;
            }
            if (gesture is ToolGesture.Chop or ToolGesture.Scrape or ToolGesture.CondenseSteam)
            {
                if (front && front.sprite) aim = ObjectContact(front.sprite, aim);
                // Strike the trunk, never the canopy.
                if (receipt.Owner.BlueprintName is "Tree" or "DeadTree") aim = new Vector2(0,5);
            }
            if (gesture is ToolGesture.StoreInBox or ToolGesture.StoreInChest or ToolGesture.BraceWall
                or ToolGesture.SwingDoor or ToolGesture.SpikeDoor or ToolGesture.WedgeDoor)
                if (front && front.sprite) aim = ObjectContact(front.sprite, aim);
            if (gesture == ToolGesture.FanCloud && front && receipt.Owner.HasPart<GasPoolPart>()
                || gesture == ToolGesture.SwingDoor && front && receipt.Owner.HasPart<DoorPart>()
                || gesture == ToolGesture.PatchRig && front && receipt.Owner.BlueprintName == "AbandonedFieldWorkRig"
                || gesture == ToolGesture.Chop && front && receipt.Owner.HasPart<HarvestablePart>()
                || gesture == ToolGesture.Till && receipt.Owner.HasTag("Plantable")
                || gesture == ToolGesture.GatherTray && front && receipt.Owner.HasPart<SettlingTrayPart>()
                || gesture == ToolGesture.TakeTrapFish && front && receipt.Owner.HasPart<FishTrapPart>())
            {
                _contact = new WorkContact
                {
                    Cell = cell, Gesture = gesture, Position = pos,
                    Ground = _bgTilemap.GetTile<Tile>(pos), GroundTint = _bgTilemap.GetColor(pos),
                    Object = front, ObjectTint = _overlayTilemap.GetColor(pos),
                    Detail = _flatGroundDecorationTilemap.GetTile<Tile>(pos),
                    DetailTint = _flatGroundDecorationTilemap.GetColor(pos)
                };
            }
            return aim;
        }

        // Find the occupied pixel nearest the centre of the object's ink.
        // Off-centre beams and small vent mouths do not fill a 16x24 cell.
        private static Vector2 ObjectContact(Sprite sprite, Vector2 fallback)
        {
            var texture = sprite.texture;
            if (!texture || !texture.isReadable || sprite.rect.width != 16 || sprite.rect.height != 24
                || sprite.packed) return fallback;
            int x0 = (int)sprite.rect.x, y0 = (int)sprite.rect.y;
            int sumX = 0, sumY = 0, count = 0;
            for (int y = 0; y < 24; y++)
            for (int x = 0; x < 16; x++)
                if (texture.GetPixel(x0+x,y0+y).a >= .65f) { sumX += x; sumY += y; count++; }
            if (count == 0) return fallback;
            int best = int.MaxValue;
            Vector2 result = fallback;
            for (int y = 0; y < 24; y++)
            for (int x = 0; x < 16; x++)
            {
                int dx = x - sumX/count, dy = y - sumY/count;
                int distance = dx*dx + dy*dy;
                if (distance >= best || texture.GetPixel(x0+x,y0+y).a < .65f) continue;
                best = distance;
                result = new Vector2(x-8,y);
            }
            return result;
        }

        // The actual cultivated tile is clipped into two swaths on the native
        // ground layer. The old turf remains visible ahead of the blade.
        private Tile _furrow;
        private int _worked, _side;
        private readonly Vector2[] _edges = new Vector2[8];
        private static readonly ushort[] Swaths = {0,1,2,2,3,0,4,5,6,6,7,4};

        internal void TillPass(float time, int side)
        {
            if (_contact.Cell == null || _contact.Gesture != ToolGesture.Till) return;
            int width = Mathf.RoundToInt(16 * Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.06f,2.43f,time)))
                + Mathf.RoundToInt(16 * Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.26f,3.63f,time)));
            if (width == _worked) return;
            if (width == 32) { RevealWorkResult(); return; }
            _worked = width;
            _side = side;
            ZoneRenderHooks.MarkCellDirty(_contact.Cell,"Hoe stroke");
        }

        private void DrawFurrow(Vector3Int pos, Sprite soil, Color tint)
        {
            if (!_furrow)
            {
                _furrow = ScriptableObject.CreateInstance<Tile>();
                _furrow.hideFlags = HideFlags.HideAndDontSave;
                _furrow.colliderType = Tile.ColliderType.None;
                _furrow.sprite = Sprite.Create(soil.texture, soil.rect, new Vector2(.5f,.5f),
                    soil.pixelsPerUnit,0,SpriteMeshType.FullRect);
                _furrow.sprite.hideFlags = HideFlags.HideAndDontSave;
            }
            for (int strip = 0; strip < 2; strip++)
            {
                float width = Mathf.Clamp(_worked - strip*16,0,16);
                float low = _side < 0 ? 0 : 16-width;
                float high = low+width;
                int start = strip*4, bottom = strip*12;
                _edges[start]   = new Vector2(low,bottom);
                _edges[start+1] = new Vector2(low,bottom+12);
                _edges[start+2] = new Vector2(high,bottom+12);
                _edges[start+3] = new Vector2(high,bottom);
            }
            _furrow.sprite.OverrideGeometry(_edges,Swaths);
            PaintSurfaceLayer(_flatGroundDecorationTilemap,pos,_furrow,tint);
            _flatGroundDecorationTilemap.RefreshTile(pos);
        }

        private void ReleaseFurrow()
        {
            _worked = 0;
            if (!_furrow) return;
            if (Application.isPlaying) { Destroy(_furrow.sprite); Destroy(_furrow); }
            else { DestroyImmediate(_furrow.sprite); DestroyImmediate(_furrow); }
            _furrow = null;
        }

        // Keep the changing palette, masks and live joins. Never restore a
        // captured foreground over a body, concealed cell or new hazard.
        Entity DrawingBrine(Zone zone,Cell cell)
        {
            var source=_contact.Cell;
            if (source.ParentZone!=zone || Mathf.Abs(cell.X-source.X)+Mathf.Abs(cell.Y-source.Y)>1) return null;
            var pool=_contact.Brine;
            var visitor=_contact.Visitor;
            if (PeatWorksRelief.VisibleSource(zone,source.X,source.Y)==(visitor ?? pool) &&
                PlainSaltWater(zone,source,pool,visitor) && FlatPixelFallbackCatalog.CurrentOwner(zone,source,pool,out _) &&
                ClearPool(zone,source.X,source.Y,pool)==_contact.Remaining)
                return pool;
            _contact=default;
            return null;
        }

        private bool PaintUntilContact(Cell cell, Vector3Int pos, Entity current, Tile ground, Color tint)
        {
            if (_contact.Cell != cell || _contact.Brine!=null || _contact.Placing || _contact.FillingGround || !cell.IsVisible
                || current?.HasTag("Creature") == true || current?.HasTag("Player") == true) return false;
            if (_contact.Object) ClaimCell(pos,_contact.Object,_contact.ObjectTint);
            else ClaimMainCellWithoutOverlay(pos);
            PaintBackgroundClaim(pos,_contact.Ground,_contact.GroundTint);
            if (_worked > 0 && ground && ground.sprite && ground.sprite.rect.size == new Vector2(16,24))
                DrawFurrow(pos,ground.sprite,tint);
            else if (_contact.Detail) PaintSurfaceLayer(_flatGroundDecorationTilemap,pos,_contact.Detail,_contact.DetailTint);
            else if (_reuseSurfaceLayers) RemoveOldDecoration(pos);
            return true;
        }

        // Move only the newly submitted fixture. The floor and its decorations
        // stay put even on the first frame after placement or a full repaint.
        internal void LowerFixture(Vector2 offset)
        {
            if (!_contact.Placing || !_overlayTilemap) return;
            _contact.Offset = offset;
            var cell = _contact.Cell;
            var receipt = _flatPaintReceipts[cell.Y * Zone.Width + cell.X];
            if (receipt.Cell != cell || receipt.Owner == null) return;
            bool matches = _contact.Gesture switch
            {
                ToolGesture.PushCloud => receipt.Owner.ID == _contact.Blueprint && receipt.Owner.HasPart<GasPoolPart>(),
                ToolGesture.SetCampFixture => receipt.Owner.BlueprintName == _contact.Blueprint,
                ToolGesture.CrackQuartz => receipt.Owner.BlueprintName == EquipmentUtilityActions.GlowBlueprint,
                ToolGesture.LayHush => receipt.Owner.BlueprintName == "HushStripLaid",
                ToolGesture.LayTrap => receipt.Owner.BlueprintName == "SpringTrapLaid",
                ToolGesture.SetFishTrap => receipt.Owner.HasPart<FishTrapPart>(),
                ToolGesture.SetIntake => receipt.Owner.HasPart<CampPumpIntakePart>(),
                ToolGesture.SetBench => receipt.Owner.BlueprintName == "CampBench",
                ToolGesture.SetStill => receipt.Owner.BlueprintName == "CampStill",
                ToolGesture.SetTrough => receipt.Owner.BlueprintName == "CampTrough",
                _ => receipt.Owner.HasPart<SettlingTrayPart>()
            };
            if (!matches) return;
            var tile = _overlayTilemap.GetTile<Tile>(_contact.Position);
            if (!tile) return;
            _contact.Object = tile;
            _overlayTilemap.SetTransformMatrix(_contact.Position, Matrix4x4.Translate(offset / 16f));
        }

        internal void RecoilAtImpact(float seconds)
        {
            if (_contact.Cell == null || _contact.Gesture != ToolGesture.Chop || !_contact.Object
                || _overlayTilemap.GetTile(_contact.Position) != _contact.Object) return;
            float dip = Mathf.Sin(Mathf.Clamp01(seconds / .10f) * Mathf.PI);
            _overlayTilemap.SetTransformMatrix(_contact.Position,
                Matrix4x4.Translate(Vector3.down * (dip / 16f)));
        }

        internal void RevealWorkResult()
        {
            var contact = _contact;
            _contact = default;
            if (contact.Cell == null) return;
            if (_furrow && _flatGroundDecorationTilemap && _flatGroundDecorationTilemap.GetTile(contact.Position) == _furrow)
                _flatGroundDecorationTilemap.SetTile(contact.Position,null);
            ReleaseFurrow();
            if (_overlayTilemap && contact.Object && _overlayTilemap.GetTile(contact.Position) == contact.Object)
                _overlayTilemap.SetTransformMatrix(contact.Position, Matrix4x4.identity);
            ZoneRenderHooks.MarkCellDirty(contact.Cell,"Tool contact");
        }
    }
}
