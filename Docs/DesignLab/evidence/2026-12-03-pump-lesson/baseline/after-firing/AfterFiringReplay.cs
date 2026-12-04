using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;

internal static class AfterFiringReplay
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (_, a) => a.Name.StartsWith("CavesOfOoo,") ? typeof(Entity).Assembly : null;
        string content = Path.Combine(Environment.GetEnvironmentVariable("COO_REPO"), "Assets/Resources/Content");
        var factory = new EntityFactory();
        factory.LoadBlueprints(File.ReadAllText(Path.Combine(content, "Blueprints/Objects.json")));
        SeedPart.Factory = CropSystem.Factory = HarvestablePart.Factory = LoadoutPart.Factory = factory;
        ContainerPlacementService.Factory = LootDropSystem.Factory = TraderPart.Factory = factory;
        MaterialReactionResolver.Factory = ForgePart.Factory = AlchemyStillPart.Factory = factory;
        MaterialProcessRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(content, "Data/MaterialProcesses.json")));
        LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(content, "Data/LiquidDefinitions"), "*.json")
            .OrderBy(name => name).Select(File.ReadAllText));
        using var save = File.OpenRead(args[0]);
        using var gzip = new GZipStream(save, CompressionMode.Decompress);
        using var buffer = new MemoryStream();
        gzip.CopyTo(buffer);
        buffer.Position = 0;
        var session = GameSessionState.Load(new SaveReader(buffer, factory));
        TurnManager.World = session.World;
        NarrativeStatePart.Current = session.World.GetPart<NarrativeStatePart>();
        var zone = session.ZoneManager.CachedZones[session.ActiveZoneID];
        session.ZoneManager.SetActiveZone(zone);
        SettlementRuntime.ActiveZone = zone;
        var player = session.Player;
        var pack = player.GetPart<InventoryPart>();
        var oil = pack.Objects.Single(e => e.ID == "9873");
        var brine = pack.Objects.Single(e => e.ID == "10242");
        var lamp = zone.GetReadOnlyEntities().Single(e => e.ID == "5af19e50c1904d1bae18f0978a67e61a");
        var still = zone.GetReadOnlyEntities().Single(e => e.ID == "15138");
        var fuel = lamp.GetPart<FuelPart>();
        var head = pack.Objects.Single(e => e.ID == "20437" && e.BlueprintName == "CinderhookAxeHeadComponent");
        var clay = pack.Objects.Single(e => e.ID == "20571" && e.BlueprintName == "FireClay");
        var a = oil.GetPart<LiquidVesselPart>();
        var b = brine.GetPart<LiquidVesselPart>();
        var light = lamp.GetPart<LightSourcePart>();
        var stance = zone.GetEntityCell(player);
        FieldOfView.Compute(zone, stance.X, stance.Y, 16);
        var town = session.ZoneManager.CachedZones["Overworld.6.6.0"];
        var originalTray = town.GetReadOnlyEntities().Single(e=>e.BlueprintName=="CinderholdOilRecoveryTray");
        var source = originalTray.GetPart<ContainedLiquidSourcePart>();
        Require(session.TurnManager.TickCount == 6510 && player.ID=="2699" && zone.GetEntityCell(lamp)==stance
            && a.LiquidId=="oil" && a.Volume==12 && b.LiquidId=="brine" && b.Volume==12 && source.Volume==0,
            "Original saved traveler and both finite cargoes");
        Console.WriteLine($"Loaded {session.GameID}, t{session.TurnManager.TickCount}, {zone.ZoneID}, player at ({stance.X},{stance.Y}), " +
            $"HP {player.GetStatValue("Hitpoints")}, cash {TradeSystem.GetDrams(player)}. Original Cinderhold tray #{originalTray.ID}: {source.Volume} oil. " +
            $"Carried head #{head.ID}, clay #{clay.ID}; camp still #{still.ID} at {zone.GetEntityPosition(still)}, " +
            $"loose torch #{lamp.ID} at {zone.GetEntityPosition(lamp)}, fuel {fuel.FuelMass:R}/{fuel.MaxFuel}, lit {light.Enabled}. " +
            $"Flasks #{oil.ID}: {a.Volume} oil; #{brine.ID}: {b.Volume} brine.");
        Console.WriteLine("Nearby snakes: "+string.Join(", ",zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="SariSnake" &&
            SpatialQuery.Distance(zone,player,e)<=3).Select(e=>$"{e.ID} at {zone.GetEntityPosition(e)}")));
        void Act(Entity owner, InventoryAction row)
        {
            Require(!row.IsDisabled, row.DisabledReason);
            Require(InventorySystem.PerformAction(player,owner,row.Command,zone), "Production action failed: "+row.Command);
            Console.WriteLine($"Accepted {row.Display}: {row.Command}");
        }

        if (args[1]=="refuel")
        {
            float before=fuel.FuelMass;
            Require(light.Enabled,"Original torch still lit");
            Act(lamp, InventorySystem.GetActions(player,lamp).Single(r=>r.Command==TorchLightPart.ExtinguishCommand));
            Require(!light.Enabled && InventorySystem.Pickup(player,lamp,zone) && pack.Objects.Contains(lamp), "Pick up extinguished original torch");
            Console.WriteLine($"Picked up original torch #{lamp.ID}; fuel before refill {fuel.FuelMass:R}.");
            Act(oil, InventorySystem.GetActions(player,oil).Single(r=>r.Command.StartsWith($"RefuelVesselTorch|{oil.ID}|{lamp.ID}|")));
            Require(a.Volume==11 && a.LiquidId=="oil" && b.Volume==12 && b.LiquidId=="brine" && source.Volume==0
                && Math.Abs(fuel.FuelMass-before-25)<0.001f && !light.Enabled && pack.Objects.Contains(head) && pack.Objects.Contains(clay),
                "Finite oil transferred to the exact torch");
            Console.WriteLine($"Result: original torch {before:R} -> {fuel.FuelMass:R}/{fuel.MaxFuel} fuel, lit {light.Enabled}, " +
                $"oil in flask {a.Volume}, brine {b.Volume}, oil in drained tray {source.Volume}; head and clay retained.");
            return;
        }

        var blocked = InventorySystem.GetActions(player,still).Where(r=>r.Name.Contains("Distill")).ToArray();
        Console.WriteLine("Before emptying a flask: "+string.Join(" / ",blocked.Select(r=>$"{r.Display} ({r.DisabledReason})")));
        Require(!blocked.Any(r=>!r.IsDisabled && r.Command.StartsWith("DistillBrine|")),"Two full vessels cannot receive distilled water");
        var pour = InventorySystem.GetActions(player,oil).First(r=>!r.IsDisabled && r.Name=="PourLiquid" && r.TargetCells?.Count==1
            && zone.GetCell(r.TargetCells[0].x,r.TargetCells[0].y) is Cell c && c!=stance && !c.BlocksMovement(player)
            && c.Occupants.All(e=>e.HasTag("Terrain")&&!e.HasPart<LiquidPoolPart>()) && !zone.TileState.Has(c.X,c.Y));
        var landing = pour.TargetCells[0];
        Act(oil,pour);
        var pool=zone.GetCell(landing.x,landing.y).Objects.Single(e=>e.GetPart<LiquidPoolPart>() is {LiquidId:"oil",Volume:12});
        Console.WriteLine($"Twelve oil parked in original action-created pool #{pool.ID} at {landing}; #{oil.ID} empty.");
        float priorFuel=fuel.FuelMass;
        var distill=InventorySystem.GetActions(player,still).Single(r=>!r.IsDisabled && r.Command.StartsWith($"DistillBrine|{brine.ID}|{oil.ID}|{lamp.ID}|"));
        Act(still,distill);
        Require(b.Volume==8 && b.LiquidId=="brine" && a.Volume==2 && a.LiquidId=="water" &&
            Math.Abs(priorFuel-fuel.FuelMass-5)<0.001f && pool.GetPart<LiquidPoolPart>().Volume==12 &&
            source.Volume==0 && pack.Objects.Contains(head) && pack.Objects.Contains(clay),"Conserved oil and brine distillation");
        Console.WriteLine($"Result: fresh water {a.Volume} in #{oil.ID}, brine {b.Volume} in #{brine.ID}, oil 12 on ground in #{pool.ID}, " +
            $"torch {priorFuel:R} -> {fuel.FuelMass:R}/{fuel.MaxFuel}, lit {light.Enabled}; original head and clay retained.");
    }
}
