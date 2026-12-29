using System;
using System.Collections.Generic;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>Optional instruction for ordinary actions. The native quest ledger owns acceptance and completion.</summary>
    public sealed class GuidedLesson
    {
        public const string Supper = "LearnSupperAtSill";
        public const string Rest = "LearnCampRest";
        public const string Plant = "LearnFirstPlanting";
        const string TrackingKey = "Learn.Tracked";
        public readonly string Id, Subject, Title, Outcome;
        public readonly Func<Entity, LessonStep> Next;
        GuidedLesson(string id, string subject, string title, string outcome, Func<Entity, LessonStep> next)
        { Id = id; Subject = subject; Title = title; Outcome = outcome; Next = next; }

        public static readonly IReadOnlyList<GuidedLesson> All = Array.AsReadOnly(new[] {
            new GuidedLesson(Supper, "Cooking", "Supper at Sill", "Turn a raw hearthbulb or another ingredient into a meal you can eat or trade.", SupperStep),
            new GuidedLesson(Rest, "Camp", "A place to rest", "Find a campfire and recover your health. An ordinary rest passes 60 turns.", RestStep),
            new GuidedLesson(Plant, "Growing food", "Your first planting", "Plant one seed. The crop stays where you plant it and grows as game time passes.", PlantStep)
        });

        public static GuidedLesson Tracked(Entity actor)
        {
            string id = actor?.GetProperty(TrackingKey);
            if (id == null || actor != StoryletPart.LocalPlayer || StoryletPart.Current?.IsQuestActive(id) != true) return null;
            foreach (var lesson in All) if (lesson.Id == id) return lesson;
            return null;
        }

        public void Toggle(Entity actor)
        {
            var journal = StoryletPart.Current;
            if (actor == null || actor != StoryletPart.LocalPlayer || journal == null || journal.IsQuestCompleted(Id)) return;
            if (Tracked(actor) == this) { actor.Properties.Remove(TrackingKey); return; }
            if (!journal.IsQuestActive(Id)) journal.StartQuest(new QuestState { QuestId = Id, EnteredStageAtTurn = TurnManager.Active?.TickCount ?? 0 });
            actor.Properties[TrackingKey] = Id;
        }

        // Track selection only controls guidance. An accepted lesson can finish while another is pinned.
        internal static void Accomplish(Entity actor, string id)
        {
            var journal = StoryletPart.Current;
            if (actor == null || actor != StoryletPart.LocalPlayer || journal?.IsQuestActive(id) != true) return;
            if (actor.GetProperty(TrackingKey) == id) actor.Properties.Remove(TrackingKey);
            journal.CompleteQuest(id, actor);
        }

        static Entity InPack<T>(Entity actor) where T : Part
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (pack != null)
                foreach (var item in pack.Objects)
                    if (item?.HasPart<T>() == true && pack.CanConsumeOne(item)) return item;
            return null;
        }

        static Cell Nearest<T>(Entity actor, Func<Entity, bool> eligible) where T : Part
        {
            var zone = actor?.SpatialZone;
            var here = zone?.GetEntityCell(actor);
            Cell best = null;
            int distance = int.MaxValue;
            if (here == null) return null;
            foreach (var item in zone.GetReadOnlyEntitiesWithPart<T>())
            {
                if (!eligible(item)) continue;
                foreach (var cell in zone.GetOccupiedCells(item))
                {
                    if (!WorldResourceActions.DisclosedGroundOccupant(item, zone, cell)) continue;
                    int d = Range(here, cell);
                    if (d < distance) { best = cell; distance = d; }
                }
            }
            return best;
        }

        static int Range(Cell a, Cell b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        static string Bearing(int dx, int dy) => (dy < 0 ? "north" : dy > 0 ? "south" : "") + (dx < 0 ? "west" : dx > 0 ? "east" : "");

        static LessonStep Approach(Entity actor, Cell cell, string place, string action)
        {
            var here = actor.SpatialZone.GetEntityCell(actor);
            int distance = Range(here, cell);
            return new LessonStep(distance <= 1 ? action : "Walk " + Bearing(cell.X - here.X, cell.Y - here.Y) + " to " + place + " (" + distance + " tiles).", cell);
        }

        static LessonStep ToSill(Entity actor)
        {
            var zone = actor?.SpatialZone;
            var here = zone?.GetEntityCell(actor);
            if (here == null) return new LessonStep("Travel to Sill. Its village oven has one raw hearthbulb for your supper.");
            bool map = WorldMap.IsWorldMapZoneID(zone.ZoneID);
            var (x,y,z) = WorldMap.FromZoneID(zone.ZoneID);
            if (map) (x,y) = WorldMap.ZoneCellToWorldCell(here.X, here.Y);
            if (z > 0) return new LessonStep("Return to the surface, then travel to Sill for the hearthbulb.");
            var (sx,sy,_) = WorldMap.FromZoneID(WorldMap.StartingZoneID);
            var (mx,my) = WorldMap.WorldCellToZoneCell(sx,sy);
            var mapCell = map ? zone.GetCell(mx,my) : null;
            string direction = Bearing(sx-x,sy-y);
            if (map && x == sx && y == sy) return new LessonStep("Enter Sill (>) and find the village oven.", mapCell);
            return new LessonStep((map ? "Travel " : "Open the world map (<). Travel ") + direction + " to Sill (" + sx + ", " + sy + ").", mapCell);
        }

        static LessonStep SupperStep(Entity actor)
        {
            Entity food = InPack<CookablePart>(actor);
            var zone = actor?.SpatialZone;
            if (food == null)
            {
                var loose = Nearest<CookablePart>(actor, e => e.GetPart<PhysicsPart>()?.Takeable == true);
                if (loose != null) return Approach(actor, loose, "the raw food", "Pick up the raw food with G.");
                if (actor?.GetIntProperty(SupperProvision.Claimed) > 0)
                    return new LessonStep("Bring another raw ingredient. Hearthbulbs and fresh lake perch can both be cooked.");
                if (zone?.ZoneID != WorldMap.StartingZoneID) return ToSill(actor);
                var oven = Nearest<OvenSitePart>(actor, e => SupperProvision.IsVillageOven(e, zone));
                if (oven != null) return Approach(actor, oven, "the village oven", "Use C on the oven. Choose Take a hearthbulb for supper.");
                // The village oven is a public landmark. Directions tell how to reach it, but its tile is marked only in sight.
                foreach (var e in zone.GetReadOnlyEntitiesWithPart<OvenSitePart>())
                    if (SupperProvision.IsVillageOven(e, zone) && zone.GetEntityCell(actor) is Cell here && zone.GetEntityCell(e) is Cell at)
                        return new LessonStep("Find the village oven " + Bearing(at.X-here.X,at.Y-here.Y) + " of you for a free hearthbulb.");
                return new LessonStep("Find raw food to cook. Try a hearthbulb from a ripe crop or a fresh lake perch.");
            }
            string name = InventoryPart.GetUnitDisplayName(food);
            if (zone?.GetEntityCell(actor) != null)
            {
                foreach (var source in CookingService.StationsBeside(actor, zone))
                    foreach (var cell in zone.GetOccupiedCells(source))
                        if (WorldResourceActions.DisclosedGroundOccupant(source, zone, cell))
                            return new LessonStep("Open your pack (I). Select " + name + " and choose Cook.", cell);
                var oven = Nearest<OvenSitePart>(actor, e => e.GetPart<OvenSitePart>().WorkingSite(zone) != null);
                var fire = Nearest<CampfirePart>(actor, CookingService.HasCookingHeat);
                var here = zone.GetEntityCell(actor);
                if (fire != null && (oven == null || Range(here,fire) < Range(here,oven))) return Approach(actor, fire, "the cooking fire", "Select " + name + " in your pack and choose Cook.");
                if (oven != null) return Approach(actor, oven, "the working oven", "Select " + name + " in your pack and choose Cook.");
            }
            return new LessonStep("Carry " + name + " to a working oven or hot campfire. You can also build a campfire on an empty tile and stoke it with timber.");
        }

        static LessonStep RestStep(Entity actor)
        {
            var fire = Nearest<CampfirePart>(actor, e => e.GetPart<CampfirePart>().AllowRest && e.GetPart<PhysicsPart>()?.Takeable == false);
            return fire == null ? new LessonStep("Find a campfire, or use C on an empty tile to build one. You can rest when hostiles are clear.")
                : Approach(actor, fire, "the campfire", "Use C on the campfire and choose Rest. Nearby hostiles can interrupt you.");
        }

        static LessonStep PlantStep(Entity actor)
        {
            var seed = InPack<SeedPart>(actor);
            if (seed == null)
            {
                var loose = Nearest<SeedPart>(actor, e => e.GetPart<PhysicsPart>()?.Takeable == true);
                return loose == null ? new LessonStep("Get a seed from a farmer, a crop harvest, or a loose seed on the ground.")
                    : Approach(actor, loose, "the seed", "Pick up the seed with G.");
            }
            var zone = actor.SpatialZone;
            var here = zone?.GetEntityCell(actor);
            var part = seed.GetPart<SeedPart>();
            string name = InventoryPart.GetUnitDisplayName(seed);
            if (here != null)
            {
                if (part.CanPlantAt(zone,here,false)) return new LessonStep("Select " + name + " in your pack and choose Plant here.", here);
                for (int dy=-1;dy<=1;dy++)
                for (int dx=-1;dx<=1;dx++)
                {
                    var cell = zone.GetCell(here.X+dx,here.Y+dy);
                    if (cell?.IsVisible != true || !cell.Explored) continue;
                    if (part.CanPlantAt(zone,cell,true)) return new LessonStep("Use C on the marked bed. Choose Plant a seed here, then " + name + ".",cell);
                    if (FieldworkActions.FindHoe(actor,zone) != null && FieldworkActions.TillableSoil(actor,zone,cell) != null)
                        return new LessonStep("Use C on the marked grass and choose Till soil.",cell);
                }
            }
            return new LessonStep(part.RequireCultivatedSoil ? "Carry a wooden hoe to open grass and till a tile, or visit an existing prepared bed." : "Stand on open, plantable ground with your seed.");
        }
    }

    public readonly struct LessonStep
    {
        public readonly string Direction;
        public readonly Cell Target;
        public LessonStep(string direction, Cell target = null) { Direction = direction; Target = target; }
    }
}
