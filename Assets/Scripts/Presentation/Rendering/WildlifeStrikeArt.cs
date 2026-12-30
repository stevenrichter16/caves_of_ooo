using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Only the exact living catalog body may borrow its attack cels. The older
    // eagle, portraits, body replacements and shared icon sheets stay independent.
    internal sealed class WildlifeStrikeArt : System.IDisposable
    {
        const int Size = 32, Columns = 20, ContactColumns = 14, ProfileColumns = 10;
        const string Folder = "Sprites/Live16x24/WildlifeProfiles/";
        internal const int Flight = 6;
        internal const int Hound = 7, Steward = 8, Lantern = 9, Bat = 10, Spider = 11, Grove = 12;
        internal const int Viper = 13, FieldViper = 14, NightViper = 15, SariSnake = 16, FieldSnake = 17,
            Scorpion = 18, Magpie = 19, Reedfrog = 20, MarshReed = 21, NightReed = 22;
        const int Rows = NightReed + 1;
        readonly Tile[] cels = new Tile[Columns * Rows];
        Texture2D profiles, bites, ripostes;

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

        // Attack-only drawings never opt a resting or idling body into
        // Watch.Face. First require the live idle owner's catalog match.
        internal static int AttackRow(string profile, Sprite source)
        {
            int row = Row(profile);
            if (row >= 0 || profile == null || !source) return row;
            row = profile switch
            {
                "BrittleHound" => Hound,
                "SimaSteward" => Steward,
                "GroveLanternMoth" => Lantern,
                "CaveBat" => Bat,
                "GiantSpider" => Spider,
                "GroveLanternMoth-Grove" => Grove,
                "Viper" => Viper,
                "Viper-Field" => FieldViper,
                "Viper-Field-Night" => NightViper,
                "SariSnake" => SariSnake,
                "SariSnake-Field" => FieldSnake,
                "Scorpion" => Scorpion,
                "Magpie" => Magpie,
                "Reedfrog" => Reedfrog,
                "Reedfrog-Marsh" => MarshReed,
                "Reedfrog-Marsh-Night" => NightReed,
                _ => -1
            };
            if (row < 0) return -1;
            var rect = source.rect;
            var tex = source.texture;
            if (source.pixelsPerUnit != 16 || source.pivot != rect.size * .5f) return -1;
            // Only the hovering row belongs to this owner's normal catalog
            // tile. Genuine fruit visits borrow other rows until the sip ends.
            bool exact = row switch
            {
                Grove => tex.width == 192 && tex.height == 216 && rect == new Rect(176, 96, 16, 24),
                Viper => Native(144, 96),
                FieldViper or NightViper => PeatWorksPalette.MatchesCell(tex, rect, PeatWorksPalette.Adder),
                FieldSnake => PeatWorksPalette.MatchesCell(tex, rect, PeatWorksPalette.Snake),
                MarshReed or NightReed => PeatWorksPalette.MatchesCell(tex, rect, PeatWorksPalette.ReedFrog),
                Scorpion => Native(80, 0),
                SariSnake or Magpie or Reedfrog => Native(16, 0),
                _ => tex.width == 16 && tex.height == 16 && rect == new Rect(0, 0, 16, 16)
            };
            return exact ? row : -1;

            bool Native(int width, int x) => tex.width == width && tex.height == 24 &&
                rect == new Rect(x, 0, 16, 24);
        }

        // Bake a row once, outside the combat callback. No texture reads or
        // transient material instances on a swing. The resource stays borrowed.
        internal void Prepare(int row)
        {
            if ((uint)row >= Rows || cels[row * Columns]) return;
            var sheet = row switch
            {
                <= Flight => profiles ??= Resources.Load<Texture2D>(Folder + "wildlife_strikes"),
                <= Grove => bites ??= Resources.Load<Texture2D>(Folder + "wildlife_contacts"),
                _ => ripostes ??= Resources.Load<Texture2D>(Folder + "wildlife_riposte")
            };
            int count = row <= Flight ? Flight + 1 : row <= Grove ? Viper - Hound : Rows - Viper;
            int width = row <= Flight ? ProfileColumns : row <= Grove ? ContactColumns : Columns;
            int line = row <= Flight ? row : row <= Grove ? row - Hound : row - Viper;
            if (!sheet || sheet.width != width * Size || sheet.height != count * Size) return;
            int frames = row switch { Flight => 6, Hound or Steward or >= Viper => width, _ => ProfileColumns };
            for (int i = 0; i < frames; ++i)
            {
                var rect = new Rect(i * Size, sheet.height - (line + 1) * Size, Size, Size);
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

        internal bool IsContact(Tile tile)
        {
            if (!tile || !tile.sprite) return false;
            var texture = tile.sprite.texture;
            return texture && (texture == bites || texture == ripostes);
        }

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
