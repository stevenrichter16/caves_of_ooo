using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using CavesOfOoo.Core.Inventory.Commands;

internal static class StillleafReplay
{
    private static Entity player;
    private static Zone zone;
    private static OverworldZoneManager manager;
    private static TurnManager turns;
    private static int localSteps, mapSteps;
    private static InventoryPart Pack => player.GetPart<InventoryPart>();

    public static void Main(string[] args)
    {
        string content = Path.Combine(Environment.GetEnvironmentVariable("COO_REPO"), "Assets/Resources/Content");
        string Read(string relative) => File.ReadAllText(Path.Combine(content, relative));
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
            e.Name.StartsWith("CavesOfOoo,", StringComparison.Ordinal) ? typeof(Entity).Assembly : null;
        var factory = new EntityFactory();
        factory.LoadBlueprints(Read("Blueprints/Objects.json"));
        LootTableRegistry.Initialize(Read("Data/Loot/LootTables.json"));
        SeedPart.Factory = CropSystem.Factory = HarvestablePart.Factory = LoadoutPart.Factory =
            ContainerPlacementService.Factory = LootDropSystem.Factory = TraderPart.Factory = factory;
        MaterialReactionResolver.Factory = ForgePart.Factory = AlchemyStillPart.Factory = factory;
        MaterialProcessRegistry.InitializeFromJson(Read("Data/MaterialProcesses.json"));
        LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(content, "Data/LiquidDefinitions"), "*.json")
            .OrderBy(path => path).Select(File.ReadAllText));
        PackableFixtureRegistry.InitializeFromJson(Read("Data/PackableFixtures.json"));
        InstallationRegistry.InitializeFromJson(Read("Data/Installations.json"));
        using var compressed = File.OpenRead(args[0]);
        using var decoded = new GZipStream(compressed, CompressionMode.Decompress);
        using var memory = new MemoryStream();
        decoded.CopyTo(memory);
        memory.Position = 0;
        var state = GameSessionState.Load(new SaveReader(memory, factory));
        TurnManager.World = state.World;
        NarrativeStatePart.Current = state.World.GetPart<NarrativeStatePart>();
        manager = state.ZoneManager;
        Activate(manager.CachedZones[state.ActiveZoneID]);
        player = state.Player;
        turns = state.TurnManager;
        ConversationActions.Factory = factory;
        StoryletPart.Current = state.World.GetPart<StoryletPart>(); StoryletPart.LocalPlayer = player;
        ConversationLoader.LoadFromJson(Read("Conversations/StillleafArchive.json"));
        StoryletRegistry.LoadAll();
        StillleafArchiveContent.EnsureRegistered();
        Require(turns.TickCount == 2570 && player.GetStatValue("Hitpoints") == 33 || turns.TickCount == 44140 && player.GetStatValue("Hitpoints") == 52, "earned start");
        Console.WriteLine("game=" + state.GameID + " tick=" + turns.TickCount + " variant=" + args[1]);
        Console.WriteLine($"start pack {Pack.GetCarriedWeight()}/{Pack.MaxWeight} purse={TradeSystem.GetDrams(player)} level={player.GetStatValue("Level")}");
        if (turns.TickCount == 44140)
        {
            foreach (var itemId in new[] { "60676", "45186", "2707", "14186" })
            {
                var item = Pack.Objects.Single(e => e.ID == itemId);
                Require(InventorySystem.ExecuteCommand(new DropCommand(item), player, zone).Success, "leave original " + item.BlueprintName + "#" + item.ID + " on starting square");
                Require(zone.GetEntityCell(item) == zone.GetEntityCell(player), "recoverable on the ground, pack " + Pack.GetCarriedWeight());
            }

        }
        if (args[1] == "uncommitted") ShortRoute();
        else Route(args[1]);
        var saved = GameSessionState.Capture(state.GameID, state.GameVersion, manager, turns, player, state.SelectedHotbarSlot, state.World);
        using var bytes = new MemoryStream();
        saved.Save(new SaveWriter(bytes));
        bytes.Position = 0;
        var loaded = GameSessionState.Load(new SaveReader(bytes, factory));
        var cached = loaded.ZoneManager.CachedZones;
        var expected = player.GetIntProperty(StillleafCustody.Outcome);
        Require(loaded.Player != player && loaded.Player.GetIntProperty(StillleafCustody.Outcome) == expected, "archive outcome survives save/load " + expected);
        var kit = loaded.Player.GetPart<InventoryPart>();
        foreach (string item in new[] { "MuteStone", "MemoryMarble" })
            Require(kit.Objects.Count(e => e.BlueprintName == item && e.GetPart<PhysicsPart>().InInventory == loaded.Player) == 1, "restored one original " + item);
        if (expected != 0)
        {
            var archive = cached[SealedLibraryBuilder.ZoneID];
            var file = StillleafSaltVault.FindCabinet(cached[StillleafSaltVault.ZoneId]).GetPart<ContainerPart>();
            var desk = cached[StillleafArchiveContent.QuillholdZoneId];
            bool custody = expected == 1 ? desk.GetReadOnlyEntities().Any(e => e.ID == StillleafArchive.RegisterId && !e.GetPart<PhysicsPart>().Takeable)
                : expected == 2 ? file.Locked && file.Contents.Any(e => e.ID == StillleafArchive.RegisterId)
                : archive.GetReadOnlyEntities().Any(e => e.ID == StillleafArchive.RegisterId) && archive.GetReadOnlyEntities().Single(e => e.BlueprintName == "SealedLibraryDoor").GetPart<LockPart>().IsLocked;
            Require(custody, "restored physical register custody");
        }
    }

    private static void Activate(Zone next)
    {
        zone = next;
        manager.SetActiveZone(zone);
        SettlementRuntime.ActiveZone = zone;
    }

    private static void Require(bool result, string label)
    {
        if (!result) throw new InvalidOperationException(label);
        Console.WriteLine(label);
    }

    private static Entity Original(string blueprint) =>
        zone.GetReadOnlyEntities().Single(e => e.BlueprintName == blueprint);

    private static Stack<Cell> PathTo(int x, int y, int reach)
    {
        var origin = zone.GetEntityCell(player);
        var frontier = new Queue<Cell>();
        var previous = new Dictionary<Cell, Cell> { [origin] = null };
        frontier.Enqueue(origin);
        while (frontier.Count > 0)
        {
            var at = frontier.Dequeue();
            if (Math.Max(Math.Abs(at.X - x), Math.Abs(at.Y - y)) <= reach)
            {
                var path = new Stack<Cell>();
                for (; at != origin; at = previous[at]) path.Push(at);
                return path;
            }
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var next = zone.GetCell(at.X + dx, at.Y + dy);
                    if (next == null || previous.ContainsKey(next) || next.IsWall() || next.BlocksMovement(player) && !next.Objects.Any(e => e.GetPart<DoorPart>()?.CanOperate(player, zone) == true)
                        || next.Objects.Any(e => e != player && e.HasTag("Creature"))) continue;
                    previous.Add(next, at);
                    frontier.Enqueue(next);
                }
        }
        return null;
    }

    private static void Walk(int x, int y, int reach)
    {
        var path = PathTo(x, y, reach) ?? throw new InvalidOperationException($"No traversable approach to ({x},{y})");
        int count = path.Count;
        foreach (var next in path)
        {
            var at = zone.GetEntityCell(player);
            var door = next.Objects.FirstOrDefault(e => e.GetPart<DoorPart>()?.IsClosed == true);
            if (door != null) Require(InventorySystem.PerformAction(player, door, DoorPart.OpenCommand, zone), "open door");
            var movement = MovementSystem.TryMoveDetailed(player, zone, next.X - at.X, next.Y - at.Y);
            if (!movement.Moved) throw new InvalidOperationException("Walk interrupted");
            localSteps++;
            turns.EndTurn(player, zone);
        }
        Console.WriteLine($"walk {zone.ZoneID} to {zone.GetEntityPosition(player)} in {count} moves");
    }

    private static void Near(Entity target)
    {
        var cell = zone.GetEntityCell(target);
        Walk(cell.X, cell.Y, 1);
    }

    private static void Travel(int wx, int wy)
    {
        void Vertical(bool descending)
        {
            var result = WorldMapTraversal.TryWorldMapVertical(player, zone, descending, manager);
            if (!result.Success) throw new InvalidOperationException("Vertical transition refused");
            Activate(result.NewZone);
        }
        Vertical(false);
        var destination = WorldMap.WorldCellToZoneCell(wx, wy);
        while (zone.GetEntityPosition(player) != destination)
        {
            var pos = zone.GetEntityPosition(player);
            var r = MovementSystem.TryMoveDetailed(player, zone, Math.Sign(destination.Item1 - pos.x),
                Math.Sign(destination.Item2 - pos.y));
            if (!r.Moved) throw new InvalidOperationException("Atlas movement interrupted");
            turns.EndTurn(player, zone);
            mapSteps++;
        }
        Vertical(true);
    }

    private static Entity ById(string id) => zone.GetReadOnlyEntities().Single(e => e.ID == id);
    private static void Begin(Entity resident)
    {
        Near(resident);
        Require(ConversationManager.StartConversation(resident, player), "talk to " + resident.GetDisplayName());
    }
    private static void Select(string text)
    {
        var rows = ConversationManager.VisibleChoices.ToList();
        int index = rows.FindIndex(c => c.Text.StartsWith(text, StringComparison.Ordinal));
        if (index < 0) throw new Exception("missing " + text + " from " + string.Join(" / ", rows.Select(c => c.Text)));
        var selected = rows[index];
        bool active = ConversationManager.SelectChoice(index);
        Require(selected.Target == "End" ? !active : ConversationManager.CurrentNode?.ID == selected.Target, "select " + selected.Text);
    }
    private static void Talk(string id, params string[] rows)
    {
        Begin(ById(id));
        foreach (var row in rows) Select(row);
        ConversationManager.EndConversation();
    }
    private static void Stair(bool down)
    {
        var stairs = zone.GetReadOnlyEntities().Where(e => down ? e.HasPart<StairsDownPart>() : e.HasPart<StairsUpPart>())
            .Select(e => zone.GetEntityCell(e)).Where(c => c != null && PathTo(c.X, c.Y, 0) != null).OrderBy(c => PathTo(c.X, c.Y, 0).Count).First();
        Walk(stairs.X, stairs.Y, 0);
        var r = ZoneTransitionSystem.TransitionPlayerVertical(player, zone, down, stairs.X, stairs.Y, manager); Require(r.Success, "walk " + (down ? "down" : "up") + " the stairs to " + r.NewZone?.ZoneID); Activate(r.NewZone);
    }
    private static void ShortRoute()
    {
        Travel(14, 9);
        Talk(StillleafArchiveContent.SearcherId, "You said you had work", "Not now.");
        Talk(StillleafArchiveContent.SearcherId, "The Three Dispositions", "I'll carry it.");
        Travel(15, 15);
        Talk(StillleafSaltVault.IndexerId, "Curation keeps mute-stone", "I'll carry it.");
        Console.WriteLine($"AFTERMATH uncommitted outcome={player.GetIntProperty(StillleafCustody.Outcome)} cabinetLocked={StillleafSaltVault.FindCabinet(zone).GetPart<ContainerPart>().Locked} vaultVisited={manager.CachedZones.ContainsKey(SealedLibraryBuilder.ZoneID)} walks={localSteps} atlas={mapSteps}");
    }
    private static void Route(string mode)
    {
        string q = StillleafArchiveContent.SearcherId, h = StillleafSaltVault.IndexerId;
        Travel(14, 9); Talk(q, "You said you had work", "I will carry the words");
        Travel(15, 15); Talk(h, "I have the keeper's last words", "Name it.", "I will bring it here. I do not");
        var cab = StillleafSaltVault.FindCabinet(zone); Near(cab); var key = cab.GetPart<ContainerPart>().Contents.Single(e => e.ID == StillleafSaltVault.KeyId);
        Require(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cab, key), player, zone).Success, "take physical key " + key.ID);
        Travel(2, 4); Stair(true); Stair(true);
        var vault = zone; var door = Original("SealedLibraryDoor"); var d = zone.GetEntityCell(door);
        Walk(d.X - 1, d.Y, 0);
        MovementSystem.TryMoveDetailed(player, zone, 1, 0); Require(!door.GetPart<LockPart>().IsLocked, "bump opened vault");
        var reg = ById(StillleafArchive.RegisterId);
        if (mode == "reseal")
        {
            var offered = WorldInteractionSystem.GatherCellActions(door, zone.GetEntityCell(door), player);
            Require(offered.Any(r => r.Command == StillleafCustody.ResealCommand && !r.IsDisabled), "reseal is on the door menu");
            Require(StillleafCustody.TryWorldAction(door, player, zone, StillleafCustody.ResealCommand, out int energy), "reseal with register inside and keeper key, cost=" + energy);
        }
        else
        {
            var rc = zone.GetEntityCell(reg); Walk(rc.X, rc.Y, 0);
            Require(InventorySystem.ExecuteCommand(new PickupCommand(reg), player, zone).Success, "take original register");
        }
        Stair(false); Stair(false);
        if (mode == "deliver") { Travel(14, 9); Talk(q, "Here is the Stillleaf"); Travel(15, 15); Talk(h, "About Stillleaf: I must"); }
        if (mode == "file" || mode == "reseal")
        {
            Travel(15, 15);
            Talk(h, mode == "file" ? "Here is the Stillleaf" : "About Stillleaf: I must");
            Travel(14, 9);
            Talk(q, "About Stillleaf: I must");
        }
        if (zone.ZoneID != StillleafSaltVault.ZoneId) Travel(15, 15);
        Talk(h, "Curation keeps mute-stone", "I'll carry it.");
        Travel(14, 9); Talk(q, "The Three Dispositions", "I'll carry it.");
        var salt = manager.CachedZones[StillleafSaltVault.ZoneId];
        var cabinet = StillleafSaltVault.FindCabinet(salt); var registerCell = vault.GetEntityCell(reg);
        string custody = zone.GetEntityCell(reg) != null ? "sealed at Hollin" : cabinet.GetPart<ContainerPart>().Contents.Contains(reg) ? "locked in salt file" : registerCell != null ? "behind resealed door" : "unknown";
        Console.WriteLine($"AFTERMATH {mode} outcome={player.GetIntProperty(StillleafCustody.Outcome)} register={reg.ID} custody={custody} vaultLocked={door.GetPart<LockPart>().IsLocked} cabinetLocked={cabinet.GetPart<ContainerPart>().Locked} Recension={PlayerReputation.Get("Palimpsest")} Curation={PlayerReputation.Get("PaleCuration")} carried={string.Join(",", Pack.Objects.Where(e => e.BlueprintName == "MemoryMarble" || e.BlueprintName == "MuteStone" || e.BlueprintName == "StillleafKey").Select(e => e.BlueprintName + "#" + e.ID))} walks={localSteps} atlas={mapSteps}");
        Require(Pack.Objects.Any(e => e.BlueprintName == "MemoryMarble") && Pack.Objects.Any(e => e.BlueprintName == "MuteStone"), "both downstream stones acquired");
    }
}
