using System.Collections.Generic;
using System.Text;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Read-only inspect queries for world cursor / look mode.
    /// Converts simulation state into lightweight presentation DTOs.
    /// </summary>
    public static class LookQueryService
    {
        public static LookSnapshot BuildSnapshot(Entity player, Zone zone, int x, int y)
            => BuildSnapshot(player, zone, x, y, includeFishActivity: true);

        internal static Cell Surface(Entity player,Zone zone,int x,int y,WalkLevel? preference=null)
        {
            var ground=zone?.GetCell(x,y);
            if (ground==null || zone.UpperLayout==null || !ground.IsVisible || !ground.Explored) return ground;
            var deck=zone.GetCell(x,y,WalkLevel.Upper);
            if (deck==null || !deck.IsVisible || !deck.Explored) return ground.IsFoundation ? null : ground;
            return ground.IsFoundation || (preference ?? zone.LevelOf(player))==WalkLevel.Upper ? deck : ground;
        }

        internal static bool TwoVisibleSurfaces(Zone zone,int x,int y)
            => zone?.UpperLayout!=null &&
               zone.GetCell(x,y) is { IsVisible:true, Explored:true, IsFoundation:false } &&
               zone.GetCell(x,y,WalkLevel.Upper) is { IsVisible:true, Explored:true };

        // The raised boards project one row north of their ground address.
        // Look and the cutaway must agree even when the player's feet appear
        // to be on the deck. Never infer a bridge through unexplored terrain.
        internal static bool BehindCauseway(Zone zone, Cell cell)
            => zone?.HasCauseway == true && zone.UpperLayout != null
                && cell is { Level: WalkLevel.Ground, IsVisible: true, Explored: true, IsFoundation: false }
                && zone.GetCell(cell.X, cell.Y) == cell && cell.Y + 1 < Zone.Height
                && !zone.UpperLayout.TrySupport(cell.X, cell.Y, out _)
                && !zone.UpperLayout.TryStair(cell.X, cell.Y, out _)
                && TwoVisibleSurfaces(zone, cell.X, cell.Y + 1)
                && zone.UpperLayout.TrySupport(cell.X, cell.Y + 1, out var below) && below == UpperSupport.Span;

        /// <summary>Read the selected surface. Other cursor modes have their own targeting rules.</summary>
        public static LookSnapshot Inspect(Entity player, WorldCursorState cursor)
            => cursor is { Active:true, Mode:WorldCursorMode.Look } && cursor.Zone!=null
                ? BuildSnapshot(player,cursor.Zone,cursor.X,cursor.Y,true,cursor.FocusCell(player)?.Level)
                : null;

        internal static LookSnapshot BuildSnapshot(Entity player, Zone zone, int x, int y, bool includeFishActivity,
            WalkLevel? preference=null)
        {
            if (zone == null || !zone.InBounds(x, y))
            {
                return new LookSnapshot(
                    x,
                    y,
                    "[" + x + "," + y + "] out of bounds",
                    "There is nothing there.",
                    new List<string>(),
                    null,
                    null);
            }

            Cell cell = Surface(player,zone,x,y,preference);
            if (zone.UpperLayout!=null && (cell==null || !cell.IsVisible || !cell.Explored))
                return new LookSnapshot(x,y,$"[{x},{y}] Out of sight","",new List<string>(),null,null);
            Entity primary = cell?.GetTopVisibleObject();

            if (cell == null)
            {
                return new LookSnapshot(
                    x,
                    y,
                    "[" + x + "," + y + "] empty ground",
                    "There is nothing there.",
                    new List<string>(),
                    null,
                    null);
            }

            List<Entity> visibleObjects = GetVisibleObjects(cell);
            // The travel grid is centered on a larger zone. Only the displayed
            // address changes. Targeting and the snapshot keep actual zone cells.
            string address;
            if (WorldMap.IsWorldMapZoneID(zone.ZoneID))
            {
                var (wx, wy) = WorldMap.ZoneCellToWorldCell(x, y);
                address = wx >= 0 ? $"[{wx},{wy}]" : "Map edge";
            }
            else address = $"[{x},{y}]";
            string header = address + " " + (primary != null ? primary.GetDisplayName() : "empty ground");

            string summary = BuildSummary(primary, visibleObjects);
            List<string> details = new List<string>();
            bool upper=cell.Level==WalkLevel.Upper;
            if (zone.UpperLayout!=null)
            {
                bool shared=TwoVisibleSurfaces(zone,x,y);
                bool stairs=zone.UpperLayout.TryStair(x,y,out var other);
                if (BehindCauseway(zone, cell))
                {
                    string place = visibleObjects.Exists(e => e.BlueprintName == "MirePool") ? "Mire by bridge" : "By bridge";
                    header = $"{address} {place} / {primary?.GetDisplayName() ?? "ground"}";
                }
                else if (upper || shared || stairs)
                {
                    bool bank=zone.HasGrainBank || zone.HasGleanbank, crossing=zone.HasCauseway, peat=zone.HasPeatRim;
                    bool salt=zone.HasSaltShelf, copse=zone.HasCopseWalk, knoll=zone.IsCopseKnoll(x,y);
                    string surface=upper ? (salt ? "Salt shelf" : knoll ? "Knoll" : copse ? "Salvage walk" : peat ? "Peat rim" : bank ? "Grain bank" : crossing ? "Causeway" : shared ? "Bridge" : "Court") : (stairs ? "Steps" : copse ? "Shallows" : crossing ? "Under bridge" : "Road");
                    if (crossing && shared && !upper && !stairs && visibleObjects.Exists(e => e.BlueprintName == "MirePool"))
                        surface = "Mire under bridge";
                    string subject=primary?.GetDisplayName() ?? (salt ? "salt limestone" : knoll ? "sedge" : copse ? "split planks" : peat ? "mossy turf" : bank ? "turf" : crossing ? "timber deck" : "limestone");
                    if (stairs && !upper && primary?.HasTag("Terrain")==true) subject=salt ? "rock-cut steps" : bank || crossing || peat || copse ? "timber steps" : "stone stairs";
                    header=$"[{x},{y}] {surface} / {subject}";
                    if (primary==null) summary=salt ? "Sun-baked limestone above the open pan." : copse ? (knoll ? "A dry hump among drowned trunks." : upper ? "Split planks above the shallows." : "The channel continues under the boards.") : peat ? "A dry shelf above the peat cutting." : bank ? "A raised field beside the wagon lane." : crossing ? (upper ? "Dry boards above the mire." : "The boards pass overhead.") : shared ? "The bridge spans the road." : "A raised stone court.";
                    if (zone.HasGreenfold)
                    {
                        bool bare=primary==null || primary.BlueprintName=="OverwritGround";
                        bool bed=upper && CultivatedSoilPart.IsCultivated(zone,cell);
                        string place=stairs ? "Timber steps" : "Green Rim bank";
                        header=$"[{x},{y}] {place} / {(bare ? (bed ? "cultivated soil" : "moss") : primary.GetDisplayName())}";
                        if(bare)summary=stairs ? "Timber steps lead up to the growing beds."
                            : bed ? "The soil here is ready for seed." : "The last roots of the grove hold this bank together.";
                    }
                    if (zone.HasSuncut)
                    {
                        bool bare=primary==null || primary.BlueprintName=="OverwritGround";
                        bool bed=upper && CultivatedSoilPart.IsCultivated(zone,cell);
                        string place=stairs ? "Stone steps" : "Dry Rim terrace";
                        header=$"[{x},{y}] {place} / {(bare ? (bed ? "cultivated soil" : "sandstone") : primary.GetDisplayName())}";
                        if(bare)summary=stairs ? "Stone steps rise to the terrace."
                            : bed ? "A pocket of soil is ready for seed." : "A pale seam runs along the red stone.";
                    }
                    if (zone.HasWayside)
                    {
                        bool bare=primary==null || primary.BlueprintName=="OverwritGround";
                        bool bed=upper && CultivatedSoilPart.IsCultivated(zone,cell);
                        string place=stairs ? "Worn steps" : "Pilgrimage Rim";
                        header=$"[{x},{y}] {place} / {(bare ? (bed ? "cultivated soil" : "turf") : primary.GetDisplayName())}";
                        if(bare)summary=stairs ? "Stone steps lead up from the verge."
                            : bed ? "Soft earth between the stones takes seed." : "Small stones hold the turf along the bend.";
                    }
                    if (zone.HasProducePorch)
                    {
                        bool bare=primary==null || !upper && primary.BlueprintName=="TepuiStone";
                        string place=stairs ? "Market steps" : "West-bank produce porch";
                        header=$"[{x},{y}] {place} / {(bare ? "flagstones" : primary.GetDisplayName())}";
                        if(bare)summary=stairs ? "Pale steps lead between the porch and the west bank."
                            : "The cart lane below leads to Pell's produce counter by the bridge.";
                    }
                    if (zone.HasSkycup)
                    {
                        bool bare=primary==null || !upper && primary.BlueprintName=="TepuiStone";
                        string place=stairs ? "Cut steps" : "Summit shelf";
                        header=$"[{x},{y}] {place} / {(bare ? "quartzite" : primary.GetDisplayName())}";
                        if(bare)summary=stairs ? "Broad steps cut into the summit rock."
                            : ShadePart.CoversFromAbove(zone,cell) ? "A roof shelters the stone here."
                            : "Lichen clings to the rim of the high stone.";
                    }
                    if (zone.HasHeartwood)
                    {
                        bool bare=primary==null || !upper && primary.BlueprintName=="TepuiStone";
                        string place=stairs ? "Cut steps" : "Petrified ridge";
                        header=$"[{x},{y}] {place} / {(bare ? "fossil wood" : primary.GetDisplayName())}";
                        if(bare)summary=stairs ? "Steps cut across the grain lead between the ridge and the slope."
                            : zone.WasWoodDeposit(x,y) ? "A pale scar marks the worked seam."
                            : "Bands of petrified wood run through the stone.";
                    }
                    if (zone.HasSprayfall)
                    {
                        bool log=zone.UpperLayout.TrySupport(x,y,out var kind) && kind==UpperSupport.Span;
                        string place=upper ? (log ? "Fallen trunk" : "Gorge shelf") : stairs ? "Cut steps" : "Under the trunk";
                        bool bare=primary==null || !upper && primary.BlueprintName=="TepuiStone";
                        string material=upper && log ? "split heartwood" : "quartzite";
                        header=$"[{x},{y}] {place} / {(bare ? material : primary.GetDisplayName())}";
                        if(bare) summary=log ? "A split trunk spans the pool. Water moves below the wood."
                            : stairs ? "Worn steps cut into the rock." : "Pale quartz runs through the old stone.";
                    }
                    if (zone.HasWillowbank || zone.HasRushPier)
                    {
                        bool bare=primary==null || !upper && primary.HasTag("Terrain");
                        bool pier=zone.HasRushPier && zone.UpperLayout.TrySupport(x,y,out var support) && support==UpperSupport.Span;
                        string place=pier ? (upper ? "River walk" : "Under the river walk") :
                            !upper ? "River steps" : zone.Haywater==Zone.HaywaterSite.Timber ? "Timber landing" :
                            zone.Haywater==Zone.HaywaterSite.Camp ? "Drovers’ crossing" : "River bank";
                        string material=pier ? (upper ? "planks" : "river margin") : upper ? "turf" : "wood";
                        header=$"[{x},{y}] {place} / {(bare ? material : primary.GetDisplayName())}";
                        if(bare) summary=pier ? (upper ? "Oak planks run out over the shallows." : "A timber walk passes overhead.")
                            : upper ? "Pale seed heads and river stones lie above the wet meadow."
                            : "Short wooden steps lead up from the river meadow.";
                    }
                    if (zone.HasFallowBank)
                    {
                        bool bare=primary==null || !upper && primary.HasTag("Terrain");
                        string place=upper ? "Fallow bank" : "Croft steps";
                        header=$"[{x},{y}] {place} / {(bare ? (upper ? "cut grass" : "wood") : primary.GetDisplayName())}";
                        if(bare) summary=upper ? "Dry straw lies in the turf above the old fields."
                            : "Timber steps lead up from the fallow field.";
                    }
                    if (zone.HasRillway && shared && upper)
                    {
                        header=$"[{x},{y}] Plank crossing / {primary?.GetDisplayName() ?? "oak boards"}";
                        if(primary==null)summary="The boards are pegged to the beams below.";
                    }
                    if (zone.HasMeadowBank)
                    {
                        bool bare=primary==null || !upper && primary.HasTag("Terrain");
                        string place=upper ? "Flower bank" : "Meadow steps";
                        header=$"[{x},{y}] {place} / {(bare ? (upper ? "grass" : "wood") : primary.GetDisplayName())}";
                        if(bare) summary=upper ? "Fine roots bind the turf. Loose petals catch in the grass."
                            : "Broad wooden steps climb the bank.";
                    }
                    if (zone.HasHeadgate)
                    {
                        bool bare=primary==null || primary.HasTag("Terrain");
                        string place=upper ? (zone.IsPackingYard(x,y) ? "Packing yard" : "Hedgebank") : "Oak steps";
                        header=$"[{x},{y}] {place} / {(bare ? (upper ? "turf" : "oak") : primary.GetDisplayName())}";
                        if(bare) summary=upper ? "Roots and woven hazel hold the bank above the field."
                            : "Broad treads lead up from the lane.";
                    }
                    if(zone.HasBridleway)
                    {
                        bool bare=primary==null || primary.HasTag("Terrain");
                        string site=shared ? (upper ? "Crossing" : "Under the crossing") :
                            stairs ? "Steps" : zone.HasHoneyBank ? "Honey bank" : zone.HasWheelYard ? "Carriage stop" :
                            zone.HasLampHouse ? "Lampwell supply court" : zone.HasTrapperLoft ? "Trapper's loft" :
                            zone.HasKitchenWalk ? "Kitchen garden" : "Drovers' yard";
                        string material=zone.HasStoneYard ? "limestone" : stairs || shared ? "oak" : "turf";
                        header=$"[{x},{y}] {site} / {(bare ? material : primary.GetDisplayName())}";
                        if(bare)summary=zone.HasHoneyBank && shared ? (upper ? "Oak boards pass above the hedge and trail." : "Planks cross overhead.") :
                            shared ? (upper ? "A high path crosses the lane." : "The lane continues under the crossing.") :
                            stairs ? "Broad steps lead up to the landing." :
                            zone.HasHoneyBank ? "Clover grows along the edge of the hive beds." :
                            zone.HasLampHouse ? "Oil stains darken the joints between the limestone flags." :
                            zone.HasTrapperLoft ? "Shallow cuts score the stone near the sorting room." :
                            zone.HasWheelYard ? "Cart wheels have worn the limestone smooth." :
                            zone.HasKitchenWalk ? "Thick roots hold the growing beds above the path." :
                            "Sledge runners have scored the paving.";
                    }
                    if(zone.HasWaypost)
                    {
                        bool overLane=zone.UpperLayout.TrySupport(x,y,out var way) && way==UpperSupport.Span;
                        string site=overLane ? (upper ? "High crossing" : "Under the crossing") :
                            stairs ? "Steps" : zone.HasWicketMill ? "Timber yard" : "Roadside infirmary";
                        bool bare=primary==null || primary.HasTag("Terrain");
                        string material=zone.HasWicketMill ? "oak" : "limestone";
                        header=$"[{x},{y}] {site} / {(bare ? material : primary.GetDisplayName())}";
                        if(bare)summary=overLane ? (upper ? "The crossing keeps traffic moving below." : "A sheltered passage under the crossing.")
                            : stairs ? "Recessed steps connect the yard to the road." :
                            zone.HasWicketMill ? "Split oak and hedge trimmings lie pressed into the earth." :
                            "Pale flagstones are worn smooth between the court and the road.";
                    }
                    if(zone.HasFarmstead || zone.HasHeadgate && shared)
                    {
                        bool bridge=zone.UpperLayout.TrySupport(x,y,out var under) && under==UpperSupport.Span;
                        string site=bridge ? (upper ? "Timber crossing" : "Under the crossing") :
                            stairs ? "Farm steps" : zone.Haywater==Zone.HaywaterSite.Mill ? "Mill orchard" :
                            zone.Haywater==Zone.HaywaterSite.Barn ? "Harvest station" :
                            zone.HasBakehouse ? "Orchard kitchen" : "Threshing yard";
                        bool plain=primary==null || primary.HasTag("Terrain");
                        string material=bridge && upper ? "planks" : stairs ? "oak" : "turf";
                        header=$"[{x},{y}] {site} / {(plain ? material : primary.GetDisplayName())}";
                        if(plain) summary=bridge ? (upper ? "Joined planks carry the high route across." : "Timbers cross overhead.")
                            : stairs ? "Broad treads connect the two levels." : "Packed soil behind a low retaining bank.";
                    }
                    if (zone.HasLoamyard)
                    {
                        string place=upper ? "Compost bank" : "Log steps";
                        bool bare=primary==null || primary.HasTag("Terrain");
                        string materialName=upper ? "packed earth" : "wood";
                        header=$"[{x},{y}] {place} / {(bare ? materialName : primary.GetDisplayName())}";
                        if(bare) summary=upper ? "Amber cups grow where the roots bind the soft soil."
                            : "Half logs lead up beside a row of compost.";
                    }
                    if (zone.HasSpringwell)
                    {
                        string place=upper ? zone.SpringBankName(x,y) : "Timber steps";
                        bool bare=primary==null || primary.HasTag("Terrain");
                        string materialName=upper ? (zone.HasSupplyYard ? "planks" : "root mat") : "wood";
                        header=$"[{x},{y}] {place} / {(bare ? materialName : primary.GetDisplayName())}";
                        if(bare && zone.HasSupplyYard) summary=upper ? "Hooped posts support a raised plank floor for supplies."
                            : "Timber steps lead up to the supply yard.";
                        else if(bare) summary=upper ? "Pale roots hold the damp turf together."
                            : "Broad steps climb into the roots beside the grove.";
                    }
                    if (zone.HasSporewalk)
                    {
                        string place=upper ? "Fruiting shelf" : "Timber steps";
                        bool bare=primary==null || primary.HasTag("Terrain");
                        string materialName=upper ? "turf" : "wood";
                        header=$"[{x},{y}] {place} / {(bare ? materialName : primary.GetDisplayName())}";
                        if(bare) summary=upper ? "Fine strands bind the soil along the mushroom wall."
                            : "Timber steps climb the fruiting shelf.";
                    }
                    if (zone.HasMossreach)
                    {
                        bool span=upper && zone.UpperLayout.TrySupport(x,y,out var kind) && kind==UpperSupport.Span;
                        string place=upper ? span ? "Plank crossing" : "Moss bank" : stairs ? "Timber steps" : "Fen";
                        bool bare=primary==null || primary.HasTag("Terrain");
                        string materialName=upper ? span ? "planks" : "moss" : stairs ? "wood" : "water";
                        header=$"[{x},{y}] {place} / {(bare ? materialName : primary.GetDisplayName())}";
                        if(bare) summary=upper ? span ? "Short boards cross the fork." : "Moss binds the roots above the water."
                            : stairs ? "Timber steps rise from the bank." : "Water runs under the planks.";
                    }
                    if (zone.HasDunePass)
                    {
                        string place=upper ? "Dune ridge" : "Sand steps";
                        header=$"[{x},{y}] {place} / {primary?.GetDisplayName() ?? "sand"}";
                        if (primary==null || !upper && primary.HasTag("Terrain"))
                            summary=upper ? "Packed sand above the hollow." : "Steps cut into the windward slope.";
                        if(upper && ShadePart.CanopyLine(zone,cell) is string cloth) details.Add(cloth);
                    }
                    if (zone.HasStrandline)
                    {
                        string place=upper ? (zone.StrandlineKind==1 ? "Old waterline" : "Salt tongue") : "Salt steps";
                        bool bare=primary==null || !upper && primary.HasTag("Terrain");
                        header=$"[{x},{y}] {place} / {(bare ? "salt-cemented sand" : primary.GetDisplayName())}";
                        if(bare) summary=upper ? "A line of pale crystals marks the old shore." : "Worn steps lead up from dry sand.";
                    }
                    if (zone.HasFirebreak)
                    {
                        string place=upper ? "Rock shelf" : "Rock steps";
                        bool bare=primary==null || !upper && primary.HasTag("Terrain");
                        header=$"[{x},{y}] {place} / {(bare ? "ironstone" : primary.GetDisplayName())}";
                        if (bare) summary=upper ? "Bare stone breaks the run of burning brush." : "Climb out of the brush onto bare rock.";
                    }
                    if (zone.HasWaystation)
                    {
                        string place=upper ? zone.IsWaterCourt ? "Water court" : "Freight court" : "Caravan steps";
                        bool paving=primary==null || !upper && primary.HasTag("Terrain");
                        header=$"[{x},{y}] {place} / {(paving ? "sandstone" : primary.GetDisplayName())}";
                        if (paving) summary=upper ? "Sun-fired paving above the caravan road." : "Stone steps climb from the roadside.";
                        if (upper && ShadePart.CanopyLine(zone,cell) is string shadeLine) details.Add(shadeLine);
                    }
                    if (zone.HasPortico && upper)
                    {
                        string place=cell.IsInterior ? "Vault" : "Sun court";
                        header=$"[{x},{y}] {place} / {primary?.GetDisplayName() ?? "sandstone"}";
                        if (primary==null) summary=cell.IsInterior ? "A surviving arch shelters the rear of the court." : "Open paving above the ruined street.";
                        if (cell.IsInterior) details.Add("Shade and overhead cover");
                    }
                    if (includeFishActivity && shared) details.Add(upper ? "Tab  Look below" : "Tab  Look above");
                    if (stairs)
                    {
                        string way=other.y<y ? "north" : other.y>y ? "south" : other.x<x ? "west" : "east";
                        details.Add(upper ? $"Step {way} to descend" : $"Step {way} to climb");
                    }
                }
            }

            // A pending strike must survive the small FOCUS line budget. These
            // readouts independently verify current physical ownership and fog.
            string intent = CombatIntentReadout.ActorLine(primary, zone);
            if (!string.IsNullOrEmpty(intent)) details.Add(intent);
            string threat = CombatIntentReadout.ThreatLine(zone, cell);
            if (!string.IsNullOrEmpty(threat)) details.Add(threat);

            // Detail order = value order, because the sidebar FOCUS panel
            // truncates on a line budget (live finding, 2026-07-19: the
            // Afflicted block was built but the Contents line ate the
            // budget first): vitals, then afflictions, then cell contents,
            // then flags.
            string footing = FirmMirePart.Read(cell, player);
            if (footing != null) details.Add(footing);
            string subjectDetail = BuildPrimaryDetail(player, primary);
            if (!string.IsNullOrEmpty(subjectDetail))
                details.Add(subjectDetail);
            if (CavesOfOoo.Concerns.ConcernWorld.KinNotice(player, primary, zone, cell) is string kin) details.Add(kin);
            // Not a warning, so it comes after the vitals.
            if (string.IsNullOrEmpty(intent) && ActivityReadout.Line(primary, zone) is string activity) details.Add(activity);
            if (HeldPlaceZones.CampAreaLine(player, zone, cell) is string camping) details.Add(camping);
            string road = RoadReadout.Inspect(player, primary, cell);
            if (road != null) details.Add(road);

            // Live afflictions on the hovered target — from CellStatusReadout,
            // the single source of status text for every surface (the 'c'
            // menu reads the same readout, so a frozen viper can no longer
            // show its status in one surface and not the other).
            CellStatusReadout.AppendAfflictionLines(primary, details);
            var fireAnchor = primary == null ? null : zone.GetEntityCell(primary);
            bool currentFireCell = cell.Explored && cell.IsVisible && cell.ParentZone == zone
                && zone.GetCell(cell.X,cell.Y,cell.Level) == cell && primary?.SpatialZone == zone
                && fireAnchor?.ParentZone == zone && zone.GetCell(fireAnchor.X,fireAnchor.Y,fireAnchor.Level) == fireAnchor
                && fireAnchor.Objects.Contains(primary)
                && cell.Occupants.Contains(primary) && primary.GetPart<RenderPart>()?.ParentEntity == primary
                && primary.GetPart<RenderPart>().Visible && primary.GetPart<PhysicsPart>()?.ParentEntity == primary
                && primary.GetPart<PhysicsPart>().InInventory == null && primary.GetPart<PhysicsPart>().Equipped == null;
            bool compactFire = CellStatusReadout.TryFireLines(primary, out var fireFuel, out var fireTurns)
                || CellStatusReadout.TryTorchLines(primary, out fireFuel, out fireTurns, out _);
            if (compactFire)
            {
                if (currentFireCell) { details.Add(fireFuel); details.Add(fireTurns); }
            }
            else
            {
                string fuelDetail = CellStatusReadout.FuelLine(primary);
                if (fuelDetail != null) details.Add(fuelDetail);
            }
            // What the player has already found out about its kind: after what is happening to it now, before what else lies here.
            string seen = CreatureLessons.Seen(player, primary);
            if (seen != null) details.Add("Seen so far: " + seen + ".");

            // Keep attacks, afflictions, the two fire timings and hazards
            // ahead of shelter in the small Look display. Preserve ordinary
            // detail order when there is no visible canopy at this square.
            string ground = upper ? null : CellStatusReadout.GroundLine(zone, cell, includeFishActivity);
            string canopy = upper || compactFire ? null : ShadePart.CanopyLine(zone, cell);
            if (canopy != null)
            {
                if (!string.IsNullOrEmpty(ground)) details.Add(ground);
                details.Add(canopy);
            }

            string rabbits = RabbitWorkReadout.Describe(primary, zone, cell, player, brief: true);
            if (rabbits != null) details.Add(rabbits);
            // A label belongs to the loose item in focus, never to its cell or
            // a bystander. Keep the ordinary name and any warnings above it.
            if (primary?.HasPart<StorageLabelPart>() == true && !primary.HasTag("Creature")
                && primary.GetPart<PhysicsPart>()?.Takeable == true
                && primary.GetPart<DestructiblePart>()?.Gone != true
                && WorldResourceActions.DisclosedGroundOccupant(primary, zone, cell)
                && StorageLabels.MarkText(primary) is string mark && mark.Length > 0)
                details.Add("Label  " + mark);
            string contents = BuildContentsLine(visibleObjects);
            if (!string.IsNullOrEmpty(contents))
                details.Add(contents);

            string flags = BuildFlagsLine(cell);
            if (!string.IsNullOrEmpty(flags))
                details.Add(flags);

            if (canopy == null && !string.IsNullOrEmpty(ground))
                details.Add(ground);

            // Phase 10 — AI goal-stack + last-thought inspector fields. Populated
            // only when the debug toggle is on AND the primary is a Creature with
            // a BrainPart. All three gates must pass or both fields stay null.
            // LookOverlayRenderer / SidebarRenderer treat null as "don't render".
            BuildBrainInspection(primary, out var goalLines, out var lastThought);

            return new LookSnapshot(x, y, header, summary, details, primary, cell,
                goalStackLines: goalLines,
                lastThought: lastThought);
        }

        /// <summary>
        /// Phase 10 — populate goal-stack + last-thought fields for the primary
        /// entity when the inspector toggle is on. Emits goals TOP-DOWN (topmost
        /// / currently-executing first) and collapses consecutive-duplicate
        /// descriptions with <c>xN</c>, matching Qud's <c>GetDebugInternalsEvent</c>
        /// renderer's format.
        ///
        /// Both outs are null when:
        /// - <see cref="AIDebug.AIInspectorEnabled"/> is false, OR
        /// - primary is null / not Creature-tagged, OR
        /// - primary has no <see cref="BrainPart"/>.
        /// </summary>
        private static void BuildBrainInspection(
            Entity primary,
            out List<string> goalLines,
            out string lastThought)
        {
            goalLines = null;
            lastThought = null;

            if (!AIDebug.AIInspectorEnabled) return;
            if (primary == null) return;
            if (!primary.HasTag("Creature")) return;

            var brain = primary.GetPart<BrainPart>();
            if (brain == null) return;

            // LastThought is set even when the goal stack is empty (Brain.Think
            // can be called outside any goal). Use "none" placeholder when null
            // so the sidebar always renders a "Thought:" line instead of
            // silently omitting it when the creature just hasn't thought yet.
            lastThought = string.IsNullOrEmpty(brain.LastThought) ? "none" : brain.LastThought;

            int count = brain.GoalCount;
            if (count == 0) return;

            goalLines = new List<string>(count);
            // Iterate top-down so the first rendered line is what the NPC is
            // currently doing. Indices in BrainPart._goals are bottom-up (0 =
            // oldest), so we start at count-1 and walk down.
            int i = count - 1;
            while (i >= 0)
            {
                var goal = brain.PeekGoalAt(i);
                if (goal == null) { i--; continue; }

                string desc = goal.GetDescription();
                int run = 1;
                while (i - run >= 0)
                {
                    var next = brain.PeekGoalAt(i - run);
                    if (next == null || next.GetDescription() != desc) break;
                    run++;
                }
                goalLines.Add(run > 1 ? desc + " x" + run : desc);
                i -= run;
            }
        }

        private static List<Entity> GetVisibleObjects(Cell cell)
        {
            List<Entity> visible = new List<Entity>();
            if (cell == null)
                return visible;

            for (int i = 0; i < cell.Objects.Count; i++)
            {
                Entity entity = cell.Objects[i];
                RenderPart render = entity?.GetPart<RenderPart>();
                if (render != null && render.Visible)
                    visible.Add(entity);
            }

            return visible;
        }

        private static string BuildSummary(Entity primary, List<Entity> visibleObjects)
        {
            if (primary != null)
            {
                if (visibleObjects.Count <= 1)
                    return "You see " + primary.GetDisplayName() + ".";

                return "You see " + primary.GetDisplayName() + " with " + (visibleObjects.Count - 1) + " other visible object(s).";
            }

            return visibleObjects.Count > 0
                ? "You notice lingering traces here."
                : "You see empty ground.";
        }

        private static string BuildContentsLine(List<Entity> visibleObjects)
        {
            if (visibleObjects == null || visibleObjects.Count == 0)
                return string.Empty;

            StringBuilder sb = new StringBuilder();
            sb.Append("Contents: ");
            for (int i = 0; i < visibleObjects.Count; i++)
            {
                if (i > 0)
                    sb.Append(", ");

                sb.Append(visibleObjects[i].GetDisplayName());
            }

            return sb.ToString();
        }

        private static string BuildPrimaryDetail(Entity player, Entity primary)
        {
            if (primary == null)
                return string.Empty;

            List<string> parts = new List<string>();

            // Shared with the interact menu. Covers structural HP too, so
            // the player can see how much a barrel has left before it
            // breaks — this used to be gated on the Creature tag, which
            // meant objects reported nothing at all.
            string health = HealthReadout.Describe(primary);
            if (health.Length > 0)
                parts.Add(health);

            if (primary.HasTag("Creature") && player != null && primary != player)
                parts.Add(GetRelationLabel(player, primary));

            return parts.Count > 0 ? string.Join(" | ", parts) : string.Empty;
        }

        private static string BuildFlagsLine(Cell cell)
        {
            if (cell == null)
                return string.Empty;

            bool solid = false;
            bool container = false;
            bool stairs = false;
            bool takeable = false;
            for (int i = 0; i < cell.Objects.Count; i++)
            {
                Entity entity = cell.Objects[i];
                if (entity == null)
                    continue;

                if (entity.HasTag("Solid"))
                    solid = true;
                if (entity.GetPart<ContainerPart>() != null)
                    container = true;
                if (entity.GetPart<StairsDownPart>() != null || entity.GetPart<StairsUpPart>() != null)
                    stairs = true;

                PhysicsPart physics = entity.GetPart<PhysicsPart>();
                if (physics != null && physics.Takeable)
                    takeable = true;
            }

            List<string> flags = new List<string>();
            if (solid) flags.Add("solid");
            if (container) flags.Add("container");
            if (stairs) flags.Add("stairs");
            if (takeable) flags.Add("takeable");

            if (flags.Count == 0)
                return string.Empty;

            return "Flags: " + string.Join(", ", flags);
        }

        private static string GetRelationLabel(Entity player, Entity target)
        {
            if (player == null || target == null)
                return "neutral";

            // NoFightGoal (from M2.2 CalmMutation, M2.1 dialogue action, or any
            // future pacification source) takes precedence over the underlying
            // faction stance: the target is behaviorally non-hostile for the
            // goal's duration. Showing "hostile" on a pacified MarlbackScrabbler was the
            // reported bug — the player just cast Calm on it and can visually
            // confirm it's no longer pursuing, yet the readout claimed hostile.
            var brain = target.GetPart<BrainPart>();
            if (brain != null && brain.HasGoal<NoFightGoal>())
                return "pacified";

            if (CavesOfOoo.Concerns.ConcernWorld.BloodPriceTruce(player, target))
                return "debt paid";
            if (FactionManager.IsHostile(player, target))
                return UnderTheClothEffect.Protects(target, player) ? "held by oath" : "hostile";
            if (FactionManager.IsAllied(player, target) || player == target)
                return "friendly";
            return "neutral";
        }
    }
}
