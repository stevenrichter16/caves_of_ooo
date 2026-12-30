using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Idle drawings are presentation only. Use the existing 12 Hz body clock.
    // A full repaint may replace the tile every turn, so keep the performance
    // with its observer, without retaining the creature after it leaves.
    internal sealed class FieldBehaviorArt : System.IDisposable
    {
        internal const int Frames = 36, Count = 10;
        // Texture names also key blink and idle registration. A different
        // folder alone cannot distinguish a shared and an articulated body.
        internal const string BodyPrefix = "Sprites/Live16x24/Wildlife/Bodies/wild_";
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
            int stagedAt, closeRow, openPhase, settleUntil, releaseLead;
            Cell at;

            internal Watch(Entity owner) => seed = FormationSelector.StableIndex(owner.ID, 65521);
            internal void Break() => at = null;

            // Keep a screen side, not a texture flip. In particular the field
            // and common grazer drawings have their noses at opposite ends.
            // A vertical step or strike retains the last visible profile.
            int profile;
            internal bool Mirrored { get; private set; }
            internal bool HasProfile => profile != 0;
            internal bool West => profile < 0;

            internal bool Face(string sheet, EntityVisualFacing direction)
            {
                int authored = sheet switch
                {
                    "ReedbackGrazer" or "Riverwarden" => -1,
                    GrazerDay or GrazerNight or "Furrowstalker" or "PrickleBrowGecko" => 1,
                    _ => 0
                };
                if (authored == 0)
                {
                    profile = 0;
                    return Mirrored = false;
                }
                int next = direction switch
                {
                    EntityVisualFacing.West => -1,
                    EntityVisualFacing.East => 1,
                    _ => profile == 0 ? authored : profile
                };
                if (profile != 0 && profile != next) Break();
                profile = next;
                return Mirrored = profile != authored;
            }

            internal int Sample(Cell cell, int step, int selection, bool dry)
            {
                // Re-enter on a resting frame after travel, a threat or lost sight.
                if (cell != at || step < last || step - last > 12 || selection != study || dry != onBank)
                {
                    at = cell;
                    stagedAt = int.MinValue;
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

            // A visible neighbor a step from the action can walk into it
            // during a leap or a visit. Choose the shorter version early
            // and stay with that choice for the rest of the gesture.
            internal int CloseRow(string sheet, ref int index)
            {
                if (index < 0) return -1;
                int phase = index % Frames;
                int first = last - phase;
                bool opening = first != stagedAt;
                if (opening)
                {
                    stagedAt = first;
                    closeRow = openPhase = -1;
                    settleUntil = releaseLead = 0;
                }
                if (closeRow < 0)
                {
                    // Strip order in Wildlife/close.py. The stalk also drives
                    // its tail back across the opposite boundary.
                    bool anticipate = opening || phase <= 4;
                    // Choose the short reach before the first moving pose. A
                    // late sighting off the row need not interrupt an open hunt.
                    bool FromNextRow(int side) => (opening || phase == 0) && PlayerCanApproach(side);
                    bool ReachBusy(int side) => Busy(side, anticipate) || FromNextRow(side);
                    closeRow = (sheet, index / Frames) switch
                    {
                        ("Furrowstalker", 2) when ReachBusy(1) => 0,
                        ("PrickleBrowGecko", 3) when ReachBusy(-1) => 1,
                        ("PrickleBrowGecko", 4) when ReachBusy(1) || ReachBusy(-1) => 2,
                        ("Riverwarden", 2) when ReachBusy(-1) => 3,
                        ("ReedbackGrazer", 0) when ReachBusy(-1) => Herd,
                        (GrazerDay or GrazerNight, 0) when ReachBusy(1) => Herd,
                        ("ReedbackGrazer", 8) when Busy(-1, anticipate) => Herd,
                        (GrazerDay or GrazerNight, 8) when Busy(1, anticipate) => Herd,
                        _ => -1
                    };
                    // A cell repaint can fall within the same body step.
                    // Finish a swallow only if the catch was already drawn.
                    // Once a fish has leapt, never replay it beneath the jaw.
                    if (closeRow < 0)
                        openPhase = phase;
                    else if (closeRow == Herd && index < Frames && openPhase > 0 && phase < 20)
                    {
                        // A standing stem cannot move to the other hoof.
                        // Before the bite, abandon the reach. After the bite,
                        // pull free now and finish chewing at the usual rate.
                        releaseLead = (openPhase < 7 ? Frames - 1 : 20) - phase;
                    }
                    else if (!opening)
                        settleUntil = closeRow switch
                        {
                            0 when phase >= 21 => 30,
                            // Once the gnat appeared in open air, let the
                            // interruption end the lure. Moving it to the
                            // short arc would put it under the visitor.
                            1 when openPhase >= 2 => Frames,
                            2 when openPhase >= 17 => 27,
                            2 when phase >= 16 => Frames,
                            3 when openPhase >= 16 => 20,
                            3 when openPhase >= 6 => Frames,
                            _ => 0
                        };
                }
                if (releaseLead > 0)
                    index = System.Math.Min(Frames-1, index + releaseLead);
                else if (phase < settleUntil)
                {
                    // Landing, lifted chin or a quiet stance.
                    int hold = closeRow == 0 ? 30 : settleUntil == 20 ? 20 : Frames - 1;
                    index += hold - phase;
                }
                return closeRow;
            }

            bool Busy(int side, bool anticipate) => Occupied(side) || (anticipate && Occupied(2 * side));

            bool PlayerCanApproach(int side)
            {
                var zone = at.ParentZone;
                int x = at.X + (Mirrored ? -side : side);
                var landing = zone.GetCell(x, at.Y);
                if (landing is not { IsVisible: true, Explored: true, Level: WalkLevel.Ground }) return false;
                // One vertical and two diagonal starts above and below the landing.
                for (int dy = -1; dy <= 1; dy += 2)
                for (int dx = -1; dx <= 1; ++dx)
                {
                    var from = zone.GetCell(x + dx, at.Y + dy);
                    if (from is not { IsVisible: true, Explored: true, Level: WalkLevel.Ground }) continue;
                    var player = from.GetTopVisibleObject();
                    if (player?.HasTag("Player") == true && zone.GetEntityCell(player) == from &&
                        zone.StepDestination(from, x, at.Y) == landing &&
                        zone.CanPlaceFootprintForView(player, x, at.Y, observedOnly: true)) return true;
                }
                return false;
            }

            bool Occupied(int side)
            {
                var cell = at.ParentZone.GetCell(at.X + (Mirrored ? -side : side), at.Y);
                if (cell is not { IsVisible: true, Explored: true, Level: WalkLevel.Ground }) return false;
                var other = cell.GetTopVisibleObject();
                return other != null && (other.HasTag("Creature") || other.HasTag("Player"));
            }
        }

        internal Watch Observe(Entity owner) => watches.GetValue(owner, CreateWatch);
        internal void Interrupt(Entity owner)
        {
            if (watches.TryGetValue(owner, out var watch)) watch.Break();
        }
        static Watch CreateWatch(Entity owner) => new(owner);
        internal void Clear() => watches = new();

        // Only borrow a sheet for the exact body it was drawn around.
        // A glyph, a damaged silhouette or another costume keeps its own art.
        internal static string Sheet(Entity owner, Sprite source)
        {
            string name = owner?.BlueprintName switch
            {
                "ReedbackGrazer" => "reedback-grazer",
                "Furrowstalker" => "wild_furrowstalker",
                "GinFrog" => "wild_gin_frog",
                "Riverwarden" => "wild_riverwarden",
                "PrickleBrowGecko" => "wild_pricklebrow_gecko",
                "BrittleHound" => "wild_brittle_hound",
                "SimaSteward" => "wild_sima_steward",
                "GroveLanternMoth" => "grove_lantern_moth",
                "CaveBat" => "wild_cave_bat",
                "GiantSpider" => "wild_giant_spider",
                "Viper" => "north-works",
                "Magpie" => "wild_magpie",
                "SariSnake" => "wild_sari_snake",
                "Scorpion" => "wild_scorpion",
                "Reedfrog" => "reedfrog",
                _ => null
            };
            if (name == null || !source || !owner.HasTag("Creature") || owner.HasTag("Player") ||
                owner.HasTag("Corpse") || owner.HasTag("Item")) return null;
            var rect = source.rect;
            var texture = source.texture;
            string atlas = texture.name;
            if (atlas == name)
            {
                // North Works also carries unrelated residents. The scorpion's
                // other four standing frames belong to its existing tail loop.
                bool Native(int width, int x) => texture.width == width && texture.height == 24 &&
                    rect == new Rect(x, 0, 16, 24);
                bool matches = name switch
                {
                    "north-works" => Native(144, 96),
                    "wild_scorpion" => Native(80, 0),
                    "reedfrog" or "wild_sari_snake" or "wild_magpie" => Native(16, 0),
                    _ => rect.width == 16 && rect.height == (name == "reedback-grazer" ? 24 : 16)
                };
                return matches ? owner.BlueprintName : null;
            }
            // The other eight rows are reserved for genuine fruit visits.
            if (name == "grove_lantern_moth" && atlas == "Lantern-moth wings" && rect.y == 96)
                return "GroveLanternMoth-Grove";
            if (atlas != "Peat Works relief" || rect.width != 16 || rect.height != 24 ||
                rect.x % 16 != 0 || rect.y % 24 != 0) return null;
            int frame = PeatWorksPalette.LocalFrame(rect);
            bool night = PeatWorksRelief.LightStep(WorldClock.CurrentTick) >= PeatWorksRelief.DuskSteps/2;
            if (name == "reedback-grazer" && frame == PeatWorksPalette.Grazer)
                return night ? GrazerNight : GrazerDay;
            if (name == "wild_gin_frog" && frame == PeatWorksPalette.Gin)
                return night ? GinNight : GinDay;
            if (owner.BlueprintName == "Viper" && frame == PeatWorksPalette.Adder)
                return night ? AdderNight : AdderDay;
            if (name == "reedfrog" && frame == PeatWorksPalette.ReedFrog)
                return night ? ReedNight : ReedDay;
            if (name == "wild_sari_snake" && frame == PeatWorksPalette.Snake)
                return "SariSnake-Field";
            return null;
        }

        const string GrazerDay = "ReedbackGrazer-Field", GinDay = "GinFrog-Marsh";
        const string GrazerNight = GrazerDay + "-Night", GinNight = GinDay + "-Night";
        const string AdderDay = "Viper-Field", AdderNight = AdderDay + "-Night";
        const string ReedDay = "Reedfrog-Marsh", ReedNight = ReedDay + "-Night";
        const string HerdCommon = "Context/ReedbackGrazer-Herd";
        const string HerdDay = "Context/" + GrazerDay + "-Herd", HerdNight = "Context/" + GrazerNight + "-Herd";
        const int HerdActions = 2;
        Twilight grazer, gin, herd, adder, reed;
        bool collecting;

        // A simultaneous group of idles may request all ten gestures in one
        // update. Mix only the requested rows, then upload each texture once.
        // Isolated repaints outside this pass continue to submit immediately.
        internal void BeginStep() => collecting = true;
        internal void FinishStep()
        {
            collecting = false;
            grazer?.Upload();
            herd?.Upload();
            gin?.Upload();
            adder?.Upload();
            reed?.Upload();
        }

        static Texture2D Load(string sheet, int count = Count)
        {
            var texture = Resources.Load<Texture2D>("Sprites/Live16x24/Wildlife/" + sheet);
            return texture && texture.width == Columns*Size && texture.height == Frames*count/Columns*Size
                ? texture : null;
        }

        // Only load the short strips when two visible bodies actually
        // share the reach of a lure or hunt. Keep the original pose IDs.
        const int CloseCount = 4;
        internal const int Herd = CloseCount;
        Texture2D closeAtlas;
        Tile[] closePoses;

        internal Tile Pose(string sheet, int index, int light = 0, int closeRow = -1)
        {
            if (index < 0) return null;
            if (closeRow == Herd)
            {
                // The crowded grazer still needs both field light endpoints.
                // Compact rows are Clover Tug, then the adult half of Nose to Nose.
                string path = sheet switch
                {
                    GrazerDay => HerdDay,
                    GrazerNight => HerdNight,
                    _ => HerdCommon
                };
                int offset = index < Frames ? index : Frames + index % Frames;
                return Page(sheet, path, offset, index, light, HerdActions);
            }
            if (closeRow >= 0)
            {
                if (closePoses == null)
                {
                    closeAtlas = Load("Context/CloseQuarters", CloseCount);
                    closePoses = new Tile[Frames*CloseCount];
                }
                if (closeAtlas)
                {
                    int offset = closeRow*Frames + index%Frames;
                    return closePoses[offset] ? closePoses[offset] :
                        Slice(closePoses, closeAtlas, sheet, offset, index);
                }
            }
            return Page(sheet, sheet, index, index, light, Count);
        }

        // Only the first gesture has the dense web. Match the loaded page,
        // never a name from a sprite or a transient response tile.
        internal bool SpinningWheel(Sprite sprite, Rect rect) =>
            textures.TryGetValue("GiantSpider", out var page) && sprite.texture == page &&
            rect.yMin >= page.height - Frames / Columns * Size;

        // Share a centered, native slice across repeats. The logical frame
        // belongs to the original performance even on a two-action page.
        Tile Page(string sheet, string path, int index, int original, int light, int count)
        {
            if (light is > 0 and < PeatWorksRelief.DuskSteps)
            {
                var page = path switch
                {
                    GrazerDay or GrazerNight => grazer ??= new Twilight(GrazerDay, GrazerNight),
                    HerdDay or HerdNight => herd ??= new Twilight(HerdDay, HerdNight, HerdActions),
                    GinDay or GinNight => gin ??= new Twilight(GinDay, GinNight),
                    AdderDay or AdderNight => adder ??= new Twilight(AdderDay, AdderNight),
                    ReedDay or ReedNight => reed ??= new Twilight(ReedDay, ReedNight),
                    _ => null
                };
                if (page != null && page.Atlas) return page.Pose(sheet, index, original, light, collecting);
            }
            if (!sheets.TryGetValue(path, out var poses))
            {
                var texture = Load(path, count);
                if (!texture)
                {
                    sheets.Add(path, null);
                    return null;
                }
                poses = new Tile[Frames*count];
                sheets.Add(path, poses);
                textures.Add(path, texture);
            }
            if (poses == null || poses[index]) return poses?[index];
            return Slice(poses, textures[path], sheet, index, original);
        }

        static Tile Slice(Tile[] poses, Texture2D atlas, string sheet, int index, int original)
        {
            var rect = new Rect(index%Columns*Size, atlas.height-(index/Columns+1)*Size, Size, Size);
            var sprite = Sprite.Create(atlas, rect, new Vector2(.5f,.5f), 16, 0, SpriteMeshType.FullRect);
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.flags = TileFlags.None;
            tile.colliderType = Tile.ColliderType.None;
            sprite.hideFlags = tile.hideFlags = HideFlags.HideAndDontSave;
            sprite.name = tile.name = "Study " + sheet + " " + original;
            return poses[index] = tile;
        }

        // The field and marsh paint the resting animal on PeatWorksPalette's
        // blended page. Match its integer RGBA arithmetic on the same light step.
        // Preserve the source UVs, but only mix the two rows of an active gesture.
        sealed class Twilight
        {
            readonly Texture2D day, night;
            internal readonly Texture2D Atlas;
            readonly int[] levels;
            readonly Tile[] dawn, dusk;

            internal Twilight(string dayName, string nightName, int count = Count)
            {
                levels = new int[count];
                dawn = new Tile[Frames*count];
                dusk = new Tile[Frames*count];
                day = Load(dayName, count);
                night = Load(nightName, count);
                // An unsupported import keeps the original endpoint fallback.
                if (!day || !night || !day.isReadable || !night.isReadable ||
                    day.format != TextureFormat.RGBA32 || night.format != TextureFormat.RGBA32) return;
                Atlas = new Texture2D(day.width, day.height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            bool dirty;

            internal Tile Pose(string sheet, int index, int original, int step, bool defer)
            {
                int action = index / Frames;
                if (levels[action] != step)
                {
                    const int end = PeatWorksRelief.DuskSteps, length = Frames*Size*Size;
                    int weight = end - step;
                    var first = day.GetPixelData<Color32>(0);
                    var last = night.GetPixelData<Color32>(0);
                    var mixed = Atlas.GetPixelData<Color32>(0);
                    // Texture rows run bottom to top. Behavior zero is at the top.
                    int start = (levels.Length - 1 - action)*length;
                    for (int i = start; i < start + length; i++)
                    {
                        var a = first[i];
                        var b = last[i];
                        if (a.a == 0) { b.a = (byte)(b.a*step/end); mixed[i] = b; }
                        else if (b.a == 0) { a.a = (byte)(a.a*weight/end); mixed[i] = a; }
                        else mixed[i] = new Color32((byte)((a.r*weight+b.r*step)/end),
                            (byte)((a.g*weight+b.g*step)/end), (byte)((a.b*weight+b.b*step)/end),
                            (byte)((a.a*weight+b.a*step)/end));
                    }
                    dirty = true;
                    if (!defer) Upload();
                    levels[action] = step;
                }
                bool morning = step < PeatWorksRelief.DuskSteps/2;
                if (current != sheet)
                {
                    Atlas.name = levels.Length == HerdActions
                        ? sheet == GrazerDay ? GrazerDay + "-Herd" : GrazerNight + "-Herd"
                        : sheet;
                    current = sheet;
                }
                var poses = morning ? dawn : dusk;
                return poses[index] ? poses[index] : Slice(poses, Atlas, sheet, index, original);
            }

            internal void Upload()
            {
                if (!dirty) return;
                // Direct writes through GetPixelData can leave updateCount
                // unchanged. Consumers caching the same slice need a revision.
                uint previous = Atlas.updateCount;
                Atlas.Apply(false, false);
                if (Atlas.updateCount == previous) Atlas.IncrementUpdateCount();
                dirty = false;
            }

            string current;
            internal void Dispose()
            {
                Release(dawn);
                Release(dusk);
                PeatWorksPalette.Release(Atlas);
            }
        }

        static void Release(Tile[] poses)
        {
            if (poses == null) return;
            foreach (var tile in poses)
                if (tile)
                {
                    PeatWorksPalette.Release(tile.sprite);
                    PeatWorksPalette.Release(tile);
                }
        }

        readonly Dictionary<string, Texture2D> textures = new();
        public void Dispose()
        {
            foreach (var poses in sheets.Values) Release(poses);
            sheets.Clear();
            textures.Clear();
            Release(closePoses);
            closePoses = null;
            closeAtlas = null;
            grazer?.Dispose();
            herd?.Dispose();
            gin?.Dispose();
            adder?.Dispose();
            reed?.Dispose();
            grazer = gin = herd = adder = reed = null;
        }
    }
}
