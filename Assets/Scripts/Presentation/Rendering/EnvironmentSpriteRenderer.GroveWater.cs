using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        // Read the already displayed root, without sampling the stride again
        // or folding the body's lift into the reflection.
        internal void CastOnGroveWater(Zone zone, EnvironmentSpriteRenderer terrain, Transform map)
        {
            if (_zone != zone || !FlatViewsCurrent) return;
            foreach (var view in _views.Values)
            {
                if (!view.Flat || view.Dying || !view.Body || !view.Body.enabled || !view.Body.sprite
                    || !view.Body.gameObject.activeInHierarchy || view.Body.color.a <= 0) continue;
                Vector2 foot = map.InverseTransformPoint(view.RootTransform.position);
                terrain.CollectWader(view.Entity, zone.GetEntityCell(view.Entity), foot * 16);
            }
        }
    }

    public partial class EnvironmentSpriteRenderer
    {
        // The native pool shader receives soles, width and build. A typical
        // view has one or two contacts. Keep a fixed buffer for a crowded pool.
        readonly Vector4[] waders = new Vector4[32];
        static readonly int Waders = Shader.PropertyToID("_Waders");
        static readonly int WaderCount = Shader.PropertyToID("_WaderCount");
        int waderCount, drawnWaders;
        bool wadersChanged;
        Vector2? lowWaterFoot;

        internal void GroveWaterShadows(Zone zone, AnimatedEntityRenderer actors, float time, bool windDue)
        {
            lowWaterFoot = null;
            if (zone != foliageZone || GroveFloor?.Clearing.z != 2)
            {
                if (drawnWaders != 0) ClearWaders();
                return;
            }
            if (!windDue)
            {
                // Complete a pending landing once. The rings themselves keep
                // the regular surface cadence in WindFrame.
                for (int i = 0; i < stepCount; i++)
                {
                    ref var step = ref steps[i];
                    if (step.Start >= 0 || BeforePlant(step.Walker, step.Actors, step.Slot)) continue;
                    AdvanceWaterSteps(time);
                    break;
                }
            }
            var pool = turfWind.Receiver;
            if (!pool) return;
            waderCount = 0;
            wadersChanged = false;
            if (RenderingEnabled && FlatPixelGreyboxEnabled && FlatPixelFallbackCatalog.IsCurrentGraph(zone))
            {
                if (actors) actors.CastOnGroveWater(zone, this, _bgTilemap.transform);
                foreach (var pair in _staticAfflictionBodies)
                {
                    var body = pair.Value;
                    var pos = pair.Key;
                    var foot = new Vector2(pos.x * 16 + 8, pos.y * 24);
                    // The tile and the camera have independent LateUpdates.
                    // Read a copy at the shared clock, never last frame's trace.
                    foot += (Vector2)AlertStride(body.Owner,body.Cell) * 16;
                    CollectWader(body.Owner, body.Cell, foot);
                }
            }
            if (waderCount > 0 && (wadersChanged || drawnWaders == 0))
                pool.SetVectorArray(Waders, waders);
            if (drawnWaders != waderCount)
            {
                pool.SetFloat(WaderCount, waderCount);
                drawnWaders = waderCount;
            }
        }

        internal void CollectWader(Entity owner, Cell cell, Vector2 foot)
        {
            if (cell is not { Level: WalkLevel.Ground, IsVisible: true, Explored: true, IsInterior: false }
                || cell.ParentZone != foliageZone || ArchwayArt.FootHeight(cell) != 0) return;
            if (_knockbacks.TryGetValue(owner, out var push) && push.Cell == cell)
                foot = new Vector2(cell.X * 16 + 8, (Zone.Height - 1 - cell.Y) * 24) + (Vector2)push.Shadow * 16;
            // Test the drawn soles as well as the simulation owner. This
            // catches both directions of a crossing and never uses fog memory.
            int x = Mathf.FloorToInt(foot.x / 16);
            int y = Mathf.FloorToInt((foot.y + 2) / 24);
            if ((uint)x >= Zone.Width || (uint)y >= Zone.Height || windArt[y * Zone.Width + x].r != WaterSurface
                || foliageZone.GetCell(x, Zone.Height - 1 - y) is not { IsVisible: true, Explored: true }
                || !Walker(owner) || owner.HasTag("Flying") || CombatSystem.IsDeathHandled(owner)
                || owner.GetStat("Hitpoints")?.Value <= 0 || cell.GetTopVisibleObject() != owner
                || !WorldResourceActions.DisclosedGroundOccupant(owner, foliageZone, cell)) return;
            bool player = owner.HasTag("Player");
            // At the far edge of a raised span the boards project almost
            // a cell north. Open the local waterline only for a real wet
            // foot, never for someone standing on the boards themselves.
            if (player && upperZone == foliageZone && groveBank)
            {
                int south = Zone.Height - y;
                if (upperZone.UpperLayout?.TrySupport(x, south, out _) == true
                    && upperZone.GetCell(x, south) is { IsVisible:true, Explored:true }
                    && upperZone.GetCell(x, south, WalkLevel.Upper) is { IsVisible:true, Explored:true })
                    lowWaterFoot = foot;
            }
            if (waderCount == waders.Length && !player) return;
            int index = waderCount == waders.Length ? waderCount - 1 : waderCount++;
            int shape = owner.BlueprintName switch
            {
                "Shambler" => 2, "ChoirTendril" => 3, "Mosshulk" => 4,
                _ => CellStride.IsSmall(owner) ? 1 : 0
            };
            float radius = shape switch { 1 => 4.5f, 2 => 5.5f, 3 => 8.5f, 4 => 7.5f, _ => 6.5f };
            var stamp = new Vector4(Mathf.Round(foot.x), Mathf.Round(foot.y) + (shape == 3 ? 4 : 1), radius, shape);
            if (stamp == waders[index]) return;
            waders[index] = stamp;
            wadersChanged = true;
        }

        void ClearWaders()
        {
            lowWaterFoot = null;
            if (drawnWaders != 0) turfWind.ClearReflections();
            drawnWaders = 0;
        }
    }
}
