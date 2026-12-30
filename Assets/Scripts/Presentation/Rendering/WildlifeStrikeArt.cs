using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Only the exact living catalog body may borrow its attack cels. The older
    // eagle, portraits, body replacements and shared icon sheets stay independent.
    internal sealed class WildlifeStrikeArt : System.IDisposable
    {
        const int Size = 32, Columns = 10, Rows = 7;
        const string Path = "Sprites/Live16x24/WildlifeProfiles/wildlife_strikes";
        internal const int Flight = 6;
        readonly Tile[] cels = new Tile[Columns * Rows];
        readonly Texture2D sheet = Resources.Load<Texture2D>(Path);

        internal static int Row(string profile) => profile switch
        {
            "SkySari" => 0,
            "BrocchiniaSentinel" => 1,
            "SummitSinger" => 2,
            "MawToad" => 3,
            "MawToad-Marsh" => 4,
            "GlasspaneFrog" => 5,
            _ => -1
        };

        // Bake a row once, outside the combat callback. No texture reads or
        // transient material instances on a swing. The resource stays borrowed.
        internal void Prepare(int row)
        {
            if ((uint)row >= Rows || cels[row * Columns] || !sheet ||
                sheet.width != Columns * Size || sheet.height != Rows * Size) return;
            for (int i = 0; i < (row == Flight ? 6 : Columns); ++i)
            {
                var rect = new Rect(i * Size, sheet.height - (row + 1) * Size, Size, Size);
                var sprite = Sprite.Create(sheet, rect, new Vector2(.5f,.5f), 16, 0, SpriteMeshType.FullRect);
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                tile.flags = TileFlags.None;
                tile.colliderType = Tile.ColliderType.None;
                sprite.hideFlags = tile.hideFlags = HideFlags.HideAndDontSave;
                sprite.name = tile.name = "Wild strike " + row + " " + i;
                cels[row * Columns + i] = tile;
            }
            if (row == 0) Prepare(Flight);
        }

        internal Tile Frame(int row, int cel) => (uint)row < Rows && (uint)cel < Columns
            ? cels[row * Columns + cel] : null;

        public void Dispose()
        {
            foreach (var tile in cels)
            {
                if (!tile) continue;
                PeatWorksPalette.Release(tile.sprite);
                PeatWorksPalette.Release(tile);
            }
        }

        internal static string Profile(Entity owner, Sprite source)
        {
            string expected = owner?.BlueprintName switch
            {
                "SkySari" => "profile_sky_sari",
                "BrocchiniaSentinel" => "profile_brocchinia_sentinel",
                "SummitSinger" => "profile_summit_singer",
                "MawToad" => "profile_maw_toad",
                "GlasspaneFrog" => "profile_glasspane_frog",
                _ => null
            };
            if (expected == null || !source || !owner.HasTag("Creature") || owner.HasTag("Player") ||
                owner.HasTag("Corpse") || owner.HasTag("Item")) return null;
            var texture = source.texture;
            var rect = source.rect;
            if (source.pixelsPerUnit != 16 || source.pivot != rect.size * .5f) return null;
            if (owner.BlueprintName == "MawToad" && texture.name == "Peat Works relief" &&
                rect.width == 16 && rect.height == 24 && rect.x % 16 == 0 && rect.y % 24 == 0 &&
                PeatWorksPalette.LocalFrame(rect) == PeatWorksPalette.Toad) return "MawToad-Marsh";
            int height = owner.BlueprintName is "MawToad" or "GlasspaneFrog" ? 24 : 16;
            return texture.width == 16 && texture.height == height && texture.name == expected &&
                rect == new Rect(0, 0, 16, height) ? owner.BlueprintName : null;
        }
    }
}
