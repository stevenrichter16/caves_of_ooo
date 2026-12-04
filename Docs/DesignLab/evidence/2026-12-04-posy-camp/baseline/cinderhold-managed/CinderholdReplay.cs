using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

partial class Purchase
{
    static EntityFactory factory;
    static string root = (Environment.GetEnvironmentVariable("COO_REPO") ?? throw new InvalidOperationException("Set COO_REPO to the game checkout.")) + "/";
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
        PackableFixtureRegistry.InitializeFromJson(File.ReadAllText(root + "Assets/Resources/Content/Data/PackableFixtures.json"));
        InstallationRegistry.InitializeFromJson(File.ReadAllText(root + "Assets/Resources/Content/Data/Installations.json"));
        AlchemyStillPart.Factory = factory;
        var s = Load(args[0]);
        tm = s.TurnManager;
        p = s.Player;
        m = s.ZoneManager;
        z = m.ActiveZone;
        var inv = p.GetPart<InventoryPart>();
        Console.WriteLine($"start {s.GameID} t{s.TurnManager.TickCount} {z.ZoneID} {loc(p)} hp={p.GetStatValue("Hitpoints")} zoneActors={z.GetReadOnlyEntities().Count} cash={TradeSystem.GetDrams(p)}");
        string zoneId = args[1] == "Cinderhold" ? "Overworld.6.6.0" : "Overworld.15.6.0";
        var target = args[2];
        Console.WriteLine("SOURCE " + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(args[0]))).ToLower() + " cached town " + m.CachedZones.ContainsKey(zoneId) + " pack " + Goods(inv.Objects));
        if (z.ZoneID != zoneId)
            throw new InvalidOperationException("Expected original Cinderhold arrival");
        var sellers = z.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>()).ToArray();
        if (target != "direct")
        {
            Trial(s, target);
            return;
        }

        if (target == "direct")
        {
            ConcernRegistry.LoadAll();
            StoryletPart.LocalPlayer = p;
            StoryletPart.Current = s.World.GetPart<StoryletPart>();
            var elder = z.GetReadOnlyEntities().First(e => e.BlueprintName == "Elder");
            void To(Entity e)
            {
                var c = z.GetEntityCell(e);
                Walk(c.X, c.Y, 1);
                FieldOfView.Compute(z, z.GetEntityCell(p).X, z.GetEntityCell(p).Y, 12);
            }

            string id = "cinderhold.pump";
            var cdef = ConcernRegistry.Get(id);
            Console.WriteLine("elder " + elder.ID + " grid=" + loc(elder) + " state=" + ConcernConversation.StateOf(cdef, elder, p));
            To(elder);
            Console.WriteLine("accept=" + ConcernConversation.Accept(elder, p, id) + " along=" + ConcernConversation.StateOf(cdef, elder, p));
            var crate = z.GetReadOnlyEntities().Single(e => e.ID == "18884");
            To(crate);
            var free = crate.GetPart<ContainerPart>().Contents.Single(i => i.BlueprintName == "IronSpikeComponent");
            Console.WriteLine("SPARE " + free.ID + " get=" + InventorySystem.TakeFromContainer(p, crate, free));
            var smith = sellers.First(o => o.ID == "20417");
            To(smith);
            var deal = new BarterDeal(p, smith);
            var take = TradeSystem.GetTraderStock(smith);
            deal.SetTake(take.First(i => i.BlueprintName == "OakHaftComponent"), 1);
            deal.SetTake(take.First(i => i.BlueprintName == "LeatherBindingComponent"), 1);
            deal.SetGive(inv.Objects.Single(i => i.ID == "15138"), 1);
            Console.WriteLine("smith give=" + deal.GiveValue + " want=" + deal.TakeValue + " refuse=" + deal.Refusal());
            if (!Barter.TryDeal(deal, out var problem))
                throw new Exception("smith " + problem);
            Console.WriteLine("postsmith cash=" + TradeSystem.GetDrams(p) + " stock=" + Goods(inv.Objects));
            var tinker = sellers.Single(e => e.ID == "20490");
            To(tinker);
            deal = new BarterDeal(p, tinker);
            deal.SetTake(TradeSystem.GetTraderStock(tinker).Single(i => i.ID == "20491"), 1);
            Console.WriteLine("tinker want=" + deal.TakeValue + " refuse=" + deal.Refusal());
            if (!Barter.TryDeal(deal, out problem))
                throw new Exception(problem);
            var pump = z.GetReadOnlyEntities().Single(e => e.GetPart<PlaceSiteObjectPart>()?.SiteId == "Pump");
            To(pump);
            var rows = WorldInteractionSystem.GatherCellActions(pump, z.GetEntityCell(pump), p);
            foreach (var row in rows.Where(x => x.Name.Contains("Repair") || x.Name.Contains("Mend")))
                Console.WriteLine("site " + row.Name + " " + row.Command + " " + row.DisabledReason);
            var mend = rows.Single(a => a.Command == "PlaceSiteRepair|Lasting" && !a.IsDisabled);
            Console.WriteLine("mend " + InventorySystem.PerformAction(p, pump, mend.Command, z) + " wallet=" + TradeSystem.GetDrams(p));
            tm.EndTurn(p, z);
            StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);
            To(elder);
            Console.WriteLine("report state=" + ConcernConversation.StateOf(cdef, elder, p) + " command=" + ConcernConversation.Report(elder, p, id) + " wallet=" + TradeSystem.GetDrams(p) + " xp=" + p.GetStatValue("Experience") + " moves=" + moves);
            Console.WriteLine("post " + Goods(inv.Objects));
            return;
        }
    }

    static TurnManager tm;
    static Entity p;
    static Zone z;
    static OverworldZoneManager m;
    static int moves;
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
                    if (b == null || parent.ContainsKey(b) || b.IsWall() || b.BlocksMovement(p) || b.Objects.Any(e => e.HasPart<LiquidPoolPart>() || e.HasTag("Creature") && e != p))
                        continue;
                    parent[b] = a;
                    visits.Enqueue(b);
                }
        }

        if (goal == null)
            throw new Exception("no route to " + x + "," + y);
        var path = new Stack<Cell>();
        for (var b = goal; b != from; b = parent[b])
            path.Push(b);
        int n = path.Count;
        foreach (var b in path)
        {
            var a = z.GetEntityCell(p);
            var r = MovementSystem.TryMoveDetailed(p, z, b.X - a.X, b.Y - a.Y);
            if (!r.Moved)
                throw new Exception("blocked " + a.X + "," + a.Y + " -> " + b.X + "," + b.Y);
            moves++;
            tm.EndTurn(p, z);
        }

        Console.WriteLine("walk " + z.ZoneID + " " + from.X + "," + from.Y + " -> " + loc(p) + " steps=" + n);
    }
}

