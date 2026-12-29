using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // These studies override only Honey Bank. Index zero follows the
        // regular platform selector, including its native-size preview.
        static readonly (string label, string sheet)[] HoneyStyles =
        {
            ("Default", null),
            ("Woodcut", "woodcut"),
            ("Folklore", "folklore"),
            ("Pastoral", "pastoral"),
            ("Miniatures", "miniatures"),
            ("Fossil", "fossil"),
            ("Hybrid", "hybrid")
        };
        internal static int HoneySetting { get; private set; }
        internal static string HoneyLabel => HoneyStyles[HoneySetting].label;
        internal static void CycleHoneyStyle(int direction) =>
            HoneySetting = (HoneySetting + direction + HoneyStyles.Length) % HoneyStyles.Length;
        internal readonly int HoneyStyle = HoneySetting;
        HoneyBankGoods honey;

        // The four stair edges are permanent. The hive that originally
        // located the bank can be harvested, so never use it as a landmark.
        bool TryHoneyBank(UpperLevelLayout plan)
        {
            if (plan.Count != 54 || plan.StairCount != 4) return false;
            int west = -1, north = -1;
            foreach (var p in plan.Supports)
                if (plan.TryStair(p.Key.x, p.Key.y, out var foot) && foot.y > p.Key.y)
                {
                    west = p.Key.x - 5;
                    north = p.Key.y - 8;
                    break;
                }
            if (west < 0 || north < 0) return false;
            const string path = "Sprites/Live16x24/honey-bank-terraces";
            string study = HoneyStyles[HoneyStyle].sheet;
            bool native = study == null && Style == PlatformArtMode.Native;
            int ppu = native ? 16 : 32;
            int width = ppu, height = 3*ppu;
            float pivot = .25f;
            var atlas = study != null ? Resources.Load<Texture2D>(path + "-" + study)
                : native ? Resources.Load<Texture2D>(path + "-native") : null;
            if (!atlas || atlas.width != 18*width || atlas.height != 9*height)
            {
                // The original composition has extra space around each cell.
                width = 64;
                height = 128;
                pivot = 44f/height;
                ppu = 32;
                atlas = Resources.Load<Texture2D>(path);
                if (!atlas || atlas.width != 18*width || atlas.height != 9*height) return false;
            }
            foreach (var p in plan.Supports)
            {
                if ((uint)(p.Key.x-west-1) >= 16 || (uint)(p.Key.y-north) >= 9) return false;
                if (plan.TryStair(p.Key.x,p.Key.y,out var end) && end.y < p.Key.y) return false;
            }

            void Add(int x, int y)
            {
                var rect = new Rect((x-west)*width, (8-y+north)*height, width, height);
                var sprite = Sprite.Create(atlas, rect, new Vector2(.5f, pivot), ppu, 0, SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                var tile = Make(sprite);
                tiles.Add(tile);
                Floor.Add((x,y),tile);
            }

            foreach (var p in plan.Supports)
            {
                var (x,y) = p.Key;
                Add(x,y);
                if (plan.TryStair(x,y,out var foot) && foot.y == y) Add(foot.x,foot.y);
            }
            honey = new HoneyBankGoods();
            return true;
        }
    }

    // Upper objects and the original orchard on the lower path use the same
    // artwork. Only visible owners are passed in by the regular renderers.
    internal sealed class HoneyBankGoods : IDisposable
    {
        readonly Texture2D atlas = Resources.Load<Texture2D>("Sprites/Live16x24/honey-bank-harvest");
        readonly Tile[] frames = new Tile[10];

        internal Tile Resolve(Entity owner)
        {
            if (!atlas || atlas.width != 144 || atlas.height != 192 || owner == null
                || owner.GetPart<RenderPart>() is not { Visible:true }) return null;
            int index = owner.BlueprintName switch
            {
                "Beehive" when owner.GetPart<HarvestablePart>() is { Harvested:false } => 0,
                "WovenBasket" => Basket(owner.GetPart<ContainerPart>()),
                "BerryBush" when owner.GetPart<HarvestablePart>() is { } bush => bush.Harvested ? 4 : 3,
                "Honeycomb" => 5,
                "WickrushCandle" => owner.GetPart<TorchLightPart>()?.ControlledFlameActive == true ? 7 : 6,
                _ => -1
            };
            if (index < 0) return null;
            // Short growth on the path must fit between the hive and the
            // lookout. Keep the full orchard crowns up on the terraces.
            bool low = index is 3 or 4 && owner.SpatialZone?.GetEntityCell(owner)?.Level == WalkLevel.Ground;
            int slot = low ? index+5 : index;
            if (frames[slot]) return frames[slot];
            var rect = new Rect(index%3 * 48, (2-index/3)*64, 48, 64);
            float ppu = low ? 56 : index is 3 or 4 ? 36 : 32;
            float pivot = low ? 39 : index == 0 ? 27 : 31;
            var sprite = Sprite.Create(atlas, rect, new Vector2(.5f, pivot/64), ppu, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            tile.hideFlags = HideFlags.HideAndDontSave;
            return frames[slot] = tile;
        }

        static int Basket(ContainerPart basket)
        {
            if (basket == null) return -1;
            if (basket.Contents.Count == 0) return 1;
            foreach (var item in basket.Contents)
                if (item.BlueprintName != "Honeycomb") return -1; // ordinary stocked basket
            return 2;
        }

        public void Dispose()
        {
            static void Drop(Object obj)
            {
                if (Application.isPlaying) Object.Destroy(obj); else Object.DestroyImmediate(obj);
            }
            foreach (var tile in frames)
                if (tile) { Drop(tile.sprite); Drop(tile); }
        }
    }
}
