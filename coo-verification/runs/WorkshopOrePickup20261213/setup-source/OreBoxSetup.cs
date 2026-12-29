using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class OreBoxSetup
{
    const string Work = "/Users/steven/coo-verification/runs/WorkshopOrePickup20261213";
    const string Game = "50e670c30b6d48feb82756df64bd1cbc";
    static string Slot(string label) => Path.Combine(Work, label, Game);
    public static void Prepare()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/clone3/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var game = SaveGameService.LoadState(Path.Combine(Slot("origin"), "Quick.sav.gz"), factory);
        var zone = game.ZoneManager.ActiveZone;
        var pack = game.Player.GetPart<InventoryPart>();
        if (!pack.Objects.Any(item => item.ID == "115785" && item.BlueprintName == "ChoirIron") || pack.Objects.Any(item => item.BlueprintName == "CampBox")) throw new InvalidOperationException("Wrong origin");
        var box = factory.CreateEntity("CampBox");
        if (!pack.AddObject(box)) throw new InvalidOperationException("Could not carry the supplied empty kit.");
        Directory.CreateDirectory(Slot("with-box"));
        File.Copy(Path.Combine(Slot("origin"), "Quick.json"), Path.Combine(Slot("with-box"), "Quick.json"));
        using (var file = File.Create(Path.Combine(Slot("with-box"), "Quick.sav.gz")))
        using (var compressed = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(compressed));
        Debug.Log("SUPPLIED_EMPTY_BOX " + box.ID);
    }
}