partial class Purchase
{
    static int atlas;
    static void Check(bool success, string name)
    {
        Console.WriteLine((success ? "OK " : "FAIL ") + name);
        if (!success)
            throw new Exception(name);
    }

    static void V()
    {
        var at = z.GetEntityCell(p);
        FieldOfView.Compute(z, at.X, at.Y, 14);
    }

    static void Near(Entity e)
    {
        var c = z.GetEntityCell(e);
        Walk(c.X, c.Y, 1);
        V();
    }

    static void Travel(int wx, int wy)
    {
        void Vertical(bool down)
        {
            var result = WorldMapTraversal.TryWorldMapVertical(p, z, down, m);
            Check(result.Success, (down ? "descend " : "ascend ") + z.ZoneID);
            z = result.NewZone;
            m.SetActiveZone(z);
            SettlementRuntime.ActiveZone = z;
            V();
        }

        Vertical(false);
        var target = WorldMap.WorldCellToZoneCell(wx, wy);
        while (z.GetEntityPosition(p) != target)
        {
            var at = z.GetEntityPosition(p);
            var movement = MovementSystem.TryMoveDetailed(p, z, Math.Sign(target.Item1 - at.x), Math.Sign(target.Item2 - at.y));
            Check(movement.Moved, "atlas " + at + " -> " + z.GetEntityPosition(p));
            tm.EndTurn(p, z);
            atlas++;
        }

        Vertical(true);
        Console.WriteLine("arrived " + z.ZoneID + " " + loc(p));
    }

    static List<InventoryAction> Rows(Entity e)
    {
        return z.GetEntityCell(e) != null ? WorldInteractionSystem.GatherCellActions(e, z.GetEntityCell(e), p).ToList() : InventorySystem.GetActions(p, e).ToList();
    }

    static void Do(Entity owner, Func<InventoryAction, bool> match, string reason)
    {
        var rows = Rows(owner);
        var a = rows.FirstOrDefault(r => !r.IsDisabled && match(r));
        if (a == null)
            throw new Exception(reason + " no offered row: " + string.Join(";", rows.Select(x => x.Name + "=" + x.Command + "/" + x.DisabledReason)));
        Check(InventorySystem.PerformAction(p, a.Via ?? owner, a.Command, z), reason + " " + a.Display + " " + a.Command);
    }

