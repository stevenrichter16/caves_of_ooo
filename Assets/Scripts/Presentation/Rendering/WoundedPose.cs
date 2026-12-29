using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // The active body supplies the palette, load-bearing foot and joint heights.
    // Keep all poses in source coordinates so a westward flip carries the wound.
    internal sealed class WoundedPose : System.IDisposable
    {
        [System.Flags]
        internal enum Posture
        {
            None = 0, Guard = 1, Fold = 2, Buckle = 4, Drag = 8, Reverse = 16,
            LeftArm = 32, RightArm = 64, NoDrag = 128
        }

        private const LimbRegion Legs = LimbRegion.Feet | LimbRegion.ForeLeft | LimbRegion.ForeRight |
            LimbRegion.MidLeft | LimbRegion.MidRight | LimbRegion.HindLeft | LimbRegion.HindRight;
        private const LimbRegion Left = LimbRegion.LeftArm | LimbRegion.LeftHand;
        private const LimbRegion Right = LimbRegion.RightArm | LimbRegion.RightHand;

        internal static Posture Select(Entity owner, int step, float walk, bool reverse)
        {
            var hp = owner.GetStat("Hitpoints");
            if (hp == null || hp.Value <= 0 || hp.Max <= 0 || CombatSystem.IsDeathHandled(owner))
                return Posture.None;
            var missing = LimbSilhouette.Missing(owner);
            bool critical = hp.Value <= hp.Max / 4;
            if (!critical && (missing & (Legs | Left | Right)) == 0 && !owner.HasEffect<HobbledEffect>())
                return Posture.None;
            if (owner.HasEffect<FrozenEffect>() || owner.HasEffect<ParalyzedEffect>() ||
                AfflictionPose.ForLivingActor(owner) != BodyAffliction.None) return Posture.None;

            Posture result = reverse ? Posture.Reverse : Posture.None;
            if ((missing & Legs) != 0) result |= Posture.NoDrag;
            var body = owner.GetPart<Body>();
            if ((critical || (missing & (Left | Right)) != 0) && body?.GetPartByType("Arm") != null)
            {
                // Reach across with the surviving hand. Never redraw a severed hand.
                if ((missing & Right) == 0) result |= Posture.RightArm;
                else if ((missing & Left) == 0) result |= Posture.LeftArm;
            }
            if (walk >= 0)
            {
                // Sag onto the sound leg, trail the other boot, then catch up
                // sharply. The simulation and root stride still finish together.
                if (walk < .14f) return result | Posture.Guard;
                if (walk < .46f) return result | Posture.Drag;
                if (walk < .76f) return result | Posture.Buckle;
                return result | Posture.Fold;
            }
            // Offset the resting cycle to avoid synchronised gasps in a crowd.
            int breath = (step + ((owner.ID?.GetHashCode() ?? 0) & 15)) % 25;
            return result | (breath < 7 || breath >= 22 ? Posture.Guard :
                breath < 12 || breath >= 15 ? Posture.Fold : Posture.Buckle);
        }

        private readonly BodySample body = new();
        private readonly Dictionary<(Sprite, Posture), (Tile Tile, uint Revision)> frames = new();

        internal Tile Frame(Sprite sprite, Posture pose)
        {
            if (!sprite || !sprite.texture || pose == Posture.None) return null;
            uint revision = sprite.texture.updateCount;
            if (frames.TryGetValue((sprite, pose), out var cached) && cached.Revision == revision)
                return cached.Tile;
            if (!body.Read(sprite)) return null;
            int w = body.Width, h = body.Height;
            int span = body.Crown - body.Foot, width = body.Right - body.Left + 1;
            if (span < 5 || width < 3) return null;
            int middle = (body.Left + body.Right) / 2;
            int facing = (pose & Posture.Reverse) != 0 ? -1 : 1;
            int bend = (pose & Posture.Buckle) != 0 ? 3 : (pose & Posture.Fold) != 0 ? 2 : 1;
            int sink = Mathf.Clamp(Mathf.RoundToInt(span * (.055f * bend)), 1, span / 3);
            int reach = Mathf.Min(bend, Mathf.CeilToInt(span * .14f));
            int hip = Mathf.Clamp(Mathf.RoundToInt(span * body.Hip), 2, span - 2);
            int shoulder = Mathf.Clamp(Mathf.RoundToInt(span * body.Shoulder), hip + 1, span - 1);
            bool drag = (pose & (Posture.Drag | Posture.NoDrag)) == Posture.Drag;
            int lag = drag ? Mathf.Clamp(width / 4, 1, 3) : 0;
            // The sole may occupy the outermost column even on a narrow body.
            // Limit its slide independently of the room available to the head.
            for (int y = 0; y <= span; y++)
            {
                int edgeSide = y < hip ? -facing : facing;
                int room = y < hip ? lag : reach;
                for (int i = 0; i < room; i++)
                {
                    if (body.Pixel(edgeSide > 0 ? w - 1 - i : i, body.Foot + y).a < 128) continue;
                    if (y < hip) lag = i;
                    else reach = i;
                    break;
                }
            }
            int lean = facing * reach;
            bool grasp = (pose & (Posture.LeftArm | Posture.RightArm)) != 0 && width >= 6 && span >= 10 &&
                span >= width && shoulder - hip >= 3;
            int side = (pose & Posture.LeftArm) != 0 ? 1 : -1;
            var image = new Color32[w * h];

            // Feet stay on the painted baseline. Compression is taken up at the
            // knee and ribs so the helmet/head keeps its native height.
            int Back(int y) => Mathf.RoundToInt(lean * Mathf.SmoothStep(0, 1,
                Mathf.InverseLerp(hip * .6f, shoulder + 1, y)));
            int Drop(int y) => Mathf.RoundToInt(sink * Mathf.InverseLerp(0, shoulder, y));
            for (int y = 0; y <= span; y++)
            {
                int shift = Back(y), row = body.Foot + y - Drop(y);
                int trail = Mathf.RoundToInt(lag * (1 - Mathf.InverseLerp(0, hip, y)));
                for (int x = body.Left; x <= body.Right; x++)
                {
                    var pixel = body.Pixel(x, y + body.Foot);
                    if (pixel.a == 0) continue;
                    // Fold the forearm into the ribs instead of leaving a
                    // second, hanging cuff outside the new elbow.
                    if (grasp && y >= hip - 1 && y < shoulder - 2 &&
                        side * (x - middle) >= width * .35f) continue;
                    int dst = x + shift;
                    if ((x - middle) * facing <= 0) dst -= facing * trail;
                    if (dst >= 0 && dst < w) image[row * w + dst] = pixel;
                }
            }

            if (grasp)
            {
                // Borrow the visible sleeve and cuff colours. The fist travels
                // inward on the wince and loosens with the next breath.
                int shoulderX = middle + side * Mathf.Max(2, width * 3 / 10);
                int sy = shoulder - 1;
                int elbowX = shoulderX + Back(hip);
                int elbowY = body.Foot + hip - Drop(hip);
                int handX = middle + Back(sy) - side * (bend == 1 ? 0 : 1);
                int handY = elbowY + 1 + bend / 2;
                Color32 Sample(int y)
                {
                    var best = body.Pixel(middle, y + body.Foot);
                    for (int i = 0; i < width / 3; i++)
                    {
                        var p = body.Pixel(shoulderX - side * i, y + body.Foot);
                        if (p.a > 128 && p.r + p.g + p.b > best.r + best.g + best.b) best = p;
                    }
                    return best;
                }
                var cloth = Sample(sy);
                var cuff = Sample(hip + 1);
                var edge = new Color32((byte)(cloth.r / 4), (byte)(cloth.g / 4), (byte)(cloth.b / 4), 255);
                int length = Mathf.Abs(handX - elbowX);
                for (int i = 0; i <= length; i++)
                {
                    int x = elbowX - i * side;
                    int y = Mathf.RoundToInt(Mathf.Lerp(elbowY, handY, (float)i / Mathf.Max(1, length)));
                    if (x < 0 || x >= w || y < 1 || y + 2 >= h) continue;
                    int index = y * w + x;
                    image[index - w] = image[index + 2*w] = edge;
                    image[index] = cloth;
                    image[index + w] = i < length - 1 ? cloth : cuff;
                }
            }

            // Updating the texture under an existing sprite (art iteration)
            // also refreshes any live tile or actor borrowing its pose.
            if (cached.Tile)
            {
                var current = cached.Tile.sprite.texture;
                current.SetPixels32(image);
                current.Apply(false, false);
                frames[(sprite, pose)] = (cached.Tile, revision);
                return cached.Tile;
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave, name = "Wounded pose"
            };
            texture.SetPixels32(image);
            texture.Apply(false, false);
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.colliderType = Tile.ColliderType.None;
            tile.flags = TileFlags.None;
            tile.sprite = Sprite.Create(texture, new Rect(0, 0, w, h), body.Pivot / new Vector2(w, h),
                16, 0, SpriteMeshType.FullRect);
            tile.sprite.hideFlags = HideFlags.HideAndDontSave;
            frames[(sprite, pose)] = (tile, revision);
            return tile;
        }

        public void Dispose()
        {
            body.Dispose();
            foreach (var entry in frames.Values)
            {
                var tile = entry.Tile;
                Release(tile.sprite.texture);
                Release(tile.sprite);
                Release(tile);
            }
            frames.Clear();
        }

        private static void Release(Object obj)
        {
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }

    public sealed partial class AnimatedEntityRenderer
    {
        private WoundedPose _woundArt;

        private void ApplyWoundedPose(EntityView view, int step)
        {
            if (view.Dying || view.State != EntityVisualState.Idle &&
                (view.State != EntityVisualState.Walk || !view.Stride.Active)) return;
            float walk = view.IsMoving ? view.StateTime / view.StateDuration : -1;
            bool reverse = (view.Facing == EntityVisualFacing.West) != view.Body.flipX;
            var pose = WoundedPose.Select(view.Entity, step, walk, reverse);
            var tile = pose != WoundedPose.Posture.None
                ? (_woundArt ??= new WoundedPose()).Frame(view.Body.sprite, pose)
                : !view.IsMoving && WorkTerrain && AfflictionPose.ForLivingActor(view.Entity) == BodyAffliction.None
                    ? WorkTerrain.WildlifeFrame(view.Entity, view.Body.sprite, view.Body.flipX) : null;
            if (!tile) return;
            view.Body.sprite = tile.sprite;
            if (view.Lids) view.Lids.enabled = false;
        }
    }
}
