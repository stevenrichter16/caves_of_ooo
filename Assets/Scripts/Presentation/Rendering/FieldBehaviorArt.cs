using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // Idle drawings are presentation only. Use the existing 12 Hz body clock.
    // A full repaint may replace the tile every turn, so keep the performance
    // with its observer, without retaining the creature after it leaves.
    internal sealed class FieldBehaviorArt : System.IDisposable
    {
        internal const int Frames = 36, Count = 10;
        const int Columns = 18, Size = 32;
        readonly Dictionary<string, Tile[]> sheets = new();
        ConditionalWeakTable<Entity, Watch> watches = new();

        internal sealed class Watch
        {
            // Basking, the bird, tail flick, weeds, hatchling and lily.
            static readonly int[] Bank = { 0, 3, 4, 5, 7, 9 };
            readonly int seed;
            bool onBank;
            int last, start, played, study;
            Cell at;

            internal Watch(Entity owner) => seed = FormationSelector.StableIndex(owner.ID, 65521);
            internal void Break() => at = null;

            internal int Sample(Cell cell, int step, int selection, bool dry)
            {
                // Re-enter on a resting frame after travel, a threat or lost sight.
                if (cell != at || step < last || step - last > 12 || selection != study || dry != onBank)
                {
                    at = cell;
                    onBank = dry;
                    study = selection;
                    start = study > 0 ? step : step + 25 + seed % 51;
                }
                last = step;
                int age = step - start;
                if (study > 0)
                    return study <= Count ? (study-1)*Frames + age%Frames : age%(Count*Frames);
                if (age < 0) return -1;
                if (age >= Frames)
                {
                    played++;
                    start = step + 54 + (seed + played*37) % 84;
                    return -1;
                }
                if (onBank) return Bank[(seed/51 + played*5) % Bank.Length]*Frames + age;
                // A stride coprime to ten visits all ten before repeating.
                int stride = (seed & 1) == 0 ? 3 : 7;
                return ((seed/51 + played*stride) % Count)*Frames + age;
            }
        }

        internal Watch Observe(Entity owner) => watches.GetValue(owner, CreateWatch);
        static Watch CreateWatch(Entity owner) => new(owner);
        internal void Clear() => watches = new();

        // Only borrow a sheet for the exact body it was drawn around.
        // A glyph, a damaged silhouette or another costume keeps its own art.
        internal static string Sheet(Entity owner, Sprite source)
        {
            string name = owner?.BlueprintName switch
            {
                "ReedbackGrazer" => "reedback-grazer",
                "Furrowstalker" => "furrowstalker",
                "GinFrog" => "gin_frog",
                "Riverwarden" => "riverwarden",
                "PrickleBrowGecko" => "pricklebrow_gecko",
                "BrittleHound" => "brittle_hound",
                "SimaSteward" => "sima_steward",
                "GroveLanternMoth" => "grove_lantern_moth",
                "CaveBat" => "cave_bat",
                "GiantSpider" => "giant_spider",
                _ => null
            };
            if (name == null || !source || !owner.HasTag("Creature") || owner.HasTag("Player") ||
                owner.HasTag("Corpse") || owner.HasTag("Item")) return null;
            var rect = source.rect;
            if (source.texture.name == name && rect.width == 16 &&
                rect.height == (name == "reedback-grazer" ? 24 : 16)) return owner.BlueprintName;
            // The other eight rows are reserved for genuine fruit visits.
            if (name == "grove_lantern_moth" && source.texture.name == "Lantern-moth wings" && rect.y == 96)
                return "GroveLanternMoth-Grove";
            if (source.texture.name != "Peat Works relief") return null;
            int frame = PeatWorksPalette.LocalFrame(rect);
            bool night = PeatWorksRelief.LightStep(WorldClock.CurrentTick) >= PeatWorksRelief.DuskSteps/2;
            if (name == "reedback-grazer" && frame == PeatWorksPalette.Grazer)
                return night ? "ReedbackGrazer-Field-Night" : "ReedbackGrazer-Field";
            if (name == "gin_frog" && frame == PeatWorksPalette.Gin)
                return night ? "GinFrog-Marsh-Night" : "GinFrog-Marsh";
            return null;
        }

        // Match the margin and the pivot in world units. Both resolutions
        // use the same clock, so switching never restarts the performance.
        internal Tile Pose(string sheet, int index, bool detailed = false)
        {
            if (detailed)
            {
                var study = sheet switch
                {
                    "GinFrog" or "GinFrog-Marsh" or "GinFrog-Marsh-Night" => "Detail/GinFrog",
                    "ReedbackGrazer" or "ReedbackGrazer-Field" or "ReedbackGrazer-Field-Night" => "Detail/ReedbackGrazer",
                    _ => null
                };
                if (study != null)
                {
                    // Hold the new resting artwork during the quiet intervals.
                    var high = Slice(study, Mathf.Max(0, index), 3);
                    if (high) return high;
                }
            }
            return Slice(sheet, index, 1);
        }

        Tile Slice(string sheet, int index, int density)
        {
            if (index < 0) return null;
            int side = Size * density;
            if (!sheets.TryGetValue(sheet, out var poses))
            {
                var texture = Resources.Load<Texture2D>("Sprites/Live16x24/Wildlife/" + sheet);
                if (!texture || texture.width != Columns*side || texture.height != Frames*Count/Columns*side)
                {
                    sheets.Add(sheet, null);
                    return null;
                }
                poses = new Tile[Frames*Count];
                sheets.Add(sheet, poses);
                textures.Add(sheet, texture);
            }
            if (poses == null || poses[index]) return poses?[index];
            var atlas = textures[sheet];
            var rect = new Rect(index%Columns*side, atlas.height-(index/Columns+1)*side, side, side);
            var sprite = Sprite.Create(atlas, rect, new Vector2(.5f,.5f), 16*density, 0, SpriteMeshType.FullRect);
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            sprite.hideFlags = tile.hideFlags = HideFlags.HideAndDontSave;
            sprite.name = tile.name = "Study " + sheet + " " + index;
            return poses[index] = tile;
        }

        readonly Dictionary<string, Texture2D> textures = new();
        public void Dispose()
        {
            foreach (var poses in sheets.Values)
                if (poses != null)
                    foreach (var tile in poses)
                        if (tile)
                        {
                            if (Application.isPlaying) { Object.Destroy(tile.sprite); Object.Destroy(tile); }
                            else { Object.DestroyImmediate(tile.sprite); Object.DestroyImmediate(tile); }
                        }
            sheets.Clear();
            textures.Clear();
        }
    }
}
