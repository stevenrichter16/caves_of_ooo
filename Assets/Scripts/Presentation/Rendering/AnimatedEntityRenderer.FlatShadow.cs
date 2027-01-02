using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        [SerializeField] private bool _flatContactShadowEnabled = true;
        private const float ContactShadowOpacity = .18f;
        private static readonly Vector3 ContactShadowOffset = new Vector3(1f / 16f, 2f / 16f, 0f);

        /// <summary>Contact on disclosed raised terrain, steps, the Sill forest villages, and the named Beating settlements.</summary>
        public bool FlatContactShadowEnabled
        {
            get => _flatContactShadowEnabled;
            set
            {
                _flatContactShadowEnabled = value;
                foreach (var view in _views.Values)
                    if (view.Flat) UpdateFlatContactShadow(view);
            }
        }

        private void ConfigureShadow(EntityView view)
        {
            // The pooled renderer also serves the legacy presentation. Restore
            // every setting when acquired, including after native -> legacy reuse.
            view.Shadow.sprite = _shadowSprite;
            view.Shadow.transform.localPosition = view.Flat ? ContactShadowOffset : new Vector3(0f, .10f, 0f);
            view.Shadow.transform.localScale = Vector3.one;
            view.ShadowStretched = false;
            view.Shadow.color = view.Flat ? new Color(0f, 0f, 0f, ContactShadowOpacity)
                : new Color(.10f, .13f, .11f, .55f);
            view.Shadow.sharedMaterial = view.Flat ? _flatMaterial : _sharedMaterial;
            view.Shadow.sortingOrder = ShadowSortingOrder;
        }

        private void UpdateFlatContactShadow(EntityView view, Cell validatedCell = null)
        {
            bool show = ShouldShowFlatShadow(view, validatedCell);
            if (view.Shadow.enabled != show) view.Shadow.enabled = show;
        }

        internal static bool OnStillcordFloor(Zone zone, int x, int y, Entity actor)
        {
            if (zone?.ZoneID!=MorrowfastSceneRuntime.ZoneID ||
                zone.GetCell(x,y) is not { IsVisible:true, Explored:true, Level:WalkLevel.Ground } c ||
                zone.TileState.Get(x,y) is { IsEmpty:false }) return false;
            bool dry = false;
            foreach(var o in c.Occupants)
            {
                if(o==actor || o.GetPart<RenderPart>() is not { Visible:true }) continue;
                if(dry || FlatPixelSettlementGroundCatalog.MorrowfastRole(o) is not
                    (MorrowfastSceneRuntime.GroundName or MorrowfastSceneRuntime.FloorName)) return false;
                dry=true;
            }
            return dry;
        }

        // These sites have a ground contact sprite under each moving body.
        // Check the cells under the displayed boots, including the first
        // frame of a step. An unseen floor never receives the shadow.
        static bool DesertFooting(Zone zone,int x,int y)
        {
            if(zone.GetCell(x,y) is not { IsVisible:true,Explored:true } c)return false;
            var state=zone.TileState.Get(x,y);
            if(state is {IsEmpty:false} && !FlatPixelSillRiverCatalog.PermanentWater(state))return false;
            foreach(var soil in c.Occupants)
                if(soil.BlueprintName is "Sand" or "Floor" or "StoneFloor" or "RoadStone" &&
                    FlatPixelSettlementGroundCatalog.OrdinaryGround(soil))return true;
            return false;
        }

        private bool ShouldShowFlatShadow(EntityView view, Cell validatedCell)
        {
            // Ordinary grounded creatures have no shadow pass. A bounding
            // creature still needs one final scale reset when it lands.
            bool bounding = view.IsMoving && view.Stride.Bounds;
            bool player = view.Entity?.BlueprintName == "Player" && view.Entity.HasTag("Player");
            bool fold = GroveVillage.Current(_zone) is { } village && (player || GroveVillage.Home(view.Entity) == village);
            bool court = _zone?.ZoneID==MorrowfastSceneRuntime.ZoneID &&
                (player || view.Entity?.HasPart<MorrowfastResidentPart>()==true) &&
                PeatWorksRelief.IsStillcord(_zone);
            bool guest = _zone?.ZoneID is FirstTentCompositionPlan.ZoneID or WellmeetCompositionPlan.ZoneID or
                StillleafSaltVault.ZoneId or LastCounterCompositionPlan.ZoneID && view.Entity!=null && view.Entity.BlueprintName!="MimicChest" && !view.Entity.HasTag("Flying") &&
                BeatingRelief.HasShelters(_zone);
            if (!bounding && !player && !fold && !court && !guest && _zone?.UpperLayout == null && !view.ShadowStretched) return false;
            if (!_flatContactShadowEnabled || !view.Flat || view.Dying || !_flatPixelMode
                || !_presentationVisible || !enabled || _worldTilemap == null || _flatMaterial == null
                || !view.Root.activeInHierarchy || !view.Body.enabled || !(view.Body.color.a > 0f)) return false;
            var cell = _zone?.UpperLayout != null ? validatedCell ?? _zone.GetEntityCell(view.Entity) : null;
            if(ArchwayArt.FootHeight(cell)>0)
            {
                // Both the physical support and the occupied level must be
                // disclosed. The shadow follows the feet even between steps.
                if(_shadowSprite && view.Shadow.sprite==_shadowSprite &&
                    _zone.GetCell(cell.X,cell.Y) is { IsVisible:true,Explored:true } &&
                    (validatedCell != null || TryFlatOwnerAt(view.Entity, cell.X, cell.Y, false, out _)))
                {
                    if(view.Shadow.color.a!=.41f) view.Shadow.color=new Color(.16f,.07f,.04f,.41f);
                    return true;
                }
                return false;
            }
            float opacity=guest?.34f:ContactShadowOpacity;
            if(view.Shadow.color.a!=opacity)
                view.Shadow.color=new Color(0f,0f,0f,opacity);
            if (bounding || view.ShadowStretched)
            {
                var scale = bounding ? new Vector3(1.15f - .07f * view.Stride.Lift, 1, 1) : Vector3.one;
                var shadow = view.Shadow.transform;
                if (!shadow.localScale.Equals(scale)) shadow.localScale = scale;
                view.ShadowStretched = bounding;
            }
            if (!fold && !court && !guest && ((!bounding && !player) || !FlatPixelSillEnvelopeCatalog.IsSupportedZone(_zone))) return false;
            if (validatedCell != null
                ? validatedCell.X != view.CellX || validatedCell.Y != view.CellY
                : !TryFlatOwnerAt(view.Entity, view.CellX, view.CellY, false, out _)) return false;

            var sprite = view.Shadow.sprite;
            if (_shadowSprite == null || sprite != _shadowSprite || sprite.texture == null
                || sprite.rect.size != new Vector2(10, 4) || sprite.pivot != new Vector2(5, 2)
                || sprite.pixelsPerUnit != 16f || sprite.texture.filterMode != FilterMode.Point) return false;

            // Check the actual displayed footprint, not just the logical destination.
            // This prevents a moving shadow remaining over a departed fog/water cell.
            Bounds bounds = view.Shadow.bounds;
            var min = _worldTilemap.WorldToCell(bounds.min + new Vector3(ReadoutBoundsEpsilon, ReadoutBoundsEpsilon, 0));
            var max = _worldTilemap.WorldToCell(bounds.max - new Vector3(ReadoutBoundsEpsilon, ReadoutBoundsEpsilon, 0));
            if (min.x > max.x || min.y > max.y || max.x - min.x > 1 || max.y - min.y > 1) return false;
            for (int y = min.y; y <= max.y; y++)
                for (int x = min.x; x <= max.x; x++)
                    if (!(guest ? DesertFooting(_zone,x,Zone.Height-1-y) : court
                        ? OnStillcordFloor(_zone,x,Zone.Height-1-y,view.Entity)
                        : fold ? FlatPixelGroveVillageCatalog.ReceivesContact(_zone, x, Zone.Height - 1 - y, view.Entity)
                        : FlatPixelSillEnvelopeCatalog.CanReceiveContactShadow(_zone, x, Zone.Height - 1 - y, view.Entity))) return false;
            return true;
        }
    }
}
