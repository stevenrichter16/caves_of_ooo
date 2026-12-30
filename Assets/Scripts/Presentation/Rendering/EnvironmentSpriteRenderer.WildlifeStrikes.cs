using CavesOfOoo.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        struct Strike
        {
            internal Entity Actor, Target;
            internal string ActionId;
            internal Cell From, To;
            internal double Started;
            internal int Frame, Phase;
            internal bool Hit, Lethal;
        }

        WildlifeStrikeArt strikeArt;
        readonly List<Strike> strikes = new(2);

        void CancelStrike(Entity owner)
        {
            for (int i = strikes.Count - 1; i >= 0; --i)
            {
                if (strikes[i].Actor != owner) continue;
                strikes.RemoveAt(i);
                _lastAfflictionStep = -1;
            }
        }

        void BeginStrike(StaticAfflictionBody body, Cell from, Entity target, Cell to)
        {
            if (body.StrikeRow < 0 || strikeArt == null || !strikeArt.Frame(body.StrikeRow, 0)) return;
            // Coalesce simultaneous hands. A second action interrupts the old
            // recovery and never queues another hit after the turn has ended.
            CancelStrike(body.Owner);
            _tileWalks.Remove(body.Owner);
            strikes.Add(new Strike
            {
                Actor = body.Owner, Target = target, From = from, To = to,
                ActionId = MeleeStrikeScope.Current.ActionId,
                Frame = Time.frameCount, Started = Time.unscaledTimeAsDouble
            });
        }

        void OnWildlifeDamage(Entity target, Entity source, Zone zone, int amount, bool lethal)
        {
            if (amount <= 0 || zone == null || zone != foliageZone) return;
            for (int i = strikes.Count - 1; i >= 0; --i)
            {
                var s = strikes[i];
                // A poison or bleed tick may follow a miss during the same
                // Unity frame. Count both hands, but only for this action.
                if (s.Actor != source || s.Target != target || s.Frame != Time.frameCount ||
                    s.ActionId != MeleeStrikeScope.Current.ActionId) continue;
                s.Hit = true;
                s.Lethal |= lethal;
                strikes[i] = s;
                return;
            }
        }

        // Ordinary melee resolves synchronously. Start with the extension on
        // the submitted hurt frame, without imposing a new windup on combat.
        internal static int StrikePhase(double age) =>
            age < .060 ? 0 : age < .106 ? 1 : age < .160 ? 2 : age < .222 ? 3 : age < .300 ? 4 : -1;

        static bool StillVisible(in Strike s)
        {
            if (!PresentAt(s.Actor, s.From) || s.To is not { IsVisible:true, Explored:true }) return false;
            var visible = s.To.GetTopVisibleObject();
            if (visible == s.Target)
                return s.To.ParentZone.GetEntityCell(s.Target) == s.To && s.To.ShowsOccupant(s.Target);
            // A known lethal contact can close over the empty mark or remains,
            // never across a different actor just revealed in the same place.
            return s.Lethal && s.Target.SpatialZone == null &&
                (visible == null || !visible.HasTag("Creature") && !visible.HasTag("Player"));
        }

        bool AdvanceStrikes(double now)
        {
            bool changed = false;
            for (int i = strikes.Count - 1; i >= 0; --i)
            {
                var s = strikes[i];
                int phase = StrikePhase(now - s.Started);
                if (phase < 0 || !StillVisible(s))
                {
                    strikes.RemoveAt(i);
                    changed = true;
                }
                else if (phase != s.Phase)
                {
                    s.Phase = phase;
                    strikes[i] = s;
                    changed = true;
                }
            }
            return changed;
        }

        // Use the authored turn and a brief displacement in whole game pixels.
        // The center of the struck tile stays where the simulation put it.
        internal static int StrikeCel(int row, int phase, bool hit, int dx, int dy, bool west, out Vector3 offset)
        {
            offset = Vector3.zero;
            if (phase < 0 || phase > 4) return -1;
            if (phase >= 3) return phase;
            if (row >= WildlifeStrikeArt.Hound)
                return ContactCel(row, phase, hit, dx, dy, west, out offset);
            int side = west ? -1 : 1;
            if (!hit)
            {
                // A miss has a short drawing of its own. The outline and the
                // traveler's miss indicator each need space at the cell edge.
                int shortCel = phase < 2 ? 5 + phase : 2;
                if (dy == 0)
                {
                    offset.x = -side / 16f;
                    return shortCel;
                }
                int aim = dx == 0 ? -4*side : dx;
                // A southward miss by a low amphibian tucks its feet. Its
                // resting toes already reach the next tile's hood line.
                int lift = dy < 0 ? row switch { 0 => 3, 1 => 5, 2 => 4, 5 => 7, _ => 5 }
                         : dx != 0 ? -2
                         : row switch { 0 or 1 => -2, 2 => -3, 5 => 2, _ => 1 };
                float recoil = phase == 0 ? 1 : phase == 1 ? .75f : .5f;
                offset = new Vector3(Mathf.Round(aim*recoil),Mathf.Round(lift*recoil),0) / 16f;
                if (lift > 0 && dy > 0) offset.y = lift / 16f;
                return shortCel;
            }
            if (dy == 0) return phase;

            // Register the authored tip against the leading edge of the
            // neighboring cell. The eagle lifts a talon much higher than the
            // glass frog can lift its web, and their low strikes differ too.
            bool straight = dx == 0;
            int x = straight ? -side * 9 : dx * 3;
            int y = dy < 0 ? row switch { 0 or 1 => -8, 2 => straight ? -6 : -7, _ => straight ? -10 : -11 }
                            : row switch { 0 => 7, 1 => 8, 2 => straight ? 11 : 12,
                                5 => straight ? 5 : 6, _ => straight ? 6 : 7 };
            float amount = phase == 0 ? 1f : phase == 1 ? .72f : .30f;
            offset = new Vector3(Mathf.Round(x * amount), -Mathf.Round(y * amount), 0) / 16f;
            if (phase == 2) return dy < 0 ? 9 : 2;
            if (phase == 1) return dy < 0 ? 9 : 1;
            return dy < 0 ? 7 : 8;
        }

        // These poses already extend to the left side of the next cell.
        // The opposite side of the traveler carries a pack. Leave a couple
        // of pixels for it so the nose and bill stay visible on that side.
        static int ContactCel(int row, int phase, bool hit, int dx, int dy, bool west, out Vector3 offset)
        {
            const int dog = WildlifeStrikeArt.Hound, bird = WildlifeStrikeArt.Steward;
            const int bat = WildlifeStrikeArt.Bat, spider = WildlifeStrikeArt.Spider;
            offset = Vector3.zero;
            if (!hit) return phase < 2 ? 5 + phase : 2;
            if (dy == 0)
            {
                int reach = west ? (row is dog or bird or bat ? 0 : -1) : -2;
                offset.x = (phase == 0 ? reach : phase == 1 && !west ? -1 : 0) / 16f;
                return phase;
            }

            // Hook, fangs, and the leading edge of a wing sit at different
            // heights. Use the upper and lower drawings as the contact
            // anchors, then gather the feet back underneath the body.
            bool straight = dx == 0;
            int side = west ? -1 : 1;
            int x = straight ? (row == spider ? 5 : 6)
                : dy < 0 ? (row is dog or bird or bat ? -3 : -4)
                : row switch { dog => -6, bat or spider => -4, _ => -5 };
            int y = dy < 0
                ? row switch { dog or spider => -5, bird => straight ? -4 : -5,
                    bat => straight ? -3 : -5, _ => straight ? -2 : -4 }
                : straight ? row switch { dog or bird or spider => 8, bat => 6, _ => 7 }
                : row == spider ? 10 : 9;
            float amount = phase == 0 ? 1 : phase == 1 ? .55f : .22f;
            offset = new Vector3(-side * Mathf.Round(x * amount), -Mathf.Round(y * amount), 0) / 16f;
            if (dy < 0) return phase == 0 ? 7 : 9;
            return phase == 0 ? 8 : phase;
        }

        Tile StrikeFrame(StaticAfflictionBody body, bool free, out Vector3 offset)
        {
            offset = Vector3.zero;
            for (int i = strikes.Count - 1; i >= 0; --i)
            {
                var s = strikes[i];
                if (s.Actor != body.Owner || s.From != body.Cell) continue;
                // Contact by another attacker, knockback, gripping, a severed
                // limb or a lost sightline interrupts this take permanently.
                if (!free || !StillVisible(s) || LimbSilhouette.Missing(body.Owner) != 0)
                {
                    strikes.RemoveAt(i);
                    return null;
                }
                int dx = s.To.X - s.From.X;
                int dy = s.To.Y - s.From.Y;
                bool west = body.Watch.West;
                if (body.StrikeRow >= WildlifeStrikeArt.Hound)
                {
                    west = dx < 0 || (dx == 0 && body.StrikeRow != WildlifeStrikeArt.Hound);
                    body.StrikeMirror = !west;
                }
                int cel = StrikeCel(body.StrikeRow, s.Phase, s.Hit, dx, dy, west, out offset);
                return strikeArt.Frame(body.StrikeRow, cel);
            }
            return null;
        }
    }
}
