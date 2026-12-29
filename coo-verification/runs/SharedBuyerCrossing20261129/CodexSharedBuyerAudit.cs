using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexSharedBuyerAudit
{
    const string Work = "/Users/steven/coo-verification/runs/SharedBuyerCrossing20261129";
    const string Project = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Start = "/Users/steven/coo-verification/runs/GleanersPaidBuyer20261129/archives/Booked/" + Game;
    const BindingFlags StaticInternal = BindingFlags.NonPublic | BindingFlags.Static;
    static readonly MethodInfo Find = typeof(LocalPorterPart).GetMethod("RouteToCell", StaticInternal);

    static void Check(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException(reason);
    }
    static EntityFactory Factory()
    {
        Check(Application.isBatchMode && Application.dataPath == Project, "Wrong editor");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        return factory;
    }
    static List<Cell> PathFor(Zone zone, Entity walker, Entity destination, Cell start = null, bool exact = false)
    {
        var target = zone.GetEntityCell(destination);
        if (exact)
            return (List<Cell>)typeof(LocalPorterPart).GetMethod("RouteToExactCell", StaticInternal)
                .Invoke(null, new object[] { walker, target, zone, 32, start });
        return (List<Cell>)Find.Invoke(null, new object[] { walker, target, zone, null, start });
    }
    static bool Crosses(List<Cell> route) => route?.Any(cell => cell.X == 28 && cell.Y == 17) == true;
    static object Walk(List<Cell> route) => route?.Select(cell => new[] { cell.X, cell.Y }).ToArray();
    static object At(Zone zone, Entity e) => zone.GetEntityCell(e) is Cell cell ? new[] { cell.X, cell.Y } : null;
    static void Save(GameSessionState state, string name)
    {
        var destination = Path.Combine(Work, name, Game);
        Directory.CreateDirectory(destination);
        foreach (string file in new[] { "Quick.json", "Quick.json.bak" })
            File.Copy(Path.Combine(Start, file), Path.Combine(destination, file), true);
        using (var stream = File.Create(Path.Combine(destination, "Quick.sav.gz")))
        using (var gzip = new GZipStream(stream, CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.Copy(Path.Combine(destination, "Quick.sav.gz"), Path.Combine(destination, "Quick.sav.gz.bak"), true);
    }
    static void Report(string name, object payload) =>
        File.WriteAllText(Path.Combine(Work, name + ".json"), JsonConvert.SerializeObject(payload, Formatting.Indented));

    public static void Prepare()
    {
        var factory = Factory();
        var state = SaveGameService.LoadState(Path.Combine(Start, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        Entity ID(string id) => zone.GetReadOnlyEntities().Single(e => e.ID == id);
        Check(zone.ZoneID == "Overworld.11.10.0" && state.TurnManager.TickCount == 1070, "Unexpected start");
        var wellPost = ID("2696");
        var order = wellPost.GetPart<GleanersClayBuyerPart>();
        Check(order.Phase == GleanersClayPurchasePhase.Collecting && order.Escrow == 16, "Expected a real paid well booking");
        var wellBuyer = order.Buyer;
        var wall = ID("2692");
        var wallAt = zone.GetEntityPosition(wall);
        Check(wallAt == (28,17), "Wrong crossing");
        int wallHP = wall.GetPart<DestructiblePart>().HP;
        wall.GetPart<DestructiblePart>().HP = 1;
        var interfering = zone.GetReadOnlyEntities().Where(e => e.HasTag("Creature") && e != state.Player
            && e != wellBuyer && (FactionManager.IsHostile(e, state.Player) || FactionManager.IsHostile(e, wellBuyer)))
            .ToArray();
        var publicPorter = wellPost.GetPart<LocalPorterLedgerPart>().Worker;
        // The archive also holds an unrelated player-paid freight. It remains a
        // control; its carrier is not one of the two buyers measured here.
        foreach (var entity in interfering)
        {
            state.TurnManager.RemoveEntity(entity);
            zone.RemoveEntity(entity);
        }
        wellBuyer.GetPart<BrainPart>().Target = null;
        wellBuyer.GetPart<BrainPart>().ClearGoals();

        bool Vacant(int x, int y) => zone.GetCell(x,y) is Cell cell && !cell.BlocksMovement()
            && zone.TileState.Get(x,y)?.IsEmpty != false && !cell.Objects.Any(e => e.HasTag("Creature"));
        var cook = factory.CreateEntity("SpreadWaysideCook");
        cook.GetPart<RenderPart>().DisplayName = "Orven Kett, wayside cook";
        var marker = factory.CreateEntity("WaysideClayLoadingMarker");
        var worker = factory.CreateEntity("WaysideClayPorter");
        var sponsor = factory.CreateEntity("WaysideClaySupplier");
        var shelf = factory.CreateEntity("WaysideClayReceivingShelf");
        var box = factory.CreateEntity("LiningClayParcel");
        var clay = factory.CreateEntity("PreparedLiningClay");
        clay.GetPart<StackerPart>().StackCount = 2;
        Check(box.GetPart<ContainerPart>().AddItem(clay), "Could not pack two ordinary measures");
        var ledger = marker.GetPart<LocalPorterLedgerPart>();
        ledger.Worker = worker; ledger.Box = box; ledger.Shelf = shelf;
        var role = worker.GetPart<LocalPorterPart>();
        role.Ledger = marker;
        sponsor.GetPart<LocalShipmentSponsorPart>().Ledger = marker;
        shelf.AddPart(new LocalShipmentReceiverPart { Ledger = marker, Merchant = cook, Sponsor = sponsor, FirstMeasure = clay });
        box.AddPart(new LocalPorterReservationPart { Ledger = marker });
        TradeSystem.SetDrams(sponsor, 8);
        var originalPlayer = zone.GetEntityPosition(state.Player);
        Check(originalPlayer == (28,19) && zone.MoveEntity(state.Player,29,21), "Could not plan with the player out of the way");
        var sites = new[] {
            (wx: 28, wy: 20, px: 28, py: 21, sx: 27, sy: 21),
            (wx: 27, wy: 21, px: 28, py: 21, sx: 27, sy: 20),
            (wx: 28, wy: 21, px: 27, py: 21, sx: 29, sy: 20),
            (wx: 29, wy: 20, px: 28, py: 20, sx: 28, sy: 21),
            (wx: 26, wy: 19, px: 26, py: 20, sx: 25, sy: 19),
            (wx: 27, wy: 20, px: 27, py: 21, sx: 26, sy: 20),
            (wx: 26, wy: 20, px: 26, py: 21, sx: 25, sy: 20),
            (wx: 30, wy: 20, px: 30, py: 21, sx: 31, sy: 20),
            (wx: 27, wy: 19, px: 27, py: 20, sx: 26, sy: 19),
            (wx: 26, wy: 21, px: 26, py: 22, sx: 25, sy: 21),
        };
        var ends = new[] {
            (x: 36,y: 10), (x: 37,y: 10), (x: 36,y: 12), (x: 35,y: 10),
            (x: 35,y: 12), (x: 39,y: 11), (x: 40,y: 12), (x: 39,y: 7),
            (x: 38,y: 8), (x: 36,y: 8), (x: 32,y: 12), (x: 36,y: 14),
        };
        List<Cell> before = null, after = null, wellBefore = null, wellAfter = null;
        var stance = order.HasPickupStance ? zone.GetCell(order.PickupX, order.PickupY) : zone.GetCell(28,18);
        var fromWell = zone.GetEntityCell(wellBuyer);
        // The elder archive predates explicit pickup stances. The runtime picks
        // the adjacent approach itself in that case.
        List<Cell> WellReturn() =>
            (List<Cell>)typeof(LocalPorterPart).GetMethod("RouteToExactCell", StaticInternal)
                .Invoke(null, new object[] { wellBuyer, fromWell, zone, 32, stance });
        var added = new[] { worker, sponsor, marker, box, shelf, cook };
        var attempts = new List<object>();
        Report("grid", Enumerable.Range(0, Zone.Height).Select(y =>
            new string(Enumerable.Range(0, Zone.Width).Select(x => {
                var cell = zone.GetCell(x,y);
                return cell.Objects.Any(e=>e.HasTag("Creature")) ? '@' :
                    cell.BlocksMovement() ? '#' : (Vacant(x,y) ? '.' : '~');
            }).ToArray())));
        bool ready = false;
        foreach (var site in sites)
        {
            if (ready) break;
            if (!Vacant(site.wx, site.wy) || !Vacant(site.sx, site.sy) || !Vacant(site.px, site.py)) continue;
            foreach (var end in ends)
            {
                if (!Vacant(end.x,end.y) || !Vacant(end.x+1,end.y)) continue;
                Check(zone.AddEntity(worker, site.wx, site.wy) && zone.AddEntity(sponsor, site.sx, site.sy)
                  && zone.AddEntity(marker, site.px, site.py) && zone.AddEntity(box, site.px, site.py)
                  && zone.AddEntity(shelf,end.x,end.y) && zone.AddEntity(cook,end.x+1,end.y), "placement failed");
                bool quoted = role.TryQuote(sponsor, box, shelf, zone, out var quote, out var why);
                before = quoted ? quote.Steps.ToList() : null;
                wellBefore = WellReturn();
                Check(zone.RemoveEntity(wall), "could not temporarily open");
                try
                {
                    bool open = role.TryQuote(sponsor, box, shelf, zone, out var direct, out var whyOpen);
                    after = open ? direct.Steps.ToList() : null;
                    wellAfter = WellReturn();
                    attempts.Add(new { site, end, why, whyOpen, before = before?.Count, after = after?.Count, 
                        porterUses = Crosses(after), wellBefore = wellBefore?.Count, wellAfter = wellAfter?.Count,
                        wellUses = Crosses(wellAfter), stance = new[] {stance.X, stance.Y} });
                    ready = site.wx == 28 && before != null && Crosses(after) && before.Count > after.Count &&
                        wellBefore != null && Crosses(wellAfter) && wellBefore.Count > wellAfter.Count;
                }
                finally { Check(zone.AddEntity(wall,28,17), "could not put wall back"); }
                if (ready) break;
                foreach (var entity in added) Check(zone.RemoveEntity(entity), "could not reset " + entity.ID);
            }
        }
        if (!ready)
        {
            Report("no-site", new { attempts, before = Walk(before), after = Walk(after), wellBefore = Walk(wellBefore),
                wellAfter = Walk(wellAfter), removed = interfering.Select(e => e.BlueprintName).ToArray() });
            throw new InvalidOperationException("No matching controlled sites");
        }
        Check(zone.MoveEntity(state.Player,originalPlayer.Item1,originalPlayer.Item2), "Could not restore starting position");
        cook.GetPart<BrainPart>().Stay(zone.GetEntityCell(cook).X, zone.GetEntityCell(cook).Y);
        sponsor.GetPart<BrainPart>().Stay(zone.GetEntityCell(sponsor).X, zone.GetEntityCell(sponsor).Y);
        // Give the player the same one-turn decision with both NPC walks ahead.
        // Delay the source's ordinary autonomous booking until after the decision.
        sponsor.GetPart<LocalShipmentSponsorPart>().LastAttemptTick = state.TurnManager.TickCount + 40;
        Report("setup", new { tick = state.TurnManager.TickCount, player = At(zone,state.Player), wallHP,
            wellPost = wellPost.ID, wellBuyer = wellBuyer.ID, wellClay = order.Cargo.ID, wellStock = order.Stock.ID,
            wellBox = order.Box.ID, wellDock = zone.GetEntityPosition(wellPost).ToString(),
            publicPorter = publicPorter.ID, crossing = new[] {28,17},
            cook = cook.ID, cookAt = At(zone,cook), marker = marker.ID, loading = At(zone,marker),
            worker = worker.ID, porterAt = At(zone,worker), shelf = shelf.ID, receiving = At(zone,shelf),
            sponsor = sponsor.ID, box = box.ID, clay = clay.ID,
            removed = interfering.Select(e => new { e.ID, e.BlueprintName }),
            porterIntact = Walk(before), porterOpen = Walk(after),
            wellIntact = Walk(wellBefore), wellOpen = Walk(wellAfter) });
        foreach (var actor in new[] { worker, sponsor, cook })
        {
            state.TurnManager.AddEntity(actor);
            Check(state.TurnManager.IsRegistered(actor), "New actor missing from the save scheduler");
        }
        Save(state, "fixture");
    }

    public static void ReadSamples()
    {
        var factory = Factory();
        var ids = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(Work,"setup.json")));
        var paths = Directory.GetFiles(Path.Combine(Work,"samples"), "*.gz").OrderBy(p => p).ToArray();
        var list = new List<object>();
        foreach (var file in paths)
        {
            var state = SaveGameService.LoadState(file, factory);
            var zone = state.ZoneManager.ActiveZone;
            Entity ID(string key) => zone.GetReadOnlyEntities().Single(e => e.ID == (string)ids[key]);
            var player = state.Player;
            var order = ID("wellPost").GetPart<GleanersClayBuyerPart>();
            var ledger = ID("marker").GetPart<LocalPorterLedgerPart>();
            var receiver = ID("shelf").GetPart<LocalShipmentReceiverPart>();
            var cook = ID("cook");
            var worker = ID("worker");
            var sponsor = ID("sponsor");
            var wellBuyer = ID("wellBuyer");
            var route = worker.GetPart<LocalPorterPart>().PracticedWalk;
            list.Add(new {
                sample = Path.GetFileName(file), tick = state.TurnManager.TickCount, player = At(zone,player),
                wall = zone.GetCell(28,17).Objects.Any(e=>e.ID=="2692"),
                crossingObjects = zone.GetCell(28,17).Objects.Select(e => e.BlueprintName).ToArray(),
                well = new { phase = order.Phase.ToString(), at = At(zone,wellBuyer), order.Note,
                    order.Payout, order.Escrow, escrowSeller = order.Seller?.ID, cargo = order.Cargo?.ID,
                    holder = order.Box.GetPart<PhysicsPart>().InInventory?.ID,
                    readied = order.Well.GetPart<WellPart>().IsUsable },
                kitchen = new { phase = ledger.Phase.ToString(), at = At(zone,worker), ledger.Note,
                    ledger.OrderID, ledger.Fare, receiver.ArrivedAtTick, receiver.StockedOrderID,
                    sponsorTurn = sponsor.GetPart<LocalShipmentSponsorPart>().LastAttemptTick,
                    scheduler = new[] { state.TurnManager.IsRegistered(worker), state.TurnManager.IsRegistered(sponsor), state.TurnManager.IsRegistered(cook) },
                    sponsorDrams = TradeSystem.GetDrams(sponsor), workerDrams = TradeSystem.GetDrams(worker),
                    escrow = TradeSystem.GetDrams(ID("marker")),
                    cookOwnsExactCargo = cook.GetPart<InventoryPart>().Objects.Any(e=>e.ID==(string)ids["clay"]),
                    boxAtShelf = ID("shelf").GetPart<ContainerPart>().Contents.Any(e=>e.ID==(string)ids["box"]),
                    route = route?.Points.Select(point => new[] {point.X,point.Y}) },
                drams = TradeSystem.GetDrams(player)
            });
        }
        Report("sample-results",list);
    }
}