    static void Trial(GameSessionState state, string variant)
    {
        typeof(TurnManager).GetMethod("Activate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(tm, null);
        var bag = p.GetPart<InventoryPart>();
        Entity Kit(string key) => bag.Objects.Single(e => e.ID == key);
        var still = Kit("15138");
        var brace = Kit("15194");
        var oil = Kit("9873").GetPart<LiquidVesselPart>();
        var brine = Kit("10242").GetPart<LiquidVesselPart>();
        var torch = bag.Objects.Single(e => e.BlueprintName == "Torch");
        int Clay() => bag.Objects.Where(e => e.BlueprintName == "FireClay" || e.BlueprintName == "PreparedLiningClay").Sum(U);
        string State() => $"money={TradeSystem.GetDrams(p)} clay={Clay()} oil={oil.Volume} brine={brine.Volume} torchFuel={torch.GetPart<FuelPart>().FuelMass:R} hp={p.GetStatValue("Hitpoints")} level={p.GetStatValue("Level")} xp={p.GetStatValue("Experience")} equipped/packed-still={bag.Contains(still)} packed-intake={bag.Contains(brace)} localSteps={moves} atlasSteps={atlas} tick={tm.TickCount} rotChoirStanding={PlayerReputation.Get("RotChoir")}";
        ConcernRegistry.LoadAll();
        StoryletPart.LocalPlayer = p;
        StoryletPart.Current = state.World.GetPart<StoryletPart>();
        string id = "cinderhold.pump";
        var def = ConcernRegistry.Get(id);
        var elder = z.GetReadOnlyEntities().First(e => e.BlueprintName == "Elder");
        Near(elder);
        Console.WriteLine("source elder " + elder.ID + " " + loc(elder) + " bill " + def.Approaches[2].Label + " " + State());
        Check(ConcernConversation.Accept(elder, p, id) == null, "accept town concern " + ConcernConversation.StateOf(def, elder, p));
        if (variant.StartsWith("camp"))
        {
            var provision = z.GetReadOnlyEntities().Single(e => e.ID == "20403");
            Near(provision);
            var spare = provision.GetPart<ContainerPart>().Contents.Single(e => e.ID == "20406");
            Check(InventorySystem.TakeFromContainer(p, provision, spare), "retrieve existing spare torch " + spare.ID + " lit=" + spare.GetPart<LightSourcePart>().Enabled + " fuel=" + spare.GetPart<FuelPart>().FuelMass);
            if (variant == "camp")
            {
                Check(InventorySystem.Drop(p, torch, z), "drop lit original");
                V();
                // Ignite the public torch from the traveller's actual flame before extinguishing the original.
                if (!spare.GetPart<LightSourcePart>().Enabled)
                {
                    Check(InventorySystem.Drop(p, spare, z), "drop spare beside original");
                    V();
                    Do(spare, a => a.Command == TorchLightPart.LightCommand, "light spare at original");
                    Check(InventorySystem.Pickup(p, spare, z), "pack spare");
                }

                Do(torch, a => a.Command == TorchLightPart.ExtinguishCommand, "extinguish original");
                Check(InventorySystem.Pickup(p, torch, z), "pick up original");
                Do(Kit("9873"), a => a.Command.StartsWith("RefuelVesselTorch|9873|" + torch.ID + "|"), "spend real tray oil");
                Check(InventorySystem.Drop(p, spare, z) && InventorySystem.Drop(p, torch, z), "place two torches");
                V();
                Do(torch, a => a.Command == TorchLightPart.LightCommand, "relight original at spare");
                Check(InventorySystem.Pickup(p, spare, z) && InventorySystem.Pickup(p, torch, z), "repack real torches");
                Console.WriteLine("supply " + State());
            }

            var heat = variant == "camp" ? torch : spare;
            Console.WriteLine("active heat " + heat.ID + " " + heat.GetPart<FuelPart>().FuelMass);
            Travel(12, 2);
            var origin = z.GetEntityPosition(p);
            var batch = new PlacementCheck.PlacementBatch(m, z);
            var bc = PackableFixtureRegistry.Get(brace.GetPart<PackableFixturePart>().Kind).Spec;
            var sc = PackableFixtureRegistry.Get(still.GetPart<PackableFixturePart>().Kind).Spec;
            var pools = z.GetReadOnlyEntities().Where(e => e.BlueprintName == "MirePool" && e.GetPart<LiquidPoolPart>()is { LiquidId: "bog-mire", Volume: 60 }).Select(e => (p: e, c: z.GetEntityPosition(e))).Where(a => a.c.x >= 3 && a.c.x < 77 && a.c.y >= 3 && a.c.y < 21).Where(a => batch.Evaluate(a.c.x, a.c.y + 1, bc, brace).Ok && batch.Evaluate(a.c.x + 1, a.c.y + 2, sc, still).Ok && new[] { (a.c.x, a.c.y + 2), (a.c.x + 1, a.c.y + 1) }.All(t => z.GetCell(t.Item1, t.Item2).IsPassable() && !PlacementCheck.Hazard(z, z.GetCell(t.Item1, t.Item2)))).OrderBy(a => Math.Max(Math.Abs(a.c.x - origin.x), Math.Abs(a.c.y + 2 - origin.y))).ToArray();
            Console.WriteLine("actual suitable source choices " + pools.Length);
            var bank = pools.First();
            int fx = bank.c.x, fy = bank.c.y + 2;
            var source = bank.p;
            Walk(fx, fy, 0);
            V();
            Do(still, a => a.Name == "SetDownFixture" && a.ActsOnCell(fx + 1, fy), "install existing still");
            Do(brace, a => a.Name == "SetDownFixture" && a.ActsOnCell(fx, fy - 1), "install original intake");
            Check(InventorySystem.Drop(p, heat, z), "drop heat on dry bank");
            V();
            for (int stroke = 0; stroke < 2; stroke++)
            {
                Do(brace, a => a.Command.StartsWith("PumpLiquid|" + source.ID + "|" + (fx + 1) + "|" + (fy - 1) + "|"), "pump real source " + loc(source));
                for (int fire = 0; fire < 2; fire++)
                    Do(still, a => a.Command.StartsWith("BakeSurfaceClay|"), "fire surface mire");
                Console.WriteLine("batch " + stroke + " source remains " + source.GetPart<LiquidPoolPart>().Volume + " " + State());
            }

            Check(InventorySystem.Pickup(p, heat, z), "pick up torch from camp, fuel=" + heat.GetPart<FuelPart>().FuelMass);
            Do(brace, a => a.Name == "PackUpCamp", "pack existing fittings");
            Travel(6, 6);
        }
        else
        {
            Travel(3, 6);
            if (variant == "keeper")
            {
                var keeper = z.GetReadOnlyEntities().Single(e => e.ID == "morrowfast-owner:keeper-supply-chest");
                Near(keeper);
                var unit = keeper.GetPart<ContainerPart>().Contents.Single(i => i.BlueprintName == "FireClay");
                bool taken = InventorySystem.TakeFromContainer(p, keeper, unit);
                Console.WriteLine("keeper chest " + keeper.ID + " owned=" + keeper.HasTag("Owned") + " row=" + string.Join(";", Rows(keeper).Select(r => r.Display)) + " succeeded=" + taken + " " + State());
            }

            var orrit = z.GetReadOnlyEntities().Single(e => e.ID == "morrowfast-owner:southwest-craftsperson");
            Near(orrit);
            var deal = new BarterDeal(p, orrit);
            var shelf = TradeSystem.GetTraderStock(orrit);
            var item = shelf.Single(i => i.BlueprintName == "FireClay");
            int qty = 4 - Clay();
            Check(deal.SetTake(item, qty), "select " + qty + " " + item.BlueprintName + "#" + item.ID + " actual quote " + deal.TakeValue + " vs starting drams " + TradeSystem.GetDrams(p));
            Console.WriteLine("Orrit " + loc(orrit) + " before shelf " + U(item) + " refusal " + deal.Refusal());
            Check(Barter.TryDeal(deal, out var error), "pay Orrit " + error);
            Console.WriteLine("purchased " + State());
            Travel(6, 6);
        }

        Near(elder);
        Check(Clay() == 4, "four actual carried measures");
        Check(ConversationManager.StartConversation(elder, p), "start real elder conversation");
        Check(ConcernConversation.Open(elder, p, "status|" + id) == null, "open status");
        ConversationManager.RefreshVisibleChoices();
        var vs = ConversationManager.VisibleChoices.ToList();
        int index = vs.FindIndex(c => c.Actions?.Any(a => a.Key == ConcernConversation.MaterialSupplyAction) == true);
        Check(index >= 0, "offered material handover");
        Check(ConversationManager.SelectChoice(index), "hand bill over through live conversation");
        ConversationManager.EndConversation();
        Check(Clay() == 0, "four surrendered");
        StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);
        Check(m.SettlementManager.HasCondition(z.ZoneID, "Cinderhold.Sealed"), "Cinderhold.Sealed in its actual settlement");
        Console.WriteLine("before reward " + State() + " story=" + ConcernConversation.StateOf(def, elder, p));
        Check(ConcernConversation.Report(elder, p, id) == null, "report work and collect fifty");
        Console.WriteLine("finished " + State() + " story=" + ConcernConversation.StateOf(def, elder, p) + " pack=" + Goods(bag.Objects));
    }
}
