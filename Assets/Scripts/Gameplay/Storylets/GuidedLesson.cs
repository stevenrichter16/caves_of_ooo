using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>Optional instruction for ordinary actions. The native quest ledger owns acceptance and completion.</summary>
    public sealed class GuidedLesson
    {
        public const string Supper = "LearnSupperAtSill";
        public const string Rest = "LearnCampRest";
        public const string Plant = "LearnFirstPlanting";
        public const string Fish = "LearnCastNet";
        public const string Forge = "LearnForgeWeapon";
        public const string Trade = "LearnMarket";
        public const string Freight = "LearnLocalFreight";
        public const string Workbench = "LearnBookToWorkbench";
        const string TrackingKey = "Learn.Tracked";
        public readonly string Id, Subject, Title, Outcome, Instructions;
        public readonly Func<Entity, LessonStep> Next;
        GuidedLesson(string id, string subject, string title, string outcome, string instructions, Func<Entity, LessonStep> next)
        { Id = id; Subject = subject; Title = title; Outcome = outcome; Instructions = instructions; Next = next; }

        public static readonly IReadOnlyList<GuidedLesson> All = Array.AsReadOnly(new[] {
            new GuidedLesson(Supper, "Cooking", "Supper at Sill", "Sill’s village oven offers one raw hearthbulb. Cook it for supper, or use raw food and a fire you find elsewhere.", "Get raw food, such as a hearthbulb or fresh perch. Stand beside a working oven or hot campfire. Select the food in your pack and choose Cook.", SupperStep),
            new GuidedLesson(Rest, "Camp", "A place to rest", "Find a campfire and recover your health. An ordinary rest passes 60 turns.", "Use C on a campfire and choose Rest. If the tile is crowded, choose Everything here, then campfire. For your own fire, add salvaged timber and light it from a lit torch, nearby flame, or flint striker. Your campfire can go out while you rest.", RestStep),
            new GuidedLesson(Plant, "Growing food", "Your first planting", "Plant one seed. Growth pauses when the soil dries. The crop stays where you plant it.", "Carry a seed. For a seed that needs a bed, carry a wooden hoe and choose Till soil on open grass. Use C on the bed and choose the seed. When the crop ripens, gather it into your pack or harvest it onto the ground.", PlantStep),
            new GuidedLesson(Fish, "Fishing", "Read the rings", "Weave or borrow a cast net and land one fish from an active shoal.", "Borrow a cast net from the quartermaster in Tine, or select two knotflax cord in your pack and weave a cast net. Stand on dry ground beside strong fish rings. Use C on the water and choose Cast net. The shoal dives after a catch. Try another pond or check again in a day. Sill's run returns next Flourishing.", FishStep),
            new GuidedLesson(Forge, "Smithing", "A weapon of your own", "Choose the head, haft, and binding at a forge. Your choices become the finished weapon.", "Bring a head or blade, a haft, and a binding to a working forge. Use C on it, pick one of each part, then choose Craft with selected items. A portable bench must be set down before use.", ForgeStep),
            new GuidedLesson(Trade, "Trading", "Your first exchange", "Buy, sell, or barter something you choose. Review the price before you commit.", "Talk to a merchant. Choose Trade. Select an item on the buy or sell side, review the quantity and price, then confirm. You can also compose a barter deal.", TradeStep),
            new GuidedLesson(Freight, "Hauling", "Hire a local porter", "Pack a real clay shipment, agree a fare, and have the porter deliver it to the receiving shelf.", "Bring fire clay or prepared lining clay to the Gleaners’ loading marker. Use C on the pile. In Everything here, choose small lining clay box, Open, then Store from pack. Leave the packed box on the marker. Stand beside the porter and marker. In Everything here, choose clay loading marker, then Hire porter. Stay in the district until delivery.", FreightStep),
            new GuidedLesson(Workbench, "Crafting", "From book to workbench", "Learn a recipe and turn two pieces of salvaged timber into a wooden hoe.",
                "Read the God Recipe Book in your pack (I), or use C on that book on the ground and choose Read. If the tile is crowded, choose Everything here, then the book. Carry two sound salvaged timber in one stack. Open Crafting, choose Recipes, then Tools & gear. Select wooden hoe and craft it. The hoe lets you till open grass for planting.", WorkbenchStep)
        });

        // A self-directed lesson is never a promise to a giver in the world's ending ledger.
        internal static bool IsLesson(string id)
        {
            foreach (var lesson in All) if (lesson.Id == id) return true;
            return false;
        }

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
            => Nearest<T>(actor, eligible, out _);

        // Retain the exact owner and its eligibility predicate for a pending direction.
        // Checking that one owner must never select a replacement elsewhere in the zone.
        static Cell Nearest<T>(Entity actor, Func<Entity, bool> eligible, out Func<bool> current) where T : Part
        {
            current = null;
            Entity owner = null;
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
                    if (cell.Level != here.Level || !WorldResourceActions.DisclosedGroundOccupant(item, zone, cell)) continue;
                    int d = Range(here, cell);
                    if (d < distance) { best = cell; owner = item; distance = d; }
                }
            }
            if (owner != null)
                current = () => WorldResourceActions.DisclosedGroundOccupant(owner, zone, best)
                    && owner.HasPart<T>() && eligible(owner);
            return best;
        }

        static int Range(Cell a, Cell b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        static string Bearing(int dx, int dy) => (dy < 0 ? "north" : dy > 0 ? "south" : "") + (dx < 0 ? "west" : dx > 0 ? "east" : "");

        static LessonStep Approach(Entity actor, Cell cell, string place, string action, string interactWith = null, Func<bool> current = null)
        {
            var here = actor.SpatialZone.GetEntityCell(actor);
            int distance = Range(here, cell);
            if (distance <= 1)
                return new LessonStep(action, cell, interactWith, place, current);
            return new LessonStep("Walk " + Bearing(cell.X - here.X, cell.Y - here.Y) + " to " + place + " (" + distance + " tiles).",
                cell, destination: place);
        }

        static LessonStep TravelTo(Entity actor, string destination, string name)
        {
            var zone = actor?.SpatialZone;
            var here = zone?.GetEntityCell(actor);
            if (here == null) return new LessonStep("Travel to " + name + " on the world map.");
            bool map = WorldMap.IsWorldMapZoneID(zone.ZoneID);
            var (x,y,z) = WorldMap.FromZoneID(zone.ZoneID);
            if (map) (x,y) = WorldMap.ZoneCellToWorldCell(here.X, here.Y);
            if (z > 0) return new LessonStep("Return to the surface, then travel to " + name + ".");
            var (sx,sy,_) = WorldMap.FromZoneID(destination);
            var (mx,my) = WorldMap.WorldCellToZoneCell(sx,sy);
            var mapCell = map ? zone.GetCell(mx,my) : null;
            string direction = Bearing(sx-x,sy-y);
            if (map && x == sx && y == sy) return new LessonStep("Enter " + name + " (>).", mapCell);
            return new LessonStep((map ? "Travel " : "Open the world map (<). Travel ") + direction + " to " + name + " (" + sx + ", " + sy + ").", mapCell);
        }

        static LessonStep SupperStep(Entity actor)
        {
            Entity food = InPack<CookablePart>(actor);
            var zone = actor?.SpatialZone;
            if (food == null)
            {
                var loose = Nearest<CookablePart>(actor, e => e.GetPart<PhysicsPart>()?.Takeable == true);
                if (loose != null) return Approach(actor, loose, "the raw food", "Stand on the raw food, then pick it up with G.");
                if (actor?.GetIntProperty(SupperProvision.Claimed) > 0)
                    return new LessonStep("Bring another raw ingredient. Hearthbulbs and fresh lake perch can both be cooked.");
                if (zone?.ZoneID != WorldMap.StartingZoneID) return TravelTo(actor, WorldMap.StartingZoneID, "Sill");
                var oven = Nearest<OvenSitePart>(actor, e => SupperProvision.IsVillageOven(e, zone), out var ovenCurrent);
                if (oven != null) return Approach(actor, oven, "the village oven", "Choose Take a hearthbulb for supper.", "the oven", ovenCurrent);
                // The lesson names the public landmark. Its bearing requires sight.
                return new LessonStep("Look for the village oven in Sill, or find raw food such as a hearthbulb or a fresh lake perch.");
            }
            string name = InventoryPart.GetUnitDisplayName(food);
            if (zone?.GetEntityCell(actor) != null)
            {
                foreach (var source in CookingService.StationsBeside(actor, zone))
                    foreach (var cell in zone.GetOccupiedCells(source))
                        if (cell.Level == zone.LevelOf(actor) && WorldResourceActions.DisclosedGroundOccupant(source, zone, cell))
                            return new LessonStep("Open your pack (I) and choose Inventory. Select " + name + " and choose Cook.", cell, destination: "the cooking station");
                var oven = Nearest<OvenSitePart>(actor, e => e.GetPart<OvenSitePart>().WorkingSite(zone) != null);
                var fire = Nearest<CampfirePart>(actor, CookingService.HasCookingHeat);
                var here = zone.GetEntityCell(actor);
                if (fire != null && (oven == null || Range(here,fire) < Range(here,oven))) return Approach(actor, fire, "the cooking fire", "Select " + name + " in your pack and choose Cook.");
                if (oven != null) return Approach(actor, oven, "the working oven", "Select " + name + " in your pack and choose Cook.");
            }
            return new LessonStep("Carry " + name + " to a working oven or hot campfire. You can also build a campfire on an empty tile and stoke it with timber and a flame or flint striker.");
        }

        static LessonStep RestStep(Entity actor)
        {
            var zone = actor?.SpatialZone;
            var fire = Nearest<CampfirePart>(actor, e => e.GetPart<PhysicsPart>()?.Takeable == false
                && !PackableFixturePart.IsInertKit(e) && (e.GetPart<CampfirePart>().AllowRest || e.HasPart<HearthRestPart>()), out var fireCurrent);
            if (fire == null) return new LessonStep("Find a campfire, or use C on an empty tile to build one. Bring salvaged timber and a lit torch, flint striker, or nearby flame to start your fire.");
            if (Range(zone.GetEntityCell(actor),fire)<=1)
            {
                foreach (var item in fire.Occupants)
                {
                    if (item.GetPart<HearthRestPart>() is not HearthRestPart hearth) continue;
                    var rows = new InventoryActionList();
                    hearth.AddUseRows(actor, zone, rows);
                    foreach (var row in rows.Actions)
                    {
                        if (row.IsDisabled)
                        {
                            var stove = new InventoryActionList();
                            var source = item.GetPart<CampfirePart>();
                            CampfireWorkActions.AddActions(actor, source, zone, stove);
                            var stoke = stove.Actions.FirstOrDefault(option => option.Command == CampfireWorkActions.StokeCommand && !option.IsDisabled);
                            var light = stove.Actions.FirstOrDefault(option => option.Command == "RelightCookingFire" && !option.IsDisabled);
                            if (stoke != null || light != null)
                                return new LessonStep("Choose " + (stoke ?? light).Display + ".", fire, "the hearth", current: fireCurrent);
                            if (!CampfireWorkActions.Hot(source))
                            {
                                bool hasFuel = item.GetPart<FuelPart>()?.FuelMass > 0 || CampfireWorkActions.TimberCarried(actor) > 0;
                                bool hasFlame = IgnitionSources.Find(actor, zone, item) != null;
                                if (!hasFuel || !hasFlame) return new LessonStep("Bring " + (!hasFuel && !hasFlame ? "salvaged timber and a flame" : !hasFuel ? "salvaged timber" : "a flame") + " to the hearth. A lit torch, flint striker, or nearby fire can light it.", fire);
                            }
                            return new LessonStep(row.DisabledReason, fire);
                        }
                        if (row.Command == HearthRestPart.RestCommand)
                            return new LessonStep("Choose " + row.Display + ". Resting spends time and fuel.", fire, "the hearth", current: fireCurrent);
                    }
                }
            }
            return Approach(actor, fire, "the campfire", "Choose Rest. If another object is on top, choose Everything here, then campfire.", "the campfire", fireCurrent);
        }

        internal static bool KnowsHoe(Entity actor) => actor?.GetPart<RecipeKnowledgePart>()?.Knows(PreparationRecipeService.WoodenHoeRecipe) == true;

        static bool TeachesHoe(Entity item) => item?.GetPart<RecipeBookPart>() is RecipeBookPart book
            && (book.TeachAll || (book.RecipeIds ?? "").Split(',').Any(id => id.Trim() == PreparationRecipeService.WoodenHoeRecipe));

        static LessonStep WorkbenchStep(Entity actor)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (!KnowsHoe(actor))
            {
                var book = pack?.Objects.FirstOrDefault(TeachesHoe);
                if (book != null)
                    return new LessonStep("Open your pack (I) and choose Inventory. Select " + InventoryPart.GetUnitDisplayName(book) + " and choose its Read action to learn the hoe recipe.");
                if (pack != null)
                    foreach (var carried in pack.Objects)
                        if (CarriedStorage.UsesCarriedContents(carried) && carried.GetPart<ContainerPart>().Contents.Any(TeachesHoe))
                            return new LessonStep("Take the recipe book out of " + InventoryPart.GetUnitDisplayName(carried) + ". Select the book in your pack and read it.");
                var loose = Nearest<RecipeBookPart>(actor, item => TeachesHoe(item)
                    && item.GetPart<RecipeBookPart>().CanReadGround(actor, actor.SpatialZone, requireReach: false), out var bookCurrent);
                if (loose != null) return Approach(actor, loose, "the recipe book", "Then choose Read. If the tile is crowded, choose Everything here, then the book. The book stays on the ground.", "the recipe book", bookCurrent);
                return new LessonStep("Find your God Recipe Book. If you stored it, take it back into your pack and read it to learn the hoe recipe.");
            }
            if (pack != null && pack.Objects.Any(item => item.BlueprintName == "SalvagedTimber"
                && PreparationRecipeService.SoundTimberReady(item) && pack.CanConsumeOne(item) && item.GetPart<StackerPart>()?.StackCount >= 2))
                return new LessonStep("Open your pack (I). Choose Crafting, Recipes, then Tools & gear. Select wooden hoe and craft it.");
            return new LessonStep("Gather two sound salvaged timber in one stack. With a hatchet in your pack, use C on fallen branches or chop a dead tree for timber.");
        }

        internal static bool IsFishingCounter(Entity actor, Entity npc) =>
            npc?.SpatialZone?.ZoneID == TineCompositionPlan.ZoneID && !CombatSystem.IsDeathHandled(npc)
            && QuartermasterRentalDialogue.IsRegionalQuartermaster(npc, actor, npc.GetPart<ConversationPart>()?.ConversationID);

        internal static bool NeedsFishingNet(Entity actor) => actor?.GetPart<InventoryPart>()?.Objects
            .Any(item => item.HasPart<CastNetPart>() && !item.HasEffect<BrokenEffect>()) != true;

        static LessonStep FishStep(Entity actor)
        {
            var zone = actor?.SpatialZone;
            var nets = actor?.GetPart<InventoryPart>()?.Objects.Where(item => item.HasPart<CastNetPart>()).ToList();
            if (nets == null || nets.Count == 0)
            {
                var counter = Nearest<ConversationPart>(actor, e => IsFishingCounter(actor, e), out var counterCurrent);
                if (counter != null) return Approach(actor, counter, "Tine’s quartermaster", "Talk to the quartermaster. Choose Can I borrow a fishing net? and check the ink price.", "the quartermaster", counterCurrent);
                if (zone?.ZoneID == TineCompositionPlan.ZoneID)
                    return new LessonStep("Find the quartermaster by Tine’s lake to borrow a cast net, or select two knotflax cord in your pack and weave a cast net.");
                var travel = TravelTo(actor, TineCompositionPlan.ZoneID, "Tine");
                return new LessonStep(travel.Direction + " Borrow a cast net from the quartermaster, or select two knotflax cord in your pack and weave a cast net.", travel.Target);
            }
            if (actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true)
                return new LessonStep("You can cast again when you can act.");
            var net = nets.Select(item => item.GetPart<CastNetPart>()).FirstOrDefault(part => part.Ready(actor, zone));
            if (net == null) return new LessonStep("This net cannot be used. Select two knotflax cord in your pack to weave another net, or ask Tine’s quartermaster if one is available.");
            var here = zone?.GetEntityCell(actor);
            if (here != null)
            {
                var casts = new InventoryActionList();
                net.AddCastRows(actor, zone, casts);
                var ready = casts.Actions.FirstOrDefault(row => !row.IsDisabled);
                if (ready != null)
                {
                    var target = ready.TargetCells[0];
                    var pool = FishPond.PoolAt(zone, target.x, target.y);
                    return new LessonStep("Choose " + ready.Display + ". Cast from here.", zone.GetCell(target.x, target.y), "the marked water",
                        current: () => net.Ready(actor, zone) && WorldResourceActions.DisclosedGroundOccupant(
                            pool, zone, zone.GetCell(target.x, target.y)));
                }
                var blocked = casts.Actions.FirstOrDefault();
                if (blocked != null) return new LessonStep(blocked.DisabledReason);
                var marks = new Dictionary<Cell,FishPond.Activity>();
                FishPond.FillShoreMarks(zone, here, WorldClock.CurrentTick, marks);
                var active = marks.Where(mark => mark.Value == FishPond.Activity.Active).OrderBy(mark => Range(here, mark.Key)).FirstOrDefault().Key;
                if (active != null) return new LessonStep(zone.ZoneID == WorldMap.StartingZoneID
                    ? "Stand on dry ground beside the swimming perch. Use C on the water to cast."
                    : "Find dry ground beside the marked fish rings. Cast while standing on the bank.", active);
            }
            return new LessonStep("Walk the freshwater shoreline and watch for strong fish rings. You can also try the duckboards at Tine’s lake.");
        }

        static LessonStep ForgeStep(Entity actor)
        {
            bool blade=false, haft=false, binding=false;
            var pack=actor?.GetPart<InventoryPart>();
            if (pack!=null)
                foreach (var item in pack.Objects)
                {
                    switch (item?.GetPart<WeaponComponentPart>()?.Slot)
                    {
                        case "Blade": blade=true; break;
                        case "Haft": haft=true; break;
                        case "Binding": binding=true; break;
                    }
                }
            if (!blade) return new LessonStep("Get a weapon head or blade component. Look for loose components at a smithy or check a merchant’s stock.");
            if (!haft) return new LessonStep("Shape a haft from one salvaged timber in Crafting, or bring a ready-made haft.");
            if (!binding) return new LessonStep("Braid one knotflax cord into a binding in Crafting, or bring a ready-made binding.");
            var forge=Nearest<ForgePart>(actor, e => !PackableFixturePart.IsInertKit(e) && StationReadiness.Evaluate(e, actor.SpatialZone, "forge", out _), out var forgeCurrent);
            if (forge!=null) return Approach(actor,forge,"the forge","Pick a head, haft and binding, then choose Craft with selected items.", "the forge", forgeCurrent);
            var unavailable = Nearest<ForgePart>(actor, e => true);
            if (unavailable != null)
            {
                foreach (var item in unavailable.Occupants.Where(e => e.HasPart<ForgePart>()))
                {
                    if (PackableFixturePart.IsInertKit(item)) return new LessonStep("Set down the portable bench to use it, or take the parts to Sill’s forge.", unavailable);
                    if (!StationReadiness.Evaluate(item, actor.SpatialZone, "forge", out string reason))
                        return new LessonStep(ForgePart.RigUnavailableReason(reason) + " You can also use Sill’s forge.", unavailable);
                }
            }
            return new LessonStep("Take the three parts to a tinker's forge. You can find one in Sill.");
        }

        static LessonStep TradeStep(Entity actor)
        {
            var merchant=Nearest<TraderPart>(actor,e=>!CombatSystem.IsDeathHandled(e) && !TradeSystem.TraderUnableToTrade(e,out _), out var merchantCurrent);
            return merchant==null ? new LessonStep("Visit a market. Sill has merchants you can talk to about trade.")
                : Approach(actor,merchant,"the trader","Talk to the trader and choose Trade. Select one item to buy or sell and confirm the quoted price.", "the trader", merchantCurrent);
        }

        static LessonStep FreightStep(Entity actor)
        {
            var zone=actor?.SpatialZone;
            if (zone == null) return TravelTo(actor, GleanersDistrict.SurfaceID, "the Gleaners’ district");
            if (zone.ZoneID != GleanersDistrict.SurfaceID && WorldLocationContext.For(zone)?.CachedZones.TryGetValue(GleanersDistrict.SurfaceID, out var surface) == true
                && surface.GetReadOnlyEntitiesWithPart<LocalPorterLedgerPart>().Any(e => e.BlueprintName == "GleanersLoadingMarker"
                    && e.GetPart<LocalPorterLedgerPart>() is { Active: true } job && job.Payer == actor))
                return new LessonStep("Return to the Gleaners’ district. Your booked porter travels while you spend turns there.");

            bool hasClay = CarriesLiningClay(actor, zone);
            if (zone.ZoneID == GleanersCellarBuilder.ZoneID)
            {
                if (hasClay)
                {
                    var up = Nearest<StairsUpPart>(actor, e => e.GetProperty(GleanersCellarBuilder.RoleKey) == "stairs");
                    return new LessonStep("Bring the clay back to the loading marker. Stand on the cellar stairs and go up (<).", up);
                }
                var crate = Nearest<ContainerPart>(actor, e => e.GetProperty(GleanersCellarBuilder.RoleKey) == "supplies", out var crateCurrent);
                if (crate != null) return Approach(actor, crate, "the supply crate", "Open it and take fire clay if any remains.", "the supply crate", crateCurrent);
                var tally = Nearest<ExaminablePart>(actor, e => e.GetProperty(GleanersCellarBuilder.RoleKey) == "notice");
                return new LessonStep("The cellar tally by the stairs describes two ways to the far supply crate. Check the crate for fire clay.", tally);
            }
            if (zone.ZoneID != GleanersDistrict.SurfaceID) return TravelTo(actor, GleanersDistrict.SurfaceID, "the Gleaners’ district");
            var marker = zone.GetReadOnlyEntitiesWithPart<LocalPorterLedgerPart>().FirstOrDefault(e => e.BlueprintName == "GleanersLoadingMarker");
            if (marker == null) return new LessonStep("There is no clay loading marker in this district. You can choose another lesson.");
            var post = Nearest<LocalPorterLedgerPart>(actor, e => e == marker, out var postCurrent);
            var ledger = marker.GetPart<LocalPorterLedgerPart>();
            if (ledger.Active && ledger.Payer == actor)
            {
                string status = ledger.Phase == LocalPorterPhase.Booked ? "Your box is awaiting pickup."
                    : ledger.Phase == LocalPorterPhase.Carrying ? "Your porter is taking the box to the receiving shelf." : "Your porter is returning the box.";
                return new LessonStep(status + " Stay in this district and let turns pass. Examine the marker for updates.", post);
            }
            if (post == null) return new LessonStep("Find the loading marker beside the supply cellar stairs in the western ruin.");
            if (ledger.Active) return new LessonStep("The porter has another job. Check the marker again after delivery.", post);
            var box = ledger.Box;
            if (box == null) return new LessonStep("The loading marker is missing its small lining clay box.", post);
            bool PileCurrent() => postCurrent() && !ledger.Active && ledger.Box == box && zone.GetEntityCell(box) == post;
            bool onPost = zone.GetEntityCell(box) == post;
            bool carried = actor.GetPart<InventoryPart>()?.Objects.Contains(box) == true;
            if (!onPost && !carried)
                return new LessonStep("Bring the small lining clay box back to the marker. Check the receiving shelf if a delivery has already arrived.", post);
            if (DeliveryStoragePart.ParcelWeightOrZero(box, zone, ledger.Shelf) == 0)
            {
                string amount = DeliveryStoragePart.ParcelMeasureText(ledger.Shelf, zone);
                if (!hasClay)
                {
                    var stairs = Nearest<StairsDownPart>(actor, e => e.GetProperty(GleanersDistrict.RoleKey) == "stairs");
                    return new LessonStep("Bring " + amount + " measures of fire clay or prepared lining clay. To look for fire clay, descend the old supply cellar stairs (>).", stairs);
                }
                if (!onPost) return new LessonStep("Set the small lining clay box on the loading marker so you can pack it.", post);
                return Approach(actor, post, "the loading marker", "Choose Everything here, small lining clay box, then Open. Choose Store from pack and add " + amount + " measures of clay. Split larger stacks first.", "the pile", current: PileCurrent);
            }
            if (!onPost) return new LessonStep("Set the packed small lining clay box on the loading marker.", post);
            var here = zone.GetEntityCell(actor);
            var worker = Nearest<LocalPorterPart>(actor, e => e == ledger.Worker);
            if (worker != null && (Range(here, post) > 1 || Range(here, worker) > 1))
            {
                var standing = Enumerable.Range(0, 8).Select(dir => zone.GetCellInDirection(post.X, post.Y, dir)).Append(post)
                    .Where(cell => cell?.IsVisible == true && cell.Explored && Range(cell, worker) <= 1 && !cell.BlocksMovement(actor))
                    .OrderBy(cell => Range(here, cell)).FirstOrDefault();
                if (standing != null)
                    return new LessonStep("Stand on the marked tile beside both the porter and the loading marker. Use C on the pile. Choose Everything here, clay loading marker, then Hire porter.", standing);
            }
            if (Range(here, post) > 1) return Approach(actor, post, "the loading marker", "Stand beside both the marker and the porter.");
            if (ledger.TryLessonQuote(actor, zone, out var quote, out var refusal))
                return new LessonStep("Choose Everything here, clay loading marker, then Hire porter. The fare is " + quote.Fare + " drams.", post, "the pile", current: PileCurrent);
            return new LessonStep(refusal ?? "Check the loading marker for a hire quote.", post);
        }

        static bool CarriesLiningClay(Entity actor, Zone zone)
        {
            var recipe = RepairRecipeRegistry.Get("clay-well-lining");
            var factory = WorldLocationContext.For(zone)?.Factory ?? HarvestablePart.Factory;
            return actor?.GetPart<InventoryPart>()?.Objects.Any(item => RepairMaterialPart.ReadPayment(factory, item, recipe, out _)) == true;
        }

        static bool FreightChoice(Entity actor, InventoryAction row, Entity target, Cell cell, bool pileSummary)
        {
            if (cell == null || cell.ParentZone != actor.SpatialZone) return false;
            if (cell.ParentZone.ZoneID == GleanersCellarBuilder.ZoneID)
                return row.Command == "OpenContainer" && target?.GetProperty(GleanersCellarBuilder.RoleKey) == "supplies"
                    && !CarriesLiningClay(actor, cell.ParentZone);
            if (cell.ParentZone.ZoneID != GleanersDistrict.SurfaceID) return false;
            var marker = cell.Occupants.FirstOrDefault(e => e.BlueprintName == "GleanersLoadingMarker");
            if (marker?.GetPart<LocalPorterLedgerPart>() is not LocalPorterLedgerPart ledger || ledger.Active
                || ledger.Box == null || !cell.Occupants.Contains(ledger.Box)) return false;
            if (row.Name is "Hire porter" or "Hire porter via walk") return target == marker;
            if (row.Command != "OpenContainer" && row.Command != WorldInteractionSystem.PickCellCommand
                && row.Command?.StartsWith(WorldInteractionSystem.PickTargetCommandPrefix, StringComparison.Ordinal) != true) return false;
            bool packed = DeliveryStoragePart.ParcelWeightOrZero(ledger.Box, cell.ParentZone, ledger.Shelf) > 0;
            if (!packed && !CarriesLiningClay(actor, cell.ParentZone)) return false;
            Entity next = packed ? marker : ledger.Box;
            if (row.Command == WorldInteractionSystem.PickCellCommand) return pileSummary;
            return row.Command == WorldInteractionSystem.PickTargetCommandPrefix + next.ID
                || !packed && target == next && row.Command == "OpenContainer";
        }

        public static bool Suggests(Entity actor, InventoryAction row, Entity target = null, Cell cell = null, bool pileSummary = false)
        {
            if (row == null || row.IsDisabled) return false;
            string cmd = row.Command;
            return Tracked(actor)?.Id switch
            {
                Supper => cmd == SupperProvision.Command || row.Name == "Cook" || cmd == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Cook,
                Rest => cmd is "RestAtCampfire" or "RestUntilNextBand" or HearthRestPart.RestCommand or HearthRestPart.BandCommand,
                Plant => cmd == "TillSoil" || cmd == "PlantSeed" || cmd?.StartsWith("PlantSeedAt|",StringComparison.Ordinal)==true || cmd == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Plant,
                Fish => row.Name == "CastNet" || cmd == "Chat" && NeedsFishingNet(actor) && IsFishingCounter(actor, target),
                Freight => FreightChoice(actor, row, target, cell, pileSummary),
                Workbench => (!KnowsHoe(actor) && row.Name == RecipeBookPart.ReadCommand && (cmd == RecipeBookPart.ReadCommand || TeachesHoe(target))) || (KnowsHoe(actor) && row.RecipeId == PreparationRecipeService.WoodenHoeRecipe),
                Trade => cmd == "Chat" && target?.HasPart<TraderPart>() == true && !TradeSystem.TraderUnableToTrade(target, out _),
                Forge => cmd == "CraftKit" && ForgeReady(actor),
                _ => false
            };
        }

        static bool ForgeReady(Entity actor)
        {
            var picks=CraftingMarkPart.CollectMarked(actor);
            bool head=false, haft=false, binding=false;
            foreach (var part in picks.Components)
            {
                string slot=part.GetPart<WeaponComponentPart>()?.Slot;
                head |= slot=="Blade"; haft |= slot=="Haft"; binding |= slot=="Binding";
            }
            return head && haft && binding;
        }

        static LessonStep PlantStep(Entity actor)
        {
            var seed = InPack<SeedPart>(actor);
            if (seed == null)
            {
                var loose = Nearest<SeedPart>(actor, e => e.GetPart<PhysicsPart>()?.Takeable == true);
                return loose == null ? new LessonStep("Get a seed from a farmer, a crop harvest, or a loose seed on the ground.")
                    : Approach(actor, loose, "the seed", "Stand on the seed, then pick it up with G.");
            }
            var zone = actor.SpatialZone;
            var here = zone?.GetEntityCell(actor);
            var part = seed.GetPart<SeedPart>();
            string name = InventoryPart.GetUnitDisplayName(seed);
            if (here != null)
            {
                if (part.CanPlantAt(zone,here,false)) return new LessonStep("Select " + name + " in your pack and choose Plant here.", here);
                Cell toTill = null;
                var hoe = FieldworkActions.FindHoe(actor,zone);
                for (int dy=-1;dy<=1;dy++)
                for (int dx=-1;dx<=1;dx++)
                {
                    var cell = zone.GetCell(here.X+dx,here.Y+dy);
                    if (cell?.IsVisible != true || !cell.Explored) continue;
                    if (part.CanPlantAt(zone,cell,true)) return new LessonStep("Choose the planting action for " + name + ".", cell, "the marked bed",
                        current: () => WorldResourceActions.Carried(actor, seed, false) && part.CanPlantAt(zone,cell,true));
                    if (toTill == null && hoe != null && FieldworkActions.TillableSoil(actor,zone,cell) != null) toTill=cell;
                }
                if (toTill != null) return new LessonStep("Choose Till soil.", toTill, "the marked grass",
                    current: () => FieldworkActions.CanUseHoe(actor, hoe, zone) && FieldworkActions.TillableSoil(actor,zone,toTill) != null);
            }
            return new LessonStep(part.RequireCultivatedSoil ? "Carry a wooden hoe to open grass and till a tile, or visit an existing prepared bed." : "Stand on open, plantable ground with your seed.");
        }
    }

    public readonly struct LessonStep
    {
        public readonly Cell Target;
        // A navigation marker can be a standing place or a landmark. Only an
        // explicit interaction points to the tile on which to open actions.
        internal readonly string InteractWith, Destination;
        internal static bool Disclosed(Cell here, Cell target)
            => here != null && target is { IsVisible: true, Explored: true }
                && target.ParentZone == here.ParentZone && target.Level == here.Level;

        internal readonly Func<bool> InteractionCurrent;
        readonly string _detail;
        public LessonStep(string direction, Cell target = null, string interactWith = null, string destination = null, Func<bool> current = null)
        {
            InteractionCurrent = current;
            _detail = direction;
            Target = target;
            InteractWith = interactWith;
            Destination = destination ?? interactWith;
        }
        public string Direction => Describe("Use C on");
        internal string Describe(string instruction) =>
            InteractWith == null ? _detail : instruction + " " + InteractWith + ". " + _detail;
    }
}
