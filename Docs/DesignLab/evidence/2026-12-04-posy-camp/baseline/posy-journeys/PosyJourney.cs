using CavesOfOoo.Core.Inventory.Commands;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Skills;
using CavesOfOoo.Concerns;
using CavesOfOoo.Storylets;

class PosyJourney
{
    static EntityFactory factory;
    static string root = Environment.GetEnvironmentVariable("COO_REPO") + Path.DirectorySeparatorChar;
    static int U(Entity e) => e.GetPart<StackerPart>()?.StackCount ?? 1;
    static string Goods(IEnumerable<Entity> es) => string.Join(",", es.Select(e => e.BlueprintName + "#" + e.ID + "x" + U(e)));
    static GameSessionState Load(string file)
    {
        using var f = File.OpenRead(file);
        using var z = new GZipStream(f, CompressionMode.Decompress);
        using var buf = new MemoryStream();
        z.CopyTo(buf);
        buf.Position = 0;
        var s = GameSessionState.Load(new SaveReader(buf, factory));
        TurnManager.World = s.World;
        NarrativeStatePart.Current = s.World?.GetPart<NarrativeStatePart>();
        s.ZoneManager.SetActiveZone(s.ZoneManager.CachedZones[s.ActiveZoneID]);
        SettlementRuntime.ActiveZone = s.ZoneManager.ActiveZone;
        return s;
    }

    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (_, a) => a.Name.StartsWith("CavesOfOoo,") ? typeof(Entity).Assembly : null;
        factory = new EntityFactory();
        factory.LoadBlueprints(File.ReadAllText(root + "Assets/Resources/Content/Blueprints/Objects.json"));
        LootTableRegistry.Initialize(File.ReadAllText(root + "Assets/Resources/Content/Data/Loot/LootTables.json"));
        SeedPart.Factory = CropSystem.Factory = HarvestablePart.Factory = LoadoutPart.Factory = ContainerPlacementService.Factory = LootDropSystem.Factory = TraderPart.Factory = factory;
        MaterialReactionResolver.Factory = ForgePart.Factory = factory;
        MaterialProcessRegistry.InitializeFromJson(File.ReadAllText(root + "Assets/Resources/Content/Data/MaterialProcesses.json"));
        LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(root + "Assets/Resources/Content/Data/LiquidDefinitions", "*.json").OrderBy(x => x).Select(File.ReadAllText));
        var s = Load(args[0]);
        tm = s.TurnManager;
        p = s.Player;
        m = s.ZoneManager;
        z = m.ActiveZone;
        var inv = p.GetPart<InventoryPart>();
        Console.WriteLine($"start {s.GameID} t{s.TurnManager.TickCount} {z.ZoneID} {loc(p)} hp={p.GetStatValue("Hitpoints")} zoneActors={z.GetReadOnlyEntities().Count} cash={TradeSystem.GetDrams(p)}");
        ConversationActions.Factory = factory;
        StoryletRegistry.LoadAll();
        ConcernRegistry.LoadAll();
        FactionManager.Initialize(File.ReadAllText(root + "Assets/Resources/Content/Data/Factions.json"));
        StoryletPart.Current = s.World.GetPart<StoryletPart>();
        StoryletPart.LocalPlayer = p;
        NarrativeStatePart.Current.RegisterReactor(StoryletPart.Current);
        Console.WriteLine("source_gear=" + Goods(inv.Objects));
        foreach (var zz in m.CachedZones)
        {
            var plants = zz.Value.GetReadOnlyEntities().Where(e => e.BlueprintName == "PitchpodCrop" || e.BlueprintName == "PitchpodSeed" || e.BlueprintName == "PitchpodResin" || e.BlueprintName == "EarlyPitchpod");
            if (plants.Any())
                Console.WriteLine("cached physical " + zz.Key + " " + Goods(plants));
        }

        foreach (var site in BiomeCropPlan.SurfaceSites(m).Where(a => a.SpeciesIndex == 1 && a.Biome == BiomeType.Spread))
        {
            var zz = m.CachedZones.TryGetValue(site.ZoneID, out var found) ? found : null;
            Console.WriteLine("possible outdoor patch " + site.ZoneID + " cached=" + (zz != null) + " plants=" + (zz == null ? "?" : Goods(zz.GetReadOnlyEntities().Where(e => e.HasPart<CropPart>()))));
        }

        foreach (var merchant in z.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>()))
        {
            var resin = TradeSystem.GetTraderStock(merchant).Where(e => e.BlueprintName == "PitchpodSeed" || e.BlueprintName == "PitchpodResin");
            Console.WriteLine("PHYSICAL STOCK " + merchant.GetDisplayName() + "#" + merchant.ID + " " + string.Join(",", resin.Select(e => e.BlueprintName + "#" + e.ID + "/" + Cost(e, p, merchant))));
        }

        foreach (var e in z.GetReadOnlyEntities().Where(e => e.BlueprintName == "Elder"))
            Console.WriteLine("ELDER " + e.ID + " " + loc(e) + " " + e.GetDisplayName());
        var elder = z.GetReadOnlyEntities().Where(e => e.BlueprintName == "Elder").OrderBy(e => SpatialQuery.Distance(z, p, e)).First();
        var pos = z.GetEntityCell(elder);
        Meet(elder);
        FieldOfView.Compute(z, z.GetEntityCell(p).X, z.GetEntityCell(p).Y, 16);
        Console.WriteLine("talk " + ConversationManager.StartConversation(elder, p));
        Console.WriteLine($"elder active={ConversationManager.CurrentConversation?.ID} expected={elder.GetPart<ConversationPart>()?.ConversationID} props=" + string.Join(",", elder.Properties.Select(k => k.Key + "=" + k.Value)) + " context?" + (WorldLocationContext.For(z) == m) + " sameactive?" + (m.ActiveZone == z) + " isActive?" + (SettlementRuntime.ActiveZone == z) + " distance=" + SpatialQuery.Distance(z, p, elder) + " hostile=" + FactionManager.IsHostile(elder, p) + " npcHP=" + elder.GetStatValue("Hitpoints", 0));
        Print();
        if (args.Length == 1)
            return;
        foreach (var x in args.Skip(1))
        {
            if (x == "ripe")
            {
                for (int i = 0; i < 24 && BedPlant.GetPart<CropPart>().GrowthStage < 2; i++)
                {
                    Pay();
                    CropTime.ReconcileZone(z, tm.TickCount);
                }

                CropState();
            }
            else if (x == "lightpack")
            {
                var item = p.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "HandBellows");
                Console.WriteLine("stow held bellows in town at " + loc(p) + " id=" + item.ID + " drop=" + InventorySystem.Drop(p, item, z));
            }
            else if (x == "survey")
            {
                Survey();
            }
            else if (x == "land")
            {
                FieldVisit(5, 9);
            }
            else if (x == "elder")
            {
                Meet(elder);
                ConversationManager.EndConversation();
                ConversationManager.StartConversation(elder, p);
            }
            else if (x == "bed")
            {
                Bed();
            }
            else if (x == "rain")
            {
                Rain();
            }
            else if (x == "sort")
            {
                Sort();
            }
            else if (x == "bench")
            {
                Bench();
            }
            else if (x == "status")
            {
                CropState();
            }
            else if (x.StartsWith("waits"))
            {
                int count = int.Parse(x.Substring(5));
                for (int i = 0; i < count; i++)
                    Pay();
            }
            else if (x == "room")
            {
                var item = p.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "DryKnotflaxChaff");
                Console.WriteLine("store loose chaff " + InventorySystem.Drop(p, item, z) + " item:" + item.ID + " " + loc(p));
            }
            else if (x == "cut")
            {
                Cut(false);
            }
            else if (x == "pick")
            {
                Cut(true);
            }
            else if (x == "town")
            {
                FieldVisit(5, 9);
                Meet(elder);
                ConversationManager.StartConversation(elder, p);
            }
            else if (x == "plant")
            {
                var seed = p.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "PitchpodSeed");
                Act(seed, "PlantSeed", false);
            }
            else if (x.StartsWith("patch"))
            {
                int xx = int.Parse(x.Substring(5));
                FieldVisit(xx, 12);
            }
            else if (x == "talk")
            {
                ConversationManager.EndConversation();
                ConversationManager.StartConversation(elder, p);
            }
            else if (x == "wait")
            {
                Pay();
            }
            else
            {
                var rows = ConversationManager.VisibleChoices.ToList();
                var i = rows.FindIndex(c => c.Text.Contains(x, StringComparison.OrdinalIgnoreCase));
                if (i < 0)
                    throw new Exception("No " + x);
                Console.WriteLine("PRESS " + rows[i].Text);
                ConversationManager.SelectChoice(i);
            }

            Print();
        }

        void Print()
        {
            Console.WriteLine($"t={tm.TickCount} {loc(p)} hp={p.GetStatValue("Hitpoints")} cash={TradeSystem.GetDrams(p)} xp={p.GetStatValue("Experience")} regard={PlayerReputation.Get("BowerFolk")} held={NarrativeStatePart.Current.GetFact("concern.posy.composition.held.done")} reported={NarrativeStatePart.Current.GetFact("concern.posy.composition.reported")}");
            Console.WriteLine("JOURNAL " + string.Join(" | ", RegionalTravelNotes.Read(p)));
            Console.WriteLine("TEXT " + ConversationManager.CurrentText);
            Console.WriteLine("ROWS " + string.Join(" // ", ConversationManager.VisibleChoices.Select(a => a.Text)));
        }
    }

    static void Act(Entity e, string cmd, bool paid = true)
    {
        var rows = WorldInteractionSystem.GatherActions(e, p);
        Console.WriteLine("OFFERS " + e.BlueprintName + "#" + e.ID + " " + string.Join(";", rows.Select(a => a.Command + " " + a.Display)));
        if (!rows.Any(a => a.Command == cmd) || !InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(e, cmd), p, z).Success)
            throw new Exception("refused " + cmd);
        if (paid)
            Pay();
        Console.WriteLine("AFTER " + cmd + " t" + tm.TickCount + " " + Goods(p.GetPart<InventoryPart>().Objects));
    }

    static Entity BedPlant, Frame, BenchObj;
    static void Meet(Entity e)
    {
        for (int i = 0; i < 120 && SpatialQuery.Distance(z, p, e) > 1; i++)
        {
            var dest = z.GetEntityCell(e);
            walkOne = true;
            Walk(dest.X, dest.Y, 1);
            walkOne = false;
        }

        if (SpatialQuery.Distance(z, p, e) > 1)
            throw new Exception("speaker never reached");
    }

    static bool walkOne;
    static void Near(Entity e)
    {
        var pos = z.GetEntityCell(e);
        Walk(pos.X, pos.Y, 1);
        FieldOfView.Compute(z, z.GetEntityCell(p).X, z.GetEntityCell(p).Y, 16);
    }

    static void Survey()
    {
        foreach (var area in m.CachedZones)
        {
            var zz = area.Value;
            var es = zz.GetReadOnlyEntities();
            var beds = es.Where(e => e.HasPart<CultivatedSoilPart>()).Select(e =>
            {
                var c = zz.GetEntityCell(e);
                return c.X + "," + c.Y + " " + string.Join("+", c.Objects.Where(o => o.HasPart<CropPart>()).Select(o => o.BlueprintName));
            }).ToArray();
            var tools = es.Where(e => e.BlueprintName is "WoodenHoe" or "SalvagedTimber" || e.GetPart<ContainerPart>()?.Contents.Any(i => i.BlueprintName is "WoodenHoe" or "SalvagedTimber") == true).ToList();
            if (beds.Length + tools.Count > 0)
                Console.WriteLine("SOIL/STOCK " + area.Key + " cultivated=" + string.Join(";", beds) + " stores " + string.Join(" / ", tools.Select(e => e.BlueprintName + "#" + e.ID + " " + zz.GetEntityPosition(e) + ":" + Goods(e.GetPart<ContainerPart>()?.Contents ?? new List<Entity>()))));
        }

        foreach (var t in z.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>()))
        {
            foreach (var i in TradeSystem.GetTraderStock(t).Where(o => o.BlueprintName is "WoodenHoe" or "SalvagedTimber"))
                Console.WriteLine("TOOL SHOP " + loc(t) + " " + t.GetDisplayName() + " " + i.ID + " " + i.BlueprintName + " x" + U(i) + " one=" + Cost(i, p, t));
        }
    }

    static void CropState()
    {
        var v = BedPlant?.GetPart<CropPart>();
        if (v != null)
            Console.WriteLine($"BED EVENT t={tm.TickCount} planted={BedPlant.ID} currentZone={z.ZoneID} stage={v.GrowthStage} progress={v.TicksInStage} moisture={v.MoistureTicks}");
    }

    static void Bed()
    {
        Frame = z.GetReadOnlyEntities().FirstOrDefault(e => e.HasPart<SortingFramePart>());
        BenchObj = z.GetReadOnlyEntities().FirstOrDefault(e => e.HasPart<SettingBenchPart>());
        if (BenchObj != null)
            Console.WriteLine("FIXTURES bench " + BenchObj.ID + " " + loc(BenchObj) + " frame " + Frame?.ID + " " + loc(Frame));
        var at = z.GetEntityCell(BenchObj ?? p);
        var bed = z.Cells.Cast<Cell>().Where(c => CultivatedSoilPart.IsCultivated(z, c) && c.Objects.Any(e => e.HasTag("Terrain") && e.HasTag("Plantable")) && !c.HasObjectWithPart<CropPart>() && !c.BlocksMovement(p) && !c.IsWall() && !c.Objects.Any(e => e.HasPart<LiquidPoolPart>() || e.HasTag("Creature") && e != p)).OrderBy(c => Math.Max(Math.Abs(c.X - at.X), Math.Abs(c.Y - at.Y))).ThenBy(c => Math.Max(Math.Abs(c.X - z.GetEntityCell(p).X), Math.Abs(c.Y - z.GetEntityCell(p).Y))).First();
        Walk(bed.X, bed.Y, 0);
        var seed = p.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "PitchpodSeed");
        Act(seed, "PlantSeed", false);
        BedPlant = bed.Objects.Single(e => e.BlueprintName == "PitchpodCrop");
        Console.WriteLine("PLANTED " + loc(BedPlant) + " " + Goods(bed.Objects));
        CropState();
    }

    static void Rain()
    {
        var book = p.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "WateringGrimoire");
        var sk = p.GetPart<SkillsPart>();
        if (!sk.HasSkill("Hydromancy_ConjureRain"))
            Act(book, "ReadGrimoire", false);
        var charges = book.GetPart<CavesOfOoo.Core.GrimoireChargePart>();
        int? before = charges?.Charges;
        bool ok = sk.TryRouteSkillCommand("CommandConjureRain", z, new Random(65), 0, 0, z.GetEntityCell(p), null, 3, out var reason);
        Console.WriteLine("CAST " + ok + " result=" + reason + " item=" + book.ID + " charges=" + before + "->" + charges?.Charges);
        if (!ok)
            throw new Exception("no rain");
        Pay();
        CropState();
    }

    static void Sort()
    {
        Frame = z.GetReadOnlyEntities().Single(e => e.HasPart<SortingFramePart>());
        Near(Frame);
        var rows = WorldInteractionSystem.GatherActions(Frame, p);
        Console.WriteLine("SORT MENU " + string.Join(" / ", rows.Select(a => a.Command + " " + a.Display + " " + a.DisabledReason)));
        var q = rows.FirstOrDefault(a => a.Command.StartsWith("SortPiece|") && string.IsNullOrEmpty(a.DisabledReason) && a.Display.Contains("striking"));
        if (q == null)
            throw new Exception("no bright candidate");
        Act(Frame, q.Command);
        Console.WriteLine("FRAME AFTER " + Frame.GetPart<SortingFramePart>().Places + " regard=" + PlayerReputation.Get("BowerFolk"));
    }

    static void Bench()
    {
        BenchObj = z.GetReadOnlyEntities().Single(e => e.HasPart<SettingBenchPart>());
        Near(BenchObj);
        var choices = WorldInteractionSystem.GatherActions(BenchObj, p);
        Console.WriteLine("BENCH " + string.Join(" / ", choices.Select(a => a.Command + " " + a.Display + " " + a.DisabledReason)));
        var q = choices.FirstOrDefault(a => a.Command.Contains("Lacquer", StringComparison.OrdinalIgnoreCase) && a.Display.Contains("cloak") && string.IsNullOrEmpty(a.DisabledReason));
        if (q != null)
        {
            Act(BenchObj, q.Command);
            var worn = p.GetPart<InventoryPart>().EquippedItems.Values.FirstOrDefault(e => e.BlueprintName == "Cloak");
            Console.WriteLine("PAID CLOAK " + worn.ID + " AV=" + worn.GetPart<ArmorPart>().AV + " DV=" + worn.GetPart<ArmorPart>().DV + " cash=" + TradeSystem.GetDrams(p) + " frameRegard=" + PlayerReputation.Get("BowerFolk"));
        }
    }

    static void Cut(bool pick)
    {
        var e = BedPlant ?? z.GetReadOnlyEntities().First(c => c.BlueprintName == "PitchpodCrop" && c.GetPart<CropPart>().GrowthStage == 2);
        var cell = z.GetEntityCell(e);
        Walk(cell.X, cell.Y, 1);
        FieldOfView.Compute(z, z.GetEntityCell(p).X, z.GetEntityCell(p).Y, 16);
        Act(e, pick ? "PickRipeProduce" : "GatherCrop");
        Console.WriteLine("LOOSE " + Goods(cell.Objects));
        if (pick)
        {
            BedPlant = e;
            CropState();
            var resin = cell.Objects.First(o => o.BlueprintName == "PitchpodResin");
            Walk(cell.X, cell.Y, 0);
            if (!InventorySystem.Pickup(p, resin, z))
                throw new Exception("loose resin too heavy");
            Pay();
            Console.WriteLine("Picked actual initial resin " + resin.ID + " stock " + Goods(p.GetPart<InventoryPart>().Objects));
        }

        if (cell.Objects.FirstOrDefault(o => o.BlueprintName == "PitchpodSeed")is Entity seed)
        {
            Walk(cell.X, cell.Y, 0);
            Console.WriteLine("get loose seed " + InventorySystem.Pickup(p, seed, z));
            Pay();
        }
    }

    static void FieldVisit(int xx, int yy)
    {
        ConversationManager.EndConversation();
        var a = WorldMapTraversal.Ascend(p, z, m);
        if (!a.Success)
            throw new Exception(a.ErrorReason);
        z = a.NewZone;
        m.SetActiveZone(z);
        SettlementRuntime.ActiveZone = z;
        var(tx, ty) = WorldMap.WorldCellToZoneCell(xx, yy);
        var c = z.GetEntityCell(p);
        while (c.X != tx || c.Y != ty)
        {
            var res = MovementSystem.TryMoveDetailed(p, z, Math.Sign(tx - c.X), Math.Sign(ty - c.Y));
            if (!res.Moved)
                throw new Exception("atlas movement refused");
            Pay();
            c = z.GetEntityCell(p);
        }

        var d = WorldMapTraversal.Descend(p, z, m);
        if (!d.Success)
            throw new Exception(d.ErrorReason);
        z = d.NewZone;
        m.SetActiveZone(z);
        SettlementRuntime.ActiveZone = z;
        CropTime.ReconcileZone(z, tm.TickCount);
        Console.WriteLine($"visiting {z.ZoneID} t={tm.TickCount} at={loc(p)} hp={p.GetStatValue("Hitpoints")}");
        foreach (var e in z.GetReadOnlyEntities().Where(e => e.HasPart<CropPart>()))
        {
            var crop = e.GetPart<CropPart>();
            Console.WriteLine($"ACTUAL CROP {e.BlueprintName}#{e.ID} {loc(e)} stage={crop.GrowthStage} water={crop.MoistureTicks} steps={crop.TicksPerStage} yield={crop.YieldCount} seed={crop.SeedYieldBlueprint}x{crop.SeedYieldCount}");
        }
    }

    static int Cost(Entity e, Entity buyer, Entity seller)
    {
        var q = new BarterDeal(buyer, seller);
        q.SetTake(e, 1);
        return q.DramsFromPlayer;
    }

    static void Pay()
    {
        tm.EndTurn(p, z);
        if (tm.ProcessUntilPlayerTurn() != p)
            throw new Exception("player turn lost");
    }

    static TurnManager tm;
    static Entity p;
    static Zone z;
    static OverworldZoneManager m;
    static int moves, retry;
    static string loc(Entity e) => z.GetEntityPosition(e).ToString();
    static void Walk(int x, int y, int reach)
    {
        var from = z.GetEntityCell(p);
        var visits = new Queue<Cell>();
        var parent = new Dictionary<Cell, Cell>();
        visits.Enqueue(from);
        parent[from] = null;
        Cell goal = null;
        while (visits.Count > 0)
        {
            var a = visits.Dequeue();
            if (Math.Max(Math.Abs(x - a.X), Math.Abs(y - a.Y)) <= reach)
            {
                goal = a;
                break;
            }

            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var b = z.GetCell(a.X + dx, a.Y + dy);
                    if (b == null || parent.ContainsKey(b) || (b.IsWall() || b.BlocksMovement(p)) && !b.Objects.Any(it => it.GetPart<DoorPart>()?.IsOpen == false) || b.Objects.Any(e => e.HasPart<LiquidPoolPart>() || e.HasTag("Creature") && e != p))
                        continue;
                    parent[b] = a;
                    visits.Enqueue(b);
                }
        }

        if (goal == null)
        {
            Console.WriteLine("blocked stance " + loc(p) + " target " + x + "," + y + " neighbors " + string.Join(";", Enumerable.Range(0, 9).Select(i =>
            {
                var n = z.GetCell(from.X + i % 3 - 1, from.Y + i / 3 - 1);
                return n == null ? "edge" : Goods(n.Objects);
            })));
            if (walkOne)
            {
                Pay();
                return;
            }

            if (++retry < 12)
            {
                Pay();
                Walk(x, y, reach);
                return;
            }

            throw new Exception("no route to " + x + "," + y);
        }

        var path = new Stack<Cell>();
        for (var b = goal; b != from; b = parent[b])
            path.Push(b);
        int n = path.Count;
        foreach (var b in path)
        {
            var a = z.GetEntityCell(p);
            var door = b.Objects.FirstOrDefault(it => it.GetPart<DoorPart>()?.IsOpen == false);
            if (door != null)
            {
                FieldOfView.Compute(z, a.X, a.Y, 16);
                Act(door, "OpenDoor");
            }

            var r = MovementSystem.TryMoveDetailed(p, z, b.X - a.X, b.Y - a.Y);
            if (!r.Moved)
            {
                if (walkOne)
                {
                    Pay();
                    return;
                }

                if (++retry > 12)
                    throw new Exception("blocked " + a.X + "," + a.Y + " -> " + b.X + "," + b.Y);
                Walk(x, y, reach);
                return;
            }

            moves++;
            Pay();
            if (walkOne)
                return;
        }

        Console.WriteLine("walk " + z.ZoneID + " " + from.X + "," + from.Y + " -> " + loc(p) + " steps=" + n);
    }
}
