using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexCookingSourceAudit
{
    const string Root = "/Users/steven/coo-verification/runs/CookingSourceAudit20261201";
    const string Game = "c864550dcaa84202befdb13ec862055d";
    const string Original = "/Users/steven/coo-verification/runs/RecipeRequirements20261130/mac-prepared-bed";
    static string Slot(string label) => Path.Combine(Root, label, Game);

    static EntityFactory Factory()
    {
        if (Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets" || !Application.isBatchMode)
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    public static void BuildAndPrepare()
    {
        var factory = Factory();
        var source = Path.Combine(Original, Game);
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        if (zone.ZoneID != "Overworld.17.8.0" || zone.GetEntityPosition(state.Player) != (42, 12))
            throw new InvalidOperationException("The expected Sodden arrival is unavailable.");
        var pack = state.Player.GetPart<InventoryPart>();
        var mushroom = factory.CreateEntity("Mushroom");
        mushroom.GetPart<StackerPart>().StackCount = 2;
        if (!pack.AddObject(mushroom)) throw new InvalidOperationException("Cannot carry the supplied mushrooms.");
        AddFire("SpreadCookingCoals", 41, 13);
        AddFire("FieldCampfire", 42, 13);
        var slot = Slot("two-fires");
        Directory.CreateDirectory(slot);
        File.Copy(Path.Combine(source, "Quick.json"), Path.Combine(slot, "Quick.json"));
        using (var file = File.Create(Path.Combine(slot, "Quick.sav.gz")))
        using (var stream = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        CodexCandidateBuild.Run();

        void AddFire(string blueprint, int x, int y)
        {
            var cell = zone.GetCell(x, y);
            if (!cell.Objects.Any(e => e.BlueprintName == "Grass") || cell.Objects.Any(e => e.HasPart<CampfirePart>()))
                throw new InvalidOperationException("The expected bare grass cell is unavailable.");
            var fire = factory.CreateEntity(blueprint);
            var fuel = fire.GetPart<FuelPart>();
            fuel.FuelMass = Math.Min(fuel.MaxFuel, 20f);
            fire.GetPart<ThermalPart>().Temperature = 500f;
            if (!zone.AddEntity(fire, x, y)) throw new InvalidOperationException("Cannot set up " + blueprint);
        }
    }

    public static void Verify()
    {
        var factory = Factory();
        var states = Directory.GetDirectories(Root).Select(directory => Path.GetFileName(directory))
            .Where(label => File.Exists(Path.Combine(Slot(label), "Quick.sav.gz")))
            .OrderBy(label => label).Select(label => Snapshot(factory, label)).ToArray();
        File.WriteAllText(Path.Combine(Root, "native-outcomes.json"), JsonConvert.SerializeObject(states, Formatting.Indented));
    }

    static object Snapshot(EntityFactory factory, string label)
    {
        var state = SaveGameService.LoadState(Path.Combine(Slot(label), "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var pack = state.Player.GetPart<InventoryPart>();
        return new { label, turn = state.TurnManager.TickCount, hp = state.Player.GetStatValue("Hitpoints"),
            position = zone.GetEntityPosition(state.Player).ToString(),
            food = pack.Objects.Where(e => e.BlueprintName is "Mushroom" or "RoastedMushroom")
                .Select(e => new { e.ID, e.BlueprintName, quantity = e.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray(),
            fires = new[] { (x: 41, y: 13), (x: 42, y: 13) }.Select(at => {
                var e = zone.GetCell(at.x, at.y).Objects.Single(item => item.HasPart<CampfirePart>());
                return new { e.ID, e.BlueprintName, at.x, at.y, fuel = e.GetPart<FuelPart>()?.FuelMass,
                    temperature = e.GetPart<ThermalPart>()?.Temperature };
            }).ToArray() };
    }
}
