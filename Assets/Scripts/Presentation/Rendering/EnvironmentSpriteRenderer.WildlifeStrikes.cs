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
            internal int Frame, Phase, Row;
            internal bool Landed, Hit, Lethal;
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
                Actor = body.Owner, Target = target, From = from, To = to, Row = body.StrikeRow,
                ActionId = MeleeStrikeScope.Current.ActionId,
                Frame = Time.frameCount, Started = Time.unscaledTimeAsDouble
            });
        }

        void OnWildlifeDamage(Entity target, Entity source, Zone zone, int amount, bool lethal)
        {
            if (amount > 0) RegisterContact(source, target, zone, true, lethal);
        }

        void OnWildlifeContact(Entity actor, Entity target, Zone zone) =>
            RegisterContact(actor, target, zone, false, false);

        void RegisterContact(Entity source, Entity target, Zone zone, bool damage, bool lethal)
        {
            if (zone == null || zone != foliageZone) return;
            for (int i = strikes.Count - 1; i >= 0; --i)
            {
                var s = strikes[i];
                // A poison or bleed tick may follow a miss during the same
                // Unity frame. Count both hands, but only for this action.
                if (s.Actor != source || s.Target != target || s.Frame != Time.frameCount ||
                    s.ActionId != MeleeStrikeScope.Current.ActionId) continue;
                s.Landed = true;
                s.Hit |= damage;
                s.Lethal |= lethal;
                strikes[i] = s;
                return;
            }
        }

        // Ordinary melee resolves synchronously. Start with the extension on
        // the submitted hurt frame, without imposing a new windup on combat.
        internal static int StrikePhase(double age) =>
            age < .060 ? 0 : age < .106 ? 1 : age < .160 ? 2 : age < .222 ? 3 : age < .300 ? 4 : -1;

        // A full-width miss bar can read as a weapon across the traveler,
        // or hide a countering animal's face. Keep the mark inside the
        // same disclosed cell, away from the other end of the exchange.
        internal int WildlifeMissLane(Zone zone, int x, int y)
        {
            if (zone == null || zone != foliageZone || !RenderingEnabled || !FlatPixelGreyboxEnabled) return 0;
            for (int i = strikes.Count - 1; i >= 0; --i)
            {
                var s = strikes[i];
                if (s.Row < WildlifeStrikeArt.Hound) continue;
                if (s.From.X == x && s.From.Y == y && StillVisible(s))
                    return s.To.Y > y ? 11 : -11;
                // The bird and frog also roll a second natural hand. A
                // landed first or second hand can coexist with a gray dash.
                bool paired = s.Row is >= WildlifeStrikeArt.Viper and <= WildlifeStrikeArt.NightViper
                    or >= WildlifeStrikeArt.Scorpion and <= WildlifeStrikeArt.NightReed
                    or >= WildlifeStrikeArt.Gin and <= WildlifeStrikeArt.NightGin;
                if ((!s.Landed || paired) && s.To.X == x && s.To.Y == y &&
                    s.Target.HasTag("Player") && StillVisible(s))
                    return s.From.Y > y ? 11 : -11;
            }
            return 0;
        }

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
                double age = now - s.Started;
                int phase = StrikePhase(age);
                // The hound's two glass jaws need a visible closed pose.
                // Borrow 10 ms from release, keeping the same .300 s end.
                if (s.Row == WildlifeStrikeArt.Hound && s.Hit && phase == 2 && age < .116)
                    phase = 1;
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
        internal static int StrikeCel(int row, int phase, bool hit, int dx, int dy, bool west, out Vector3 offset,
            bool openCorner = false)
        {
            offset = Vector3.zero;
            if (phase < 0 || phase > 4) return -1;
            if (row >= WildlifeStrikeArt.Grazer)
                return FollowThroughCel(row, phase, hit, dx, dy, west, openCorner, out offset);
            if (row >= WildlifeStrikeArt.Viper)
                return RiposteCel(row, phase, hit, dx, dy, west, out offset);
            // The hound rests facing right, the steward facing left. Turn
            // the head through a three-quarter view before restoring either.
            if (phase == 4 && (row == WildlifeStrikeArt.Hound && dx < 0 ||
                               row == WildlifeStrikeArt.Steward && dx > 0)) return 12;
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

        // The attack drawings face left. Only the attacking tile and its
        // interaction rim turn. All positions below are native screen pixels.
        static int ContactCel(int row, int phase, bool hit, int dx, int dy, bool west, out Vector3 offset)
        {
            int back = west ? 1 : -1;
            bool wing = row is WildlifeStrikeArt.Lantern or WildlifeStrikeArt.Bat or WildlifeStrikeArt.Grove;
            offset = Vector3.zero;
            if (!hit)
            {
                // The flying pair banks just clear of the missed target.
                // The grounded poses plant their feet in the source cell.
                if (wing)
                {
                    int straightUp = dx == 0 ? 1 : 2;
                    float amount = phase == 0 ? 1 : phase == 1 ? .75f : .5f;
                    offset = dy == 0 ? new Vector3(back, 0, 0) / 16f :
                        new Vector3(Mathf.Round((dx == 0 ? back : dx) * amount),
                            Mathf.Round((dy < 0 ? straightUp : -3) * amount), 0) / 16f;
                }
                if (phase < 2) return 5 + phase;
                return row is WildlifeStrikeArt.Hound or WildlifeStrikeArt.Steward ? 13 : 2;
            }
            if (dy == 0) return phase;

            // Each high and low cel has a distinct point of contact. Bring
            // that point to the hood and withdraw the far leg or wing first.
            bool straight = dx == 0, north = dy < 0;
            int side = straight ? back : dx;
            Vector2Int tip;
            if (wing)
            {
                tip = phase switch
                {
                    0 when north => straight ? new(8 * back, row == WildlifeStrikeArt.Bat ? 6 : 5) : new(3 * dx, 9),
                    0 => straight ? new(6 * back, -7) : new(5 * dx, -9),
                    1 => new(straight ? 3 * back : dx, north ? 3 : -4),
                    _ => new(0, north ? 1 : -1)
                };
            }
            else if (row == WildlifeStrikeArt.Spider)
            {
                tip = phase switch
                {
                    0 when north => straight ? new(2 * back, 5) : new(4 * dx, 9),
                    0 => straight ? new(5 * back, -9) : new(4 * dx, -10),
                    1 when north => new(2 * side, 3),
                    1 => straight ? new(3 * back, -4) : new(dx, -7),
                    _ => north ? new(side, 1) : new(0, -2)
                };
            }
            else
            {
                bool dog = row == WildlifeStrikeArt.Hound;
                // The dog steps around its foreleg and the steward raises
                // its crop on a slant. Keep the flank in the source column.
                if (phase == 0 && !straight)
                {
                    offset = new Vector3(3 * dx, north ? 4 : -5, 0) / 16f;
                    return north ? 10 : 11;
                }
                tip = phase switch
                {
                    0 => new(6 * back, north ? (dog ? 5 : 4) : -8),
                    1 when north => new(straight ? 3 * back : 2 * dx, straight && !dog ? 2 : 3),
                    1 => new((straight ? 3 : 2) * back, -4),
                    _ => north ? new(side, 1) : new(0, -2)
                };
            }
            offset = new Vector3(tip.x, tip.y, 0) / 16f;
            if (north) return phase == 0 ? 7 : 9;
            return phase < 2 ? 8 : 2;
        }

        static bool RestsEast(int row) => row is WildlifeStrikeArt.Hound or WildlifeStrikeArt.Viper or
            WildlifeStrikeArt.FieldSnake or WildlifeStrikeArt.Magpie or WildlifeStrikeArt.FieldGrazer or
            WildlifeStrikeArt.NightGrazer or WildlifeStrikeArt.Stalker or WildlifeStrikeArt.Gecko;

        // These drawings face left for a lateral contact, with separate
        // foreshortened views for the high, low and diagonal reaches. The
        // second beat closes the jaw or flattens the palm against the target.
        static int FollowThroughCel(int row, int phase, bool hit, int dx, int dy, bool west, bool openCorner,
            out Vector3 offset)
        {
            offset = Vector3.zero;
            bool frontal = row is >= WildlifeStrikeArt.Gin and <= WildlifeStrikeArt.NightGin;
            if (phase == 4 && !frontal && west == RestsEast(row)) return 12;
            if (phase >= 3) return phase;
            if (!hit) return phase == 2 ? 13 : (dy < 0 ? 14 : dy > 0 ? 16 : 5) + phase;
            if (dy == 0) return phase;
            // Fold the raised foreleg or jaw before returning to the
            // ordinary view. A direct switch to the side would skip the turn.
            if (phase == 2)
            {
                if (frontal || row == WildlifeStrikeArt.Warden) return dy < 0 ? 15 : 17;
                if (row <= WildlifeStrikeArt.NightGrazer) return dy < 0 ? 14 : 16;
                return 2;
            }

            bool straight = dx == 0, high = dy < 0;
            Vector2Int step = row switch
            {
                <= WildlifeStrikeArt.NightGrazer when straight => new(0, high ? 7 : -3),
                <= WildlifeStrikeArt.NightGrazer => new(4 * dx, -4 * dy),
                WildlifeStrikeArt.Stalker or WildlifeStrikeArt.Gecko => new(2 * dx, -dy * (straight ? 3 : 5)),
                _ => new(0, -4 * dy)
            };
            offset = new Vector3(step.x, step.y, 0) / 16f;
            if (!straight && openCorner) return 21 + 2 * phase + (high ? 0 : 1);
            if (phase == 0) return (straight ? 7 : 10) + (high ? 0 : 1);
            return straight ? high ? 9 : 18 : high ? 20 : 19;
        }

        // The resting snake and its regional variant can face opposite ways.
        // Keep the standing pose and the existing idle sheet in that view.
        static int RiposteCel(int row, int phase, bool hit, int dx, int dy, bool west, out Vector3 offset)
        {
            offset = Vector3.zero;
            bool snake = row <= WildlifeStrikeArt.FieldSnake;
            if (phase == 4 && (snake || row == WildlifeStrikeArt.Magpie) && west == RestsEast(row))
                return 12;
            if (phase >= 3) return phase;
            // The short reach points high or low and leaves room for the
            // traveler's rim. The last recovery is common to all three.
            if (!hit) return phase == 2 ? 13 : (dy < 0 ? 14 : dy > 0 ? 16 : 5) + phase;
            if (dy == 0) return phase;
            if (phase == 2) return 2;
            bool straight = dx == 0, high = dy < 0;
            int back = west ? 1 : -1;
            if (phase == 1)
            {
                if (high && !snake) offset.y = (row == WildlifeStrikeArt.Scorpion ? 1 : 3) / 16f;
                return high ? 9 : straight ? 18 : 19;
            }
            // Put the tip exactly on the neighbor. In particular, the
            // scorpion plants its pincers and sends only its hook overhead.
            Vector2Int step = row switch
            {
                <= WildlifeStrikeArt.FieldSnake => new(0, -dy * (straight ? 3 : 4)),
                WildlifeStrikeArt.Scorpion when straight => high ? new(2 * back, 2) : new(4 * back, -3),
                WildlifeStrikeArt.Scorpion => new(2 * dx, -3 * dy),
                WildlifeStrikeArt.Magpie when straight => high ? new(1, 4) : new(0, -4),
                _ when straight => new(1, -dy),
                _ => new(3 * dx, high ? 3 : -4)
            };
            offset = new Vector3(step.x, step.y, 0) / 16f;
            return (straight ? 7 : 10) + (high ? 0 : 1);
        }

        // On the impact frame a poisoned traveler can already be doubled
        // over. Follow the near edge of the hood or boot in whole pixels.
        // Keep the original registration if a diagonal crosses another body.
        internal static Vector3 BentReach(in AfflictionPose pose, Cell from, Cell to)
        {
            int dx = to.X - from.X, dy = to.Y - from.Y;
            if (dy == 0 || pose.Scale.y >= 1f) return Vector3.zero;
            var anchor = new Vector3(-4 * dx, 9 * dy, 0);
            var shift = pose.Rotation * Vector3.Scale(anchor, pose.Scale) + pose.Offset * 16 - anchor;
            int x = 0, y = Mathf.RoundToInt(shift.y);
            // Leave one pixel of purchase through the horizontal hurt shake.
            // On the low west diagonal the traveler leans into the attack.
            if (dy < 0) y = Mathf.Clamp(y + 1, 1, 4);
            else if (dx < 0) y = Mathf.Clamp(y + 2, -5, -1);
            else
            {
                x = Mathf.Clamp(Mathf.RoundToInt(shift.x), 0, 2) + dx;
                y = Mathf.Clamp(y + dx - 1, -7, -1);
            }
            if (dx != 0 && Crowded(from, from.X, to.Y)) return Vector3.zero;
            if (x > 0 && (Crowded(from, from.X + 1, from.Y) ||
                dx == 0 && Crowded(from, from.X + 1, to.Y))) x = 0;
            return new Vector3(x, y, 0) / 16f;
        }

        static bool Crowded(Cell from, int x, int y)
        {
            var cell = from.ParentZone.GetCell(x, y, from.Level);
            if (cell is not { IsVisible:true, Explored:true }) return true;
            var other = cell.GetTopVisibleObject();
            return other != null && cell.ShowsOccupant(other) &&
                (other.HasTag("Creature") || other.HasTag("Player"));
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
                if (!free || !StillVisible(s) || LimbSilhouette.Missing(body.Owner) != 0 ||
                    s.Row == WildlifeStrikeArt.Warden &&
                    s.Target.GetEffect<GrappledEffect>() is { Broken: false } grip && grip.GrapplerId == s.Actor.ID)
                {
                    strikes.RemoveAt(i);
                    return null;
                }
                int dx = s.To.X - s.From.X;
                int dy = s.To.Y - s.From.Y;
                bool west = body.Watch.West;
                if (body.StrikeRow >= WildlifeStrikeArt.Hound)
                {
                    west = dx < 0 || dx == 0 && (body.StrikeRow >= WildlifeStrikeArt.Grazer || !RestsEast(body.StrikeRow));
                    // Both of the frog's eyes face the camera again in the
                    // last drawing. Restore the original asymmetric markings.
                    if (s.Phase == 4 && body.StrikeRow is >= WildlifeStrikeArt.Gin and <= WildlifeStrikeArt.NightGin)
                        west = true;
                    body.StrikeMirror = !west;
                }
                // A stopped blow reaches the unhurt body but springs away
                // without the clamp. A damaging second hand keeps the clamp.
                bool stopped = body.StrikeRow >= WildlifeStrikeArt.Hound && s.Landed && !s.Hit;
                int phase = stopped && s.Phase == 1 ? 2 : s.Phase;
                // Only spread the jaw or palm when both flanking cells are
                // in view and free of other bodies. Recheck on the press.
                bool open = body.StrikeRow >= WildlifeStrikeArt.Grazer && phase < 2 &&
                    (s.Hit || stopped) && dx != 0 && dy != 0 &&
                    !Crowded(s.From, s.From.X, s.To.Y) && !Crowded(s.From, s.To.X, s.From.Y);
                int cel = StrikeCel(body.StrikeRow, phase, s.Hit || stopped, dx, dy, west, out offset, open);
                if (body.StrikeRow >= WildlifeStrikeArt.Viper && phase == 0 && dy != 0 &&
                    s.Hit && !s.Lethal && s.Target.HasTag("Player"))
                {
                    int step = (int)(s.Started * AfflictionPose.StepsPerSecond);
                    var pose = AfflictionPose.Sample(AfflictionPose.ForLivingActor(s.Target), step);
                    offset += BentReach(pose, s.From, s.To);
                }
                return strikeArt.PaintedFrame(body.StrikeRow, cel);
            }
            return null;
        }
    }
}
