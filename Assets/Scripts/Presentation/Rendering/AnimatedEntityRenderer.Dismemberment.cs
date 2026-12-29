using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        // A hit may detach several independent parts. A detached part keeps
        // falling after the swing finishes, even after a lethal tile disappears.
        private sealed class LimbFlight
        {
            public Cell Cell, Landing;
            public Entity Drop;
            public bool Spilled, Pooled;
            public bool Pending;
            public float Age, Contact;
            public SpriteRenderer Plane;
            public ToolFieldGuide.SeveredPartArt Art;
        }

        private readonly List<LimbFlight> _limbFlights = new();
        private readonly Dictionary<string, int> _nextLoss = new();
        private LimbSilhouette _injuredActors;
        private MeleeTargetBody _limbSource;

        private Sprite InjuredFrame(Sprite original, LimbRegion loss)
        {
            if (loss == 0 || !original) return original;
            var cut = (_injuredActors ??= new LimbSilhouette()).Cut(original, loss);
            return cut ? cut.sprite : original;
        }

        private void OnDismember(Entity target, Entity source, Zone zone, BodyPart part, Entity drop)
        {
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled || zone == null ||
                zone != _zone || target == null || part == null || !part.IsSeverable() ||
                !FlatPixelFallbackCatalog.IsCurrentGraph(zone)) return;
            var cell = zone.GetEntityCell(target);
            if (cell == null || !cell.IsVisible || !cell.Explored || cell.GetTopVisibleObject() != target) return;
            var region = LimbSilhouette.Region(part);
            if (region == 0) return;
            bool matched = _meleeHit && _meleeActor?.Entity == source && _meleeTarget == target && _meleeTargetCell == cell;
            if (matched)
            {
                _meleeLoss |= region;
                // Damage itself may have been survivable. The lost head
                // changes the outcome before the renderer reaches contact.
                if (part.Mortal && WorkTerrain) WorkTerrain.HoldMeleeHit(target, cell, true);
            }

            LimbFlight flight = null;
            foreach (var f in _limbFlights)
                if (f.Cell == null) { flight = f; break; }
            if (flight == null)
            {
                var plane = new GameObject("Severed part", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                plane.transform.SetParent(transform, false);
                plane.gameObject.layer = gameObject.layer;
                plane.sharedMaterial = _flatMaterial;
                plane.sortingOrder = BodySortingOrder + 1;
                flight = new LimbFlight { Plane = plane, Art = new ToolFieldGuide.SeveredPartArt(plane) };
                _limbFlights.Add(flight);
            }
            flight.Cell = cell;
            flight.Drop = drop;
            flight.Landing = drop != null ? zone.GetEntityCell(drop) : null;
            flight.Spilled = flight.Pooled = false;
            flight.Contact = _meleeVisual.Contact * _meleeVisual.Duration;
            if (matched && _meleeSequence != null && _meleeSequence.Count < _skillEvents.Length)
            {
                // The skill records the roll only after all of its effects have fired.
                int index = _meleeSequence.Count;
                _skillEvents[index].Loss |= region;
                flight.Contact = MeleeBeat.ImpactTime(_meleeSequence.Ability, index);
            }
            if (_meleeSequence?.Actor == source && SweepFor(target) is { } cut && cut.Cell == cell)
            {
                matched = true;
                flight.Contact = MeleeBeat.SweepTime(_meleeTargetCell, cell);
            }
            flight.Pending = matched && _meleeTime < flight.Contact;
            flight.Age = 0;
            flight.Plane.enabled = false;
            flight.Plane.transform.position = CellAnchor(cell.X, cell.Y, target)
                - (Vector3)ToolFieldGuide.SeveredPartArt.Origin / PixelsPerWorldUnit;
            var from = source != null ? zone.GetEntityCell(source) : null;
            int side = from != null && from.X > cell.X ? -1 : 1;
            bool actor = _views.TryGetValue(target, out var view) && view.Body && view.Body.enabled;
            var sprite = actor ? view.Body.sprite : WorkTerrain ? WorkTerrain.DisclosedBody(target, cell) : null;
            _limbSource ??= new MeleeTargetBody(tile: false);
            var sample = _limbSource.ReadSilhouette(sprite) ? _limbSource : null;
            _nextLoss.TryGetValue(part.Type, out int variant);
            _nextLoss[part.Type] = (variant + 1) % 3;
            int cells = flight.Landing != null ? Mathf.Abs(flight.Landing.X - cell.X) : 0;
            flight.Art.Start(part, target, sample, actor && view.Body.flipX, side, variant, cells);
            if (flight.Landing != null)
            {
                drop.Properties[ToolFieldGuide.SeveredPartArt.PoseKey] = flight.Art.RestPose();
                ZoneRenderHooks.MarkCellDirty(flight.Landing, "Severed part");
            }
            if (flight.Pending && _meleeVisual.IsSword && Mathf.Abs(_impactDirection.y) < .3f)
                _meleeY = _impactBase.y + Mathf.Clamp(flight.Art.CutHeight, 5, 16);
        }

        private void AdvanceLosses(float seconds)
        {
            foreach (var f in _limbFlights)
            {
                if (f.Cell == null) continue;
                if (!f.Cell.IsVisible || !f.Cell.Explored || f.Cell.ParentZone != _zone ||
                    f.Landing != null && (!f.Landing.IsVisible || !f.Landing.Explored || _zone.GetEntityCell(f.Drop) != f.Landing) ||
                    !FlatPixelFallbackCatalog.IsCurrentGraph(_zone))
                {
                    ReleaseLoss(f);
                    continue;
                }
                if (f.Pending)
                {
                    if (_meleeTime < f.Contact) continue;
                    f.Pending = false;
                    f.Age = _meleeTime - f.Contact;
                }
                else f.Age += seconds;
                if (f.Age >= .14f && !f.Spilled)
                {
                    Bloodstain.Add(f.Cell, f.Art.Blood, 3, 0);
                    f.Spilled = true;
                }
                if (f.Age >= f.Art.Landing && !f.Pooled)
                {
                    Bloodstain.Add(f.Landing, f.Art.Blood, 1, f.Art.Offset);
                    f.Pooled = true;
                }
                if (!f.Art.Draw(f.Age)) ReleaseLoss(f);
                else f.Plane.enabled = true;
            }
        }

        private void CancelPendingLosses()
        {
            foreach (var f in _limbFlights)
                if (f.Pending) ReleaseLoss(f);
        }

        private static void ReleaseLoss(LimbFlight f)
        {
            if (f.Cell == null) return;
            if (!f.Spilled) Bloodstain.Add(f.Cell, f.Art.Blood, 3, 0);
            if (f.Landing != null && f.Cell.ParentZone.GetEntityCell(f.Drop) == f.Landing)
                Bloodstain.Add(f.Landing, f.Art.Blood, f.Pooled ? 3 : 4, f.Art.Offset);
            f.Cell = null;
            f.Drop = null;
            f.Landing = null;
            f.Pending = false;
            f.Plane.enabled = false;
        }

        private void DisposeLosses()
        {
            ClearRemains();
            foreach (var f in _limbFlights)
            {
                f.Art.Dispose();
                if (f.Plane) DestroyOwned(f.Plane.gameObject);
            }
            _limbFlights.Clear();
            _limbSource?.Dispose();
            _injuredActors?.Dispose();
        }
    }
}
