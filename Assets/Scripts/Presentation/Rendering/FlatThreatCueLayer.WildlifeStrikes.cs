using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatThreatCueLayer
    {
        // One visible approach per actual warning. This is deliberately outside
        // StoopPart. A restored game shows the warning and never replays a hit.
        Dictionary<Entity, (Cell from, Cell mark, double began, bool ready)> approaches = new(),
            previousApproaches = new();
        bool flying;
        internal static int FlightFrame { get; private set; } = -1;

        internal static int Wing(Entity actor, Cell at, out int side)
        {
            side = 0;
            if (!posing || !posing.poses.TryGetValue(actor, out var sample) || sample.cell != at)
                return -1;
            side = sample.side;
            return sample.wing - 1;
        }

        void ConfirmDive(Entity target, Entity source, Zone zone, int amount, bool lethal)
        {
            if (actions.Count == 0 || amount <= 0 || zone == null || zone != observed ||
                source?.BlueprintName != "SkySari" || target == null) return;
            for (int i = actions.Count - 1; i >= 0; --i)
            {
                var a = actions[i];
                if (a.actor != source || a.kind != WildAttack.Dive || a.time != Time.unscaledTimeAsDouble ||
                    a.quarry != target || a.at != zone.GetEntityCell(target)) continue;
                a.hit = true;
                a.lethal |= lethal;
                actions[i] = a;
                frame = -1;
                return;
            }
        }

        static bool AtMark(Entity target, Cell mark, bool lethal)
        {
            if (mark.ParentZone.GetEntityCell(target) == mark && Body(target,mark)) return true;
            if (!lethal || target.SpatialZone != null) return false;
            var next = mark.GetTopVisibleObject();
            return next == null || !next.HasTag("Creature") && !next.HasTag("Player");
        }

        void WingPose(Entity bird, Cell from, int side, int cel, Vector2 shift)
        {
            var p = new Vector3(Round(shift.x), -Round(shift.y), 0) / 16f;
            poses[bird] = (from, Matrix4x4.Translate(p), cel+1, side);
            flying = true;
        }

        static Vector2 Climb(Vector2 home, Vector2 crest, float t)
        {
            var path = Vector2.Lerp(home, crest, t*(2-t));
            path.y -= 28*t*(1-t);
            return path;
        }

        // A straight ground path can be clear while the wing would pass a
        // hidden tile one row above it. Test the center of the raised arc too.
        static bool ClearArc(Cell from, Vector2 home, Vector2 crest)
        {
            var anchor = Anchor(from);
            int steps = 8 + CeilToInt(Max(Abs(crest.x-home.x),Abs(crest.y-home.y)) / 2);
            for (int i = 0; i <= steps; ++i)
            {
                var center = anchor + Climb(home,crest,i/(float)steps);
                var cell = from.ParentZone.GetCell(FloorToInt(center.x/16),FloorToInt(center.y/24),from.Level);
                if (cell is not { IsVisible:true, Explored:true }) return false;
            }
            return true;
        }

        void ApproachMark(Entity bird, Cell from, Cell mark, bool near, double now, float beat)
        {
            int side = System.Math.Sign(mark.X - from.X);
            if (side == 0) side = bird.GetPart<RenderPart>()?.VisualFacing == EntityVisualFacing.West ? -1 : 1;
            int cel = beat < 0 ? 1 : 0;
            var home = new Vector2(0, -3 - beat);
            var crest = Anchor(mark) - Anchor(from) + new Vector2(-side*6,-25-beat);
            if (!near || !ClearFlight(from,mark) || !ClearArc(from,home,crest))
            {
                WingPose(bird,from,side,cel,home);
                return;
            }
            if (!previousApproaches.TryGetValue(bird, out var climb) || climb.mark != mark || climb.from != from)
                climb = (from, mark, now, false);
            float t = Clamp01((float)(now - climb.began) / .22f);
            approaches[bird] = (from,mark,climb.began,t >= .94f);

            // The final warning pays for the visible approach. Keep a small
            // ground shadow at the actor's actual tile until landing is paid.
            var arc = Climb(home,crest,t);
            WingPose(bird,from,side,t is > .18f and < .86f ? 2 : cel,arc);
            var foot = Anchor(from) + new Vector2(0,6);
            Stroke(foot - new Vector2(4,0), foot + new Vector2(4,0), 0x21182b, .6f*t);
            Stroke(foot - new Vector2(2,1), foot + new Vector2(2,-1), 0x21182b, .45f*t);
        }

        static bool BreakAway(WildAttack kind, Cell from, Cell mark) =>
            kind == WildAttack.PullUp || Abs(mark.X-from.X) > 1 || Abs(mark.Y-from.Y) > 1;

        static bool LateApproach(WildAttack kind, Cell launch, bool poised) =>
            kind == WildAttack.Miss && launch != null && !poised;

        static double EagleDuration(WildAttack kind, Cell from, Cell mark, Cell launch, bool poised) =>
            BreakAway(kind,from,mark) ? .4 : .38 + (LateApproach(kind,launch,poised) ? Approach : 0);

        static bool RoomForWing(Cell cell)
        {
            if (cell is not { IsVisible:true, Explored:true }) return false;
            var other = cell.GetTopVisibleObject();
            return other == null || !cell.ShowsOccupant(other) ||
                !other.HasTag("Creature") && !other.HasTag("Player");
        }

        // Start over the vacated mark. Bank back through a visible, open
        // corner before crossing the hood. Recheck as other actors move.
        static Vector2 EmptyReturn(Cell from, Cell mark, Vector2 delta, float age)
        {
            if (from.X != mark.X && from.Y != mark.Y)
            {
                var vertical = from.ParentZone.GetCell(mark.X,from.Y,from.Level);
                var horizontal = from.ParentZone.GetCell(from.X,mark.Y,from.Level);
                bool rise = RoomForWing(vertical), cross = RoomForWing(horizontal);
                // No clear intermediate silhouette fits between two bodies.
                // Cut on the upstroke, keeping both poses over known ground.
                if (!rise && !cross) return age < .176f ? delta : Vector2.zero;
                if (rise != cross)
                {
                    var bend = Anchor(rise ? vertical : horizontal) - Anchor(from);
                    float first = SmoothStep(0,1,InverseLerp(.085f,.204f,age));
                    float last = SmoothStep(0,1,InverseLerp(.171f,.298f,age));
                    return (delta-bend)*(1-first) + bend*(1-last);
                }
            }
            return new Vector2(delta.x * (1-SmoothStep(0,1,InverseLerp(.094f,.296f,age))),
                               delta.y * (1-SmoothStep(0,1,InverseLerp(.085f,.268f,age))));
        }

        void EagleStrike(Entity bird, Cell from, Cell mark, WildAttack kind, float age, Cell launch,
            bool hit, bool poised, int side)
        {
            var delta = Anchor(mark) - Anchor(from);
            if (BreakAway(kind,from,mark))
            {
                float lift = Pulse(age,.4f);
                WingPose(bird,from,side,5,new Vector2(0,-6*lift));
                return;
            }
            // A sidestep can happen before a full warning was drawn. On that
            // empty attack only, start the arc from the last visible hover.
            if (LateApproach(kind,launch,poised))
            {
                if (age < Approach)
                {
                    float t = Clamp01(age/Approach);
                    var p = Vector2.Lerp(Anchor(launch)-Anchor(from)+new Vector2(0,-3),
                        delta+new Vector2(-side*4,-10),t*t);
                    WingPose(bird,from,side,2,p);
                    return;
                }
                age -= Approach;
            }
            if (kind == WildAttack.Miss)
            {
                // Only the vacated mark uses a folded wing. Preserve the
                // approach facing and the four original time windows.
                int tucked = age < .094f ? 6 : age < .176f ? 7 : age < .297f ? 8 : 9;
                WingPose(bird,from,side,tucked,EmptyReturn(from,mark,delta,age));
            }
            else
            {
                // Meet the hood, or close short over an occupied mark.
                float bank = SmoothStep(0,1,InverseLerp(.078f,.346f,age));
                float open = Pulse(age-.066f,.274f);
                var contact = delta + new Vector2(-side*4, hit ? -14 : -21);
                var pos = contact * (1-bank) + new Vector2(-side*3*open,-9*open);
                int pose = age < .094f ? (hit ? 3 : 4) : age < .176f ? 1 : age < .297f ? 0 : 5;
                WingPose(bird,from,side,pose,pos);
            }
            // Two grains at the real point of contact. A dodge throws up
            // soil only. Do not draw a second pair of procedural talons.
            if (!hit && kind != WildAttack.Miss) return;
            for (int i=-1; i<=1; i+=2)
            {
                float t = Clamp01(age/.205f);
                var p = Anchor(mark)+new Vector2(i*(3+7*t),(hit ? -5 : 5)-16*t*(1-t));
                Dot(p,hit ? 0xffedac : 0xb78138,1-t);
            }
        }
    }
}
