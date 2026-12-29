using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexCinderholdPickupAudit
{
    const string Project = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
    const string Work = "/Users/steven/coo-verification/runs/CinderholdPorterSale20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Archive = "/Users/steven/coo-verification/runs/CinderholdFireMoss20261130/harvested/" + Game;
    const string Town = "Overworld.6.6.0";
    static readonly (int dx, int dy, string key)[] Moves =
        { (1,0,"Right"), (0,-1,"Up"), (0,1,"Down"), (-1,0,"Left") };

    static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static EntityFactory Factory()
    {
        Check(Application.isBatchMode && Application.dataPath == Project, "Use the dedicated staging editor");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        return factory;
    }

    static void Save(GameSessionState state)
    {
        var destination = Path.Combine(Work,"fixture",state.GameID);
        Directory.CreateDirectory(destination);
        var metadata = JObject.Parse(File.ReadAllText(Path.Combine(Archive,"Quick.json")));
        metadata["ActiveZoneID"] = Town;
        metadata["ActiveZoneDisplayLabel"] = "Cinderhold";
        File.WriteAllText(Path.Combine(destination,"Quick.json"), metadata.ToString());
        File.Copy(Path.Combine(destination,"Quick.json"),Path.Combine(destination,"Quick.json.bak"),true);
        using (var file = File.Create(Path.Combine(destination,"Quick.sav.gz")))
        using (var gzip = new GZipStream(file,CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.Copy(Path.Combine(destination,"Quick.sav.gz"),Path.Combine(destination,"Quick.sav.gz.bak"),true);
    }

    static (string[] steps, string aim) ToNeighbor(Zone zone, Entity player, Cell from, Cell target)
    {
        var first = (from.X,from.Y);
        var previous = new Dictionary<(int,int), ((int,int) parent, string key)>();
        previous[first] = (first, "");
        var ready = new Queue<(int x, int y)>();
        ready.Enqueue(first);
        while (ready.Count > 0)
        {
            var at = ready.Dequeue();
            var neighboring = Moves.FirstOrDefault(move => at.x+move.dx == target.X && at.y+move.dy == target.Y);
            if (neighboring.key != null)
            {
                var steps = new List<string>();
                for (var route = ((int,int))at; route != first; route = previous[route].parent)
                    steps.Add(previous[route].key);
                steps.Reverse();
                return (steps.ToArray(), neighboring.key);
            }
            foreach (var (dx,dy,key) in Moves)
            {
                var step = (at.x+dx,at.y+dy);
                if (step == (target.X,target.Y) || previous.ContainsKey(step)
                    || !zone.CanPlaceFootprint(player, step.Item1, step.Item2)) continue;
                previous[step] = (at,key);
                ready.Enqueue(step);
            }
        }
        throw new InvalidOperationException("No public walking approach to buyer");
    }

    public static void Build()
    {
        var factory = Factory();
        var state = SaveGameService.LoadState(Path.Combine(Archive,"Quick.sav.gz"),factory);
        var old = state.ZoneManager.ActiveZone;
        Check(old?.ZoneID == Town && state.TurnManager.TickCount == 7290, "Wrong physical harvest checkpoint");
        var playerPack = state.Player.GetPart<InventoryPart>();
        var harvested = playerPack.Objects.Single(e=>e.BlueprintName=="FireMoss" && e.GetPart<StackerPart>()?.StackCount==3);
        Check(!old.GetReadOnlyEntities().Any(e=>e.BlueprintName=="CinderholdFireMossPatch"), "Old patch must be spent");
        bool hadOldTown = state.ZoneManager.CachedZones.Remove(Town);
        var town = state.ZoneManager.GetZone(Town);
        Check(town != null && town.ZoneID == Town, "Could not generate a native town");
        var patch = town.GetReadOnlyEntities().Single(e=>e.BlueprintName=="CinderholdFireMossPatch");
        var smith = town.GetReadOnlyEntities().Single(e=>e.BlueprintName=="Weaponsmith" &&
            e.GetPart<TraderPart>()?.StockTable=="WeaponsmithStock");
        var (x,y) = town.GetEntityPosition(patch);
        var (sx,sy) = town.GetEntityPosition(smith);
        var enemy = town.GetReadOnlyEntities().Where(e=>e.HasTag("Creature") && FactionManager.IsHostile(e,state.Player)).ToArray();
        foreach (var actor in enemy) town.RemoveEntity(actor);
        foreach (var actor in old.GetReadOnlyEntities().Where(e=>e!=state.Player)) state.TurnManager.RemoveEntity(actor);
        foreach (var actor in town.GetReadOnlyEntities().Where(e=>e.HasTag("Creature"))) state.TurnManager.AddEntity(actor);
        Check(old.RemoveEntity(state.Player) && town.AddEntity(state.Player,x-1,y), "Could not stand in the yard");
        state.ZoneManager.SetActiveZone(town);
        state.ActiveZoneID = Town;
        Check(town.GetCell(x-2,y).IsPassable() && town.GetCell(x-1,y).IsPassable(),"Patch has no west approach");
        var (steps, aim) = ToNeighbor(town,state.Player,town.GetCell(x-1,y),town.GetCell(sx,sy));
        Check(steps.Length is > 0 and <= 32,"Unexpected workshop approach");
        var clock = state.TurnManager.TickCount;
        Check(smith.GetPart<MerchantStockPart>() != null || MerchantStockService.Reconcile(smith,town,clock),
            "Could not prepare ordinary vendor shelves");
        var shop = smith.GetPart<MerchantStockPart>();
        Check(!smith.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="FireMoss"),"Smith has preexisting moss");
        var pickup = smith.GetPart<MerchantPickupPart>();
        Check(pickup?.Worker != null, "Native merchant pickup has no worker");
        var kit = factory.CreateEntity("CampBox");
        var placed = kit.GetPart<InstallablePart>();
        if (placed == null) kit.AddPart(placed = new InstallablePart());
        placed.State = InstallablePart.Installed;
        placed.Mode = InstallablePart.Portable;
        var marker = kit.GetPart<InstallationMarkerPart>();
        if (marker == null) kit.AddPart(marker = new InstallationMarkerPart());
        marker.Origin = HeldFixtureActions.PlayerOrigin;
        marker.InstallationId = "player:" + kit.ID;
        marker.RetainZone = true;
        var camp = kit.GetPart<PackableFixturePart>();
        camp.SetTick = clock;
        camp.PlacementSerial = 1;
        camp.CampName = "Workshop yard";
        var physics = kit.GetPart<PhysicsPart>();
        physics.Solid = true;
        physics.Takeable = false;
        Check(town.RemoveEntity(patch) && town.AddEntity(kit,x,y)
            && playerPack.RemoveObject(harvested) && kit.GetPart<ContainerPart>().AddItem(harvested),
            "Could not stage the real harvested plant in the installed kit");
        int restock = clock + 610;
        shop.LastSpecialTick = restock - WorldClock.DayLengthTicks;
        var proof = new {
            state.WorldSeed, hadOldTown, start = new[] {x-1,y}, patch = new[] {x,y}, patchID = patch.ID,
            smith = new[] {sx,sy}, smithID = smith.ID, smithName = smith.GetDisplayName(), clock, restock,
            oldLot = shop.SelectionRaw, steps, aim, enemiesRemoved = enemy.Select(e=>new {e.ID,e.BlueprintName}),
            worker = pickup.Worker.ID, workerAt = town.GetEntityPosition(pickup.Worker).ToString(), kit = kit.ID, initialCargo = harvested.ID, storedMoss = 3, purse = TradeSystem.GetDrams(state.Player)
        };
        File.WriteAllText(Path.Combine(Work,"native-setup.json"),JsonConvert.SerializeObject(proof,Formatting.Indented));
        Save(state);
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory = Factory();
        var setup = JObject.Parse(File.ReadAllText(Path.Combine(Work,"native-setup.json")));
        var receipt = new List<object>();
        foreach (string label in new[] { "booked", "carrying", "received", "paid", "restocked" })
        {
            var saved = Path.Combine(Work,label,Game,"Quick.sav.gz");
            if (label == "carrying" && !File.Exists(saved)) continue;
            var state = SaveGameService.LoadState(saved,factory);
            var town = state.ZoneManager.ActiveZone;
            Entity Exact(string key) => town.GetReadOnlyEntities().Single(e => e.ID == (string)setup[key]);
            var buyer = Exact("smithID");
            var porter = Exact("worker");
            var box = Exact("kit");
            var order = buyer.GetPart<MerchantPickupPart>();
            var specials = buyer.GetPart<MerchantStockPart>();
            Entity Moss(IEnumerable<Entity> items) => items.FirstOrDefault(e=>e.BlueprintName=="FireMoss");
            var cargo = order.Cargo;
            var atBox = Moss(box.GetPart<ContainerPart>().Contents);
            var withPorter = Moss(porter.GetPart<InventoryPart>().Objects);
            var withBuyer = Moss(buyer.GetPart<InventoryPart>().Objects);
            var tempered = specials.Specials.Where(e=>e.HasPart<WeaponTemperPart>()).Select(e=>e.GetDisplayName()).ToArray();
            var expected = label == "booked" ? MerchantPickupPhase.Collecting : label == "carrying"
                ? MerchantPickupPhase.Carrying : MerchantPickupPhase.Delivered;
            Check(town.ZoneID == Town && order.Phase == expected && order.Worker==porter && order.Seller==state.Player,
                "Order phase, site or authority mismatch at " + label);
            Check(HeldFixtureActions.IsPlayerHeld(box) && town.GetEntityPosition(box)==((int)setup["patch"][0],(int)setup["patch"][1]),
                "The exact camp box must stay installed");
            Check(!town.GetReadOnlyEntities().Any(e=>e.BlueprintName=="CinderholdFireMossPatch"),"Harvested source returned");
            if (label == "booked")
                Check(cargo == atBox && withBuyer == null && withPorter == null && LocalPorterReservationPart.Blocks(box)
                    && LocalPorterReservationPart.Blocks(cargo) && order.Payout==0 && order.Escrow==order.Price+order.Fare,
                    "Booking moved cargo or released funds early");
            else if (label == "carrying")
                Check(cargo == withPorter && atBox==null && withBuyer==null && !LocalPorterReservationPart.Blocks(box)
                    && LocalPorterReservationPart.Blocks(cargo) && order.Payout==0 && order.Escrow==order.Price+order.Fare,
                    "Carriage custody or escrow changed");
            else
            {
                Check(withBuyer!=null && withBuyer.GetPart<StackerPart>().StackCount==(label=="restocked"?2:3)
                    && withPorter==null && atBox==null && !LocalPorterReservationPart.Blocks(withBuyer) && order.Escrow==0
                    && TradeSystem.GetDrams(porter)==order.Fare,
                    "Delivery custody or fare changed at "+label);
                Check(label=="received" ? order.Payout==order.Price && cargo==withBuyer
                    : order.Payout==0 && TradeSystem.GetDrams(state.Player)==(int)setup["purse"]+order.Price,
                    "Payment was not available or was released twice");
            }
            if(label=="restocked") Check(tempered.Length==1,"Consigned moss did not supply the daily special");
            var item = atBox ?? withPorter ?? withBuyer;
            receipt.Add(new { label, phase = order.Phase.ToString(), tick=state.TurnManager.TickCount,
                box=box.ID, cargoID=item?.ID, units=item?.GetPart<StackerPart>()?.StackCount,
                worker = town.GetEntityPosition(porter).ToString(), order.Price,order.Fare,order.Escrow,order.Payout,
                buyerCash=TradeSystem.GetDrams(buyer), workerCash=TradeSystem.GetDrams(porter),
                purse=TradeSystem.GetDrams(state.Player), tempered });
        }
        var savedProof = JArray.FromObject(receipt);
        Check(savedProof.All(entry=>(string)entry["cargoID"]==(string)setup["initialCargo"]),"Cargo entity changed");
        File.WriteAllText(Path.Combine(Work,"verified-native.json"),savedProof.ToString());
    }
}
