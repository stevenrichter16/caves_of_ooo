using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Only the exact living catalog body may borrow its attack cels. The older
    // eagle, portraits, body replacements and shared icon sheets stay independent.
    internal sealed class WildlifeStrikeArt : System.IDisposable
    {
        const int Size = 32, Columns = 29, RiposteColumns = 20, ContactColumns = 14, ProfileColumns = 10;
        const string Folder = "Sprites/Live16x24/WildlifeProfiles/";
        internal const int Sari = 0, Sentinel = 1, Singer = 2, Maw = 3, MarshMaw = 4, Glass = 5, Flight = 6;
        internal const int Hound = 7, Steward = 8, Lantern = 9, Bat = 10, Spider = 11, Grove = 12;
        internal const int Viper = 13, FieldViper = 14, NightViper = 15, SariSnake = 16, FieldSnake = 17,
            Scorpion = 18, Magpie = 19, Reedfrog = 20, MarshReed = 21, NightReed = 22;
        internal const int Grazer = 23, FieldGrazer = 24, NightGrazer = 25, Stalker = 26,
            Gin = 27, MarshGin = 28, NightGin = 29, Warden = 30, Gecko = 31;
        const int Rows = Gecko + 1;
        readonly Tile[] cels = new Tile[Columns * Rows];
        Texture2D profiles, bites, ripostes, followThrough;
        LightRow grazing, swimming;

        internal static int Row(string profile) => profile switch
        {
            "SkySari" => Sari,
            "BrocchiniaSentinel" => Sentinel,
            "SummitSinger" => Singer,
            "MawToad" => Maw,
            "MawToad-Marsh" => MarshMaw,
            "GlasspaneFrog" => Glass,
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
                "ReedbackGrazer" => Grazer,
                "ReedbackGrazer-Field" => FieldGrazer,
                "ReedbackGrazer-Field-Night" => NightGrazer,
                "Furrowstalker" => Stalker,
                "GinFrog" => Gin,
                "GinFrog-Marsh" => MarshGin,
                "GinFrog-Marsh-Night" => NightGin,
                "Riverwarden" => Warden,
                "PrickleBrowGecko" => Gecko,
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
                FieldGrazer or NightGrazer => PeatWorksPalette.MatchesCell(tex, rect, PeatWorksPalette.Grazer),
                MarshGin or NightGin => PeatWorksPalette.MatchesCell(tex, rect, PeatWorksPalette.Gin),
                Scorpion => Native(80, 0),
                SariSnake or Magpie or Reedfrog or Grazer => Native(16, 0),
                _ => tex.width == 16 && tex.height == 16 && rect == new Rect(0, 0, 16, 16)
            };
            return exact ? row : -1;

            bool Native(int width, int x) => tex.width == width && tex.height == 24 &&
                rect == new Rect(x, 0, 16, 24);
        }

        // Bake a row once, outside the combat callback. The resource stays borrowed.
        internal void Prepare(int row)
        {
            if ((uint)row >= Rows) return;
            if (!cels[row * Columns]) Bake(row);
            if (row is not (FieldGrazer or NightGrazer or MarshGin or NightGin) ||
                !cels[row * Columns] || !followThrough.isReadable || followThrough.format != TextureFormat.RGBA32 ||
                PeatWorksRelief.LightStep(WorldClock.CurrentTick) is 0 or PeatWorksRelief.DuskSteps) return;
            if (row <= NightGrazer) grazing ??= new LightRow(FieldGrazer);
            else swimming ??= new LightRow(MarshGin);
        }

        void Bake(int row)
        {
            // Keep each atlas and its pitch together. Shorter rows leave
            // the extra cells null so they can never borrow from a neighbor.
            var (sheet, first, count, width) = row switch
            {
                <= Flight => (profiles ??= Resources.Load<Texture2D>(Folder + "wildlife_strikes"),
                    0, Hound, Columns),
                <= Grove => (bites ??= Resources.Load<Texture2D>(Folder + "wildlife_contacts"),
                    Hound, Viper - Hound, ContactColumns),
                <= NightReed => (ripostes ??= Resources.Load<Texture2D>(Folder + "wildlife_riposte"),
                    Viper, Grazer - Viper, RiposteColumns),
                _ => (followThrough ??= Resources.Load<Texture2D>(Folder + "wildlife_followthrough"),
                    Grazer, Rows - Grazer, Columns)
            };
            int line = row - first;
            if (!sheet || sheet.width != width * Size || sheet.height != count * Size) return;
            int frames = row is Flight or >= Lantern and <= Grove ? ProfileColumns : width;
            Slice(cels, row * Columns, sheet, row, line, frames);
            if (row == 0) Prepare(Flight);
        }

        static void Slice(Tile[] destination, int start, Texture2D sheet, int row, int line, int count)
        {
            for (int i = 0; i < count; ++i)
            {
                var rect = new Rect(i * Size, sheet.height - (line + 1) * Size, Size, Size);
                var sprite = Sprite.Create(sheet, rect, new Vector2(.5f,.5f), 16, 0, SpriteMeshType.FullRect);
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                tile.flags = TileFlags.None;
                tile.colliderType = Tile.ColliderType.None;
                sprite.hideFlags = tile.hideFlags = HideFlags.HideAndDontSave;
                sprite.name = tile.name = "Wild strike " + row + " " + i;
                destination[start + i] = tile;
            }
        }

        internal Tile Frame(int row, int cel) => (uint)row < Rows && (uint)cel < Columns
            ? cels[row * Columns + cel] : null;

        // A fixed palette switch during an attack would flash against the
        // gradually lit resting animal. Upload one small strip per active
        // species and light step, shared by all visible attackers.
        sealed class LightRow
        {
            internal readonly Texture2D Sheet = new(Columns * Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave, name = "Wildlife in half-light"
            };
            internal readonly Tile[] Tiles = new Tile[Columns];
            readonly int first;
            int lastStep;

            internal LightRow(int day)
            {
                first = (Gecko - day) * Columns * Size * Size;
                Slice(Tiles, 0, Sheet, day, 0, Columns);
            }

            internal Tile At(Texture2D original, int cel, int step)
            {
                if (lastStep == step) return Tiles[cel];
                const int end = PeatWorksRelief.DuskSteps;
                var src = original.GetPixelData<Color32>(0);
                var dst = Sheet.GetPixelData<Color32>(0);
                int weight = end - step;
                // Both costumes have identical coverage. Only the ink changes.
                for (int i = 0; i < dst.Length; ++i)
                {
                    var a = src[first + i];
                    var b = src[first + i - dst.Length];
                    dst[i] = a.a == 0 ? default : new Color32((byte)((a.r * weight + b.r * step) / end),
                        (byte)((a.g * weight + b.g * step) / end), (byte)((a.b * weight + b.b * step) / end), a.a);
                }
                uint version = Sheet.updateCount;
                Sheet.Apply(false, false);
                if (Sheet.updateCount == version) Sheet.IncrementUpdateCount();
                lastStep = step;
                return Tiles[cel];
            }
        }

        internal Tile PaintedFrame(int row, int cel)
        {
            var mixed = row switch
            {
                FieldGrazer or NightGrazer => grazing,
                MarshGin or NightGin => swimming,
                _ => null
            };
            if (mixed != null && (uint)cel < Columns)
            {
                int light = PeatWorksRelief.LightStep(WorldClock.CurrentTick);
                if (light is > 0 and < PeatWorksRelief.DuskSteps)
                    return mixed.At(followThrough, cel, light);
            }
            return Frame(row, cel);
        }

        internal bool IsContact(Tile tile)
        {
            if (!tile || !tile.sprite) return false;
            var texture = tile.sprite.texture;
            return texture && (texture == bites || texture == ripostes || texture == followThrough ||
                texture == grazing?.Sheet || texture == swimming?.Sheet);
        }

        public void Dispose()
        {
            Release(cels);
            Release(grazing?.Tiles);
            Release(swimming?.Tiles);
            PeatWorksPalette.Release(grazing?.Sheet);
            PeatWorksPalette.Release(swimming?.Sheet);
        }

        static void Release(Tile[] tiles)
        {
            if (tiles == null) return;
            foreach (var tile in tiles)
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
