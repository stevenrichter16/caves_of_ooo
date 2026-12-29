using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // A session-local graphics choice. The world still selects the base tile,
        // including wind, damage, connection masks and current harvest state.
        internal static bool PolishedGrove { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetGroveStyle() => PolishedGrove = false;

        GroveArt groveArt;

        internal Tile GroveTile(int index, int step)
        {
            var original = Get(index);
            if (!PolishedGrove) return original;
            groveArt ??= new GroveArt();
            return groveArt.Resolve(index, original, step);
        }

        internal Tile GroveOrchard(SeasonalStandTile original, int stage, int step)
        {
            if (!PolishedGrove || stage < 1 || stage > 7 || original.breeze?.Length != 3) return original;
            groveArt ??= new GroveArt();
            return groveArt.Orchard(original, stage, step);
        }

        internal Tile GroveFloor(int frame, int x, int y, int step)
        {
            if (!PolishedGrove || frame < Blanket || frame >= Fern) return GroveTile(frame, step);
            groveArt ??= new GroveArt();
            int surface = (frame-Blanket)/CarpetVariants;
            return groveArt.Clearing(Get(frame), surface, x, y, step);
        }

        sealed class GroveArt : IDisposable
        {
            const int SizeX = 32, SizeY = 48, Across = 32, Rows = 29;
            const int Starapple = 757, Carpet = Starapple + 7*3, Frames = Carpet+3*8*6;
            readonly Texture2D source, sheet;
            readonly Color32[] colors;
            readonly Sprite[] sprites = new Sprite[Frames];
            readonly Tile[] variants = new Tile[Frames];
            readonly int[] slots = new int[Count];
            int light = -1;

            internal GroveArt()
            {
                source = Resources.Load<Texture2D>("Sprites/Live16x24/grovelands-polish");
                if (!source || !source.isReadable || source.format != TextureFormat.RGBA32 ||
                    source.width != Across*SizeX || source.height != Rows*SizeY) return;

                // In pack.cjs order. Recording the runtime frame ranges keeps the
                // preview independent of unrelated changes to the base atlas.
                Array.Fill(slots, -1);
                int next = 0;
                void Include(int start, int end)
                {
                    for (int i=start; i<end; i++) slots[i] = next++;
                }
                Include(Woodland, WoodlandEnd);
                Include(FieldEnd, ProfileEnd);
                Include(Duff, Sway+32);
                Include(Briar, StrandEnd);
                Include(BloomCup, WallPlantEnd);
                Include(ChoirLog, ChoirLog+1);
                if (next != Starapple) return;

                colors = new Color32[source.width*source.height];
                sheet = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
                {
                    name = "Grovelands polish", filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
                };
            }

            void Light(int step)
            {
                if (light == step) return;
                light = step;
                var pixels = source.GetPixelData<Color32>(0);
                // Cool the moss and leave some reflected blue in deep bark at dusk.
                const int end = PeatWorksRelief.DuskSteps;
                for (int i=0; i<colors.Length; i++)
                {
                    var p = pixels[i];
                    if (p.a != 0 && step > 0)
                    {
                        p.r = (byte)(p.r*(100*end-51*step)/(100*end));
                        p.g = (byte)(p.g*(100*end-31*step)/(100*end));
                        p.b = (byte)((p.b*(100*end-17*step)+1100*step)/(100*end));
                    }
                    colors[i] = p;
                }
                sheet.SetPixels32(colors);
                sheet.Apply(false, false);
            }

            Sprite Picture(int slot)
            {
                if (sprites[slot]) return sprites[slot];
                var rect = new Rect(slot%Across*SizeX, (Rows-1-slot/Across)*SizeY, SizeX, SizeY);
                var frame = Sprite.Create(sheet, rect, new Vector2(.5f,.5f), SizeX, 0, SpriteMeshType.FullRect);
                frame.hideFlags = HideFlags.HideAndDontSave;
                frame.name = "Grovelands " + slot;
                return sprites[slot] = frame;
            }

            internal Tile Resolve(int index, Tile original, int step)
            {
                if (!sheet || slots[index] < 0) return original;
                return Make(slots[index], original, step, false);
            }

            internal Tile Clearing(Tile original, int surface, int x, int y, int step)
            {
                if (!sheet) return original;
                int offset = surface*48 + y%6*8 + x%8;
                return Make(Carpet+offset, original, step, false);
            }

            internal Tile Orchard(SeasonalStandTile original, int stage, int step)
            {
                if (!sheet) return original;
                return Make(Starapple+(stage-1)*3, original, step, true);
            }

            Tile Make(int slot, Tile original, int step, bool orchard)
            {
                Light(Mathf.Clamp(step, 0, PeatWorksRelief.DuskSteps));
                if (variants[slot]) return variants[slot];

                Tile tile;
                if (original is SeasonalStandTile motion && motion.breeze != null)
                {
                    var poses = new Sprite[motion.breeze.Length];
                    for (int i=0; i<poses.Length; i++)
                    {
                        int pose = orchard ? slot+i : slots[LocalFrame(motion.breeze[i].rect)];
                        if (pose < 0) return original;
                        poses[i] = Picture(pose);
                    }
                    var animated = ScriptableObject.CreateInstance<SeasonalStandTile>();
                    animated.breeze = poses;
                    animated.speed = motion.speed;
                    animated.once = motion.once;
                    tile = animated;
                }
                else tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = Picture(orchard ? slot+2 : slot);
                tile.name = tile.sprite.name;
                tile.hideFlags = HideFlags.HideAndDontSave;
                tile.flags = original.flags;
                tile.colliderType = original.colliderType;
                return variants[slot] = tile;
            }

            public void Dispose()
            {
                foreach (var tile in variants) Release(tile);
                foreach (var frame in sprites) Release(frame);
                Release(sheet);
            }
        }
    }
}
