using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // Match _StepRings in FoliageWind.shader. Keep the most recent contacts
        // in a crowd, including several strides from the same walker.
        const int MaxWaterSteps = 16;
        struct WaterContact
        {
            internal int Slot;
            internal float Start, Size, Lead;
            internal Vector2 Feet;
            internal Entity Walker;
            internal AnimatedEntityRenderer Actors;
        }
        readonly WaterContact[] steps = new WaterContact[MaxWaterSteps];
        readonly Vector4[] rings = new Vector4[MaxWaterSteps];
        int stepCount, shownSteps;

        // Only the existing foreground strip needs the arrival time. Keep
        // the pending landing out of the expanding rings behind the body.
        readonly Vector4[] landings = new Vector4[MaxWaterSteps];
        int shownLandings;
        void ShowLandings(int count)
        {
            if (count==0 && shownLandings==0) return;
            shownLandings=count;
            groundTips.Ripples(landings,count);
        }

        bool WetSlot(int slot)
        {
            var art = windArt[slot];
            return art.r == WaterSurface || art.r == InletVerge || art.g == WaterSurface;
        }

        // Lighting follows the same submitted water as footsteps, including
        // a visible bed beneath a walker. Never reuse a previous zone's art.
        internal bool ShowsWater(Zone zone, int slot)
            => zone == foliageZone && RenderingEnabled && FlatPixelGreyboxEnabled && WetSlot(slot);

        private bool AtVillageFord => foliageZone?.ZoneID is WorldMap.StartingZoneID or
            TineCompositionPlan.ZoneID or SumpholdCompositionPlan.ZoneID or DrownedLedgerCompositionPlan.ZoneID
            or "Overworld.5.9.0" or SlipEastLighting.ZoneId && HasTown(foliageZone) ||
            foliageZone?.ZoneID==StillleafSaltVault.ZoneId && DrawingFlats && BeatingRelief.HasShelters(foliageZone);

        internal bool WaitingForWaterStep(Entity walker, Cell cell, AnimatedEntityRenderer actors)
        {
            bool ford=AtVillageFord;
            if ((!DrawingOpenFlats && !ford) || walker==null || cell is not { IsVisible:true, Explored:true, Level:WalkLevel.Ground }
                || walker.HasTag("Flying") || cell.ParentZone!=foliageZone || foliageZone.GetEntityCell(walker)!=cell)
                return false;
            int slot=(Zone.Height-1-cell.Y)*Zone.Width+cell.X;
            // FX drain before the destination is repainted. Both the bare wet
            // tile and its occupied version describe the same visible pool.
            return WetSlot(slot) && BeforePlant(walker,actors,slot,ford ? .038f : 0);
        }

        void WaterStep(Entity actor, int source, int destination, int dx, int dy, AnimatedEntityRenderer actors)
        {
            bool leaving = !WetSlot(destination);
            int slot = leaving ? source : destination;
            if (leaving && !WetSlot(source)) return;
            bool small = CellStride.IsSmall(actor);
            var feet = new Vector2(slot % Zone.Width * 16 + 8, slot / Zone.Width * 24 + 3);
            // A planted foot presses just behind the centre. A departing
            // foot pulls a smaller eddy towards the bank as it lifts.
            feet += new Vector2(dx,dy) * (leaving ? 2 : -1);
            // At the low river and lake edges the toes break the water before the
            // heel plants. Leave a single ring where the foot entered.
            bool entry=!leaving && !WetSlot(source) && AtVillageFord;
            if(entry) feet+=new Vector2(-4*dx,dy<0?15:dy>0?-2:0);
            if (stepCount == MaxWaterSteps)
            {
                stepCount--;
                System.Array.Copy(steps, 1, steps, 0, stepCount);
            }
            steps[stepCount++] = new WaterContact
            {
                Slot = slot, Feet = feet, Lead = entry ? .061f : 0, Size = (small ? .72f : 1f) * (leaving ? .68f : 1f),
                Walker = leaving ? null : actor, Actors = actors, Start = -1
            };
        }

        // A stride can slow down on a long frame, or be interrupted by the
        // next step. Only wait while this walker is still approaching this cell.
        internal bool BeforePlant(Entity walker, AnimatedEntityRenderer actors, int slot, float leadSeconds = 0)
        {
            if (walker == null) return false;
            var cell = foliageZone.GetEntityCell(walker);
            if (cell == null || (Zone.Height-1-cell.Y)*Zone.Width + cell.X != slot) return false;
            if (actors && actors.BeforePlant(walker, leadSeconds)) return true;
            return _tileWalks.TryGetValue(walker, out var walk) && walk.Cell == cell
                && walk.Stride.BeforePlant(_walkClock - walk.Started - walk.Lead + leadSeconds);
        }

        void AdvanceWaterSteps(float time)
        {
            if (stepCount == 0) return;
            int kept = 0, visible = 0, arrivals = 0;
            for (int i = 0; i < stepCount; ++i)
            {
                var step = steps[i];
                if (!WetSlot(step.Slot)) continue;
                if (step.Start < 0)
                {
                    if (BeforePlant(step.Walker, step.Actors, step.Slot, step.Lead))
                    {
                        if ((windArt[step.Slot].b & WetFeet)!=0)
                            landings[arrivals++]=new Vector4(step.Slot, -1, 0, 0);
                        steps[kept++] = step;
                        continue;
                    }
                    step.Start = time;
                    step.Walker = null;
                    step.Actors = null;
                }
                float elapsed=time-step.Start;
                if (elapsed<.32f && (windArt[step.Slot].b & WetFeet)!=0)
                    landings[arrivals++]=new Vector4(step.Slot, elapsed, step.Size, 0);
                float age = elapsed / (.42f + .40f*step.Size);
                if (age >= 1) continue;
                steps[kept++] = step;
                float entry = step.Lead>0 ? 1-Mathf.SmoothStep(0,1,Mathf.Min(1,age*3)) : 0;
                float radius = step.Size * (3.5f + 11.5f * age * (2 - age) + 2.5f*entry);
                float strength = step.Size * (1 + .67f*entry) * (1 - Mathf.SmoothStep(0, 1, age));
                rings[visible++] = new Vector4(step.Feet.x, step.Feet.y, radius, strength);
            }
            if (kept < stepCount) System.Array.Clear(steps, kept, stepCount-kept);
            stepCount = kept;
            ShowSteps(visible);
            ShowLandings(arrivals);
        }

        void ShowSteps(int count)
        {
            if (count == 0 && shownSteps == 0) return;
            shownSteps = count;
            turfWind.Ripples(rings, count);
            plantWind.Ripples(rings, count);
            vergeWind.Ripples(rings, count);
        }
    }
}
