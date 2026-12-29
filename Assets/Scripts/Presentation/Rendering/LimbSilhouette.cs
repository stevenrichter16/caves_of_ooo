using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // A severed arm includes its hand. The humanoid Feet slot is a pair,
    // while animals have independent fore, middle and hind hit locations.
    [System.Flags]
    internal enum LimbRegion
    {
        None = 0, Head = 1, LeftArm = 2, RightArm = 4, LeftHand = 8, RightHand = 16,
        LeftFoot = 32, RightFoot = 64, Feet = LeftFoot | RightFoot,
        LeftWing = 128, RightWing = 256, Tail = 512, Tendril = 1024,
        ForeLeft = 2048, ForeRight = 4096, MidLeft = 8192, MidRight = 16384,
        HindLeft = 32768, HindRight = 65536
    }

    internal sealed class LimbSilhouette : System.IDisposable
    {
        internal static LimbRegion Region(BodyPart part)
        {
            int side = part.GetLaterality();
            bool left = (side & Laterality.LEFT) != 0;
            return part.Type switch
            {
                "Head" => LimbRegion.Head,
                "Arm" => left ? LimbRegion.LeftArm : LimbRegion.RightArm,
                "Hand" => left ? LimbRegion.LeftHand : LimbRegion.RightHand,
                "Feet" when (side & Laterality.FORE) != 0 => left ? LimbRegion.ForeLeft : LimbRegion.ForeRight,
                "Feet" when (side & Laterality.MID) != 0 => left ? LimbRegion.MidLeft : LimbRegion.MidRight,
                "Feet" when (side & Laterality.HIND) != 0 => left ? LimbRegion.HindLeft : LimbRegion.HindRight,
                "Feet" when left => LimbRegion.LeftFoot,
                "Feet" when (side & Laterality.RIGHT) != 0 => LimbRegion.RightFoot,
                "Feet" => LimbRegion.Feet,
                "Wing" => left ? LimbRegion.LeftWing : LimbRegion.RightWing,
                "Tail" => LimbRegion.Tail,
                "Tendril" => LimbRegion.Tendril,
                _ => LimbRegion.None
            };
        }

        internal static LimbRegion Missing(Entity entity)
        {
            var missing = entity?.GetPart<Body>()?.DismemberedParts;
            LimbRegion loss = 0;
            if (missing != null)
                for (int i = 0; i < missing.Count; i++)
                    if (missing[i].Part is { } part && part.IsSeverable()) loss |= Region(part);
            return loss;
        }

        // Normalise the painted rows, including short 16x16 creatures. Work
        // in atlas coordinates so a west-facing sprite mirrors the cut too.
        internal static bool Removed(LimbRegion loss, int x, int y, int foot, int crown)
        {
            if (loss == 0) return false;
            int h = (y - foot) * 21 / Mathf.Max(1, crown - foot);
            bool left = x >= 8;
            int width = left ? x - 8 : 7 - x;
            if (h >= 14 && (loss & LimbRegion.Head) != 0) return true;
            if (h <= 4)
            {
                if ((loss & (left ? LimbRegion.LeftFoot : LimbRegion.RightFoot)) != 0) return true;
                var leg = x < 6 ? (x < 4 ? LimbRegion.HindRight : LimbRegion.HindLeft)
                    : x < 10 ? (x < 8 ? LimbRegion.MidRight : LimbRegion.MidLeft)
                    : x < 12 ? LimbRegion.ForeRight : LimbRegion.ForeLeft;
                if ((loss & leg) != 0) return true;
            }
            if (width >= 4 && h >= 6 && h <= 13)
            {
                if ((loss & (left ? LimbRegion.LeftArm : LimbRegion.RightArm)) != 0) return true;
                if (h <= 9 && (loss & (left ? LimbRegion.LeftHand : LimbRegion.RightHand)) != 0) return true;
            }
            if (width >= 3 && h >= 8 && h <= 16 &&
                (loss & (left ? LimbRegion.LeftWing : LimbRegion.RightWing)) != 0) return true;
            if (x < 3 && h >= 5 && h < 16 && (loss & LimbRegion.Tail) != 0) return true;
            return (loss & LimbRegion.Tendril) != 0 && x >= 11 && h >= 10;
        }

        // Store visual variants per source frame and cut, never per actor.
        // Regeneration simply selects the original frame on the next paint.
        private readonly Dictionary<(Sprite, LimbRegion), Tile> frames = new();
        private readonly BodySample sampler = new();

        internal Tile Cut(Sprite original, LimbRegion loss)
        {
            if (!original || loss == 0) return null;
            if (frames.TryGetValue((original, loss), out var cached)) return cached;
            if (!sampler.Read(original)) return null;
            int width = sampler.Width, height = sampler.Height;
            var pixels = new Color32[width * height];
            int drop = (loss & LimbRegion.Feet) == LimbRegion.Feet
                ? (5 * (sampler.Crown - sampler.Foot) + 20) / 21 : 0;
            for (int y = drop; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int column = (2 * x + 1) * 8 / width;
                if (Removed(loss, column, y, sampler.Foot, sampler.Crown)) continue;
                pixels[(y - drop) * width + x] = sampler.Pixel(x, y);
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave, name = "Injured silhouette"
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.colliderType = Tile.ColliderType.None;
            tile.sprite = Sprite.Create(texture, new Rect(0, 0, width, height),
                sampler.Pivot / new Vector2(width, height), 16, 0, SpriteMeshType.FullRect);
            BodySample.SetLandmarks(tile.sprite, sampler.Hip, sampler.Shoulder);
            tile.sprite.hideFlags = HideFlags.HideAndDontSave;
            return frames[(original, loss)] = tile;
        }

        public void Dispose()
        {
            sampler.Dispose();
            foreach (var tile in frames.Values)
            {
                Destroy(tile.sprite.texture);
                Destroy(tile.sprite);
                Destroy(tile);
            }
            frames.Clear();
        }

        static void Destroy(Object obj)
        {
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
