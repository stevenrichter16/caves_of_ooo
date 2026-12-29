using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        internal static bool Polished { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPreview() => Polished = false;

        // pack.cjs follows the existing frame numbers up to Frontier. The ten
        // rows of rain shoots are private to this atlas, after the static art.
        const int ArtWidth = W * 2, ArtHeight = H * 2, ArtColumns = 64;
        const int ShootRows = 10, Poses = 4, StaticFrames = 2396;
        const int ArtCount = StaticFrames + ShootRows * Poses;
        const int ArtRows = (ArtCount + ArtColumns - 1) / ArtColumns;
        Texture2D polishedSheet;
        Sprite[] polishedSprites;
        Tile[] polishedTiles;
        bool attemptedPolish;

        // Leave actors, the collectible rim, condition decals and the separate
        // frontier/retreat pages on their native frames.
        static bool PolishedFrame(int id) =>
            id < LowScales && id != Hood && id != Host && id != Merchant &&
            (id < Stains || id >= Shelf) &&
            !(id >= Pool && id < Film && (id - Pool) % 16 == 15);

        bool LoadPolish()
        {
            if (attemptedPolish) return polishedSheet;
            attemptedPolish = true;
            var atlas = Resources.Load<Texture2D>("Sprites/Live16x24/beating-polish");
            if (!atlas || atlas.width != ArtWidth * ArtColumns || atlas.height != ArtHeight * ArtRows
                || Frontier != StaticFrames) return false;
            polishedSheet = atlas;
            polishedSprites = new Sprite[ArtCount];
            polishedTiles = new Tile[StaticFrames + ShootRows];
            return true;
        }

        // Tracks and firelight previously identified the open flats by page.
        // The polished atlas combines several pages, so check the slot too.
        bool IsBaseGround(Sprite sprite)
        {
            if (sprite.texture == page) return true;
            if (!polishedSheet || sprite.texture != polishedSheet) return false;
            var rect = sprite.rect;
            int row = ArtRows - 1 - (int)rect.y / ArtHeight;
            return row * ArtColumns + (int)rect.x / ArtWidth < Track;
        }

        Sprite PolishedSprite(int id)
        {
            if (polishedSprites[id]) return polishedSprites[id];
            var rect = new Rect(id % ArtColumns * ArtWidth, (ArtRows - 1 - id / ArtColumns) * ArtHeight,
                ArtWidth, ArtHeight);
            var sprite = Sprite.Create(polishedSheet, rect, new Vector2(.5f, .5f), ArtWidth, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            sprite.name = "Beating polished " + id;
            return polishedSprites[id] = sprite;
        }

        Tile PolishedTile(int id)
        {
            if (polishedTiles[id]) return polishedTiles[id];
            int row = id - StaticFrames;
            int start = row < 0 ? id : StaticFrames + row * Poses;
            Tile tile;
            if (row >= 0)
            {
                var shoot = ScriptableObject.CreateInstance<SeasonalStandTile>();
                if (row < 8)
                {
                    shoot.speed = (row & 1) == 0 ? 5f : 4f;
                    shoot.breeze = System.Array.ConvertAll(new[] { 0, 0, 1, 1, 2, 3, 2, 0, 0 },
                        i => PolishedSprite(start + i));
                }
                tile = shoot;
            }
            else tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = PolishedSprite(start);
            tile.name = tile.sprite.name;
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            return polishedTiles[id] = tile;
        }

        void ReleasePolish()
        {
            if (polishedTiles != null) foreach (var tile in polishedTiles) Release(tile);
            if (polishedSprites != null) foreach (var sprite in polishedSprites) Release(sprite);
            // Resources owns the shared texture.
        }
    }
}
