using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexFasterPorterFixture
{
    private const string Work = "/Users/steven/coo-verification/runs/FasterPorterWalk20261129";
    private const string Source = "/Users/steven/coo-verification/runs/PorterPaceQuote20261129/source1020/c6079358f8fc4e4d83fd8416612932e3";
    private const string Expected = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
    private const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    private static EntityFactory CreateFactory()
    {
        if (Application.dataPath != Expected || !Application.isBatchMode)
            throw new InvalidOperationException("Wrong build project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    public static void Run()
    {
        var state = SaveGameService.LoadState(Path.Combine(Source, "Quick.sav.gz"), CreateFactory());
        var zone = state.ZoneManager.ActiveZone;
        var ledger = zone.GetReadOnlyEntities().Single(e => e.ID == "2696").GetPart<LocalPorterLedgerPart>();
        var role = ledger.Worker.GetPart<LocalPorterPart>();
        var here = zone.GetEntityCell(state.Player);
        if (zone.ZoneID != "Overworld.11.10.0" || here.X != 29 || here.Y != 19
            || state.TurnManager.TickCount != 1020 || ledger.Phase != LocalPorterPhase.Open)
            throw new InvalidOperationException("Wrong save fixture");
        FieldOfView.Compute(zone, here.X, here.Y, 999);
        if (!role.TryQuote(state.Player, ledger.Box, ledger.Shelf, zone, out var ordinary, out var refusal))
            throw new InvalidOperationException(refusal);
        var original = ordinary.Steps.ToArray();
        var alternate = typeof(LocalPorterPart).GetMethod("TryFasterQuote", BindingFlags.Instance | BindingFlags.NonPublic);
        var observed = typeof(LocalPorterPart).GetMethod("ObserveTransitStep", BindingFlags.Static | BindingFlags.NonPublic);
        LocalPorterQuote selected = default;
        bool Prepare()
        {
            if (!role.TryQuote(state.Player, ledger.Box, ledger.Shelf, zone, out ordinary, out _) ||
                ordinary.Steps.Count < 4 ||
                ordinary.Steps.Any(step => (bool?)observed.Invoke(null, new object[] { zone, step, ledger.Worker }) != true))
                return false;
            var floors = ordinary.Steps.SelectMany(step => step.Objects.Where(o => o.HasTag("Terrain") &&
                !o.HasTag("Solid") && o.GetPart<WalkingFootingPart>() == null)).Distinct().ToArray();
            foreach (var floor in floors) floor.AddPart(new WalkingFootingPart { ExtraStepEnergy = 1000 });
            bool quoted = role.TryQuote(state.Player, ledger.Box, ledger.Shelf, zone, out ordinary, out _);
            object[] args = { state.Player, ledger.Shelf, zone, ordinary, null };
            if (quoted && (bool)alternate.Invoke(role, args) && args[4] is LocalPorterQuote faster
                && faster.Steps.Count > ordinary.Steps.Count)
            {
                selected = faster;
                return true;
            }
            foreach (var floor in floors) floor.RemovePart(floor.GetPart<WalkingFootingPart>());
            return false;
        }

        bool ready = Prepare();
        if (!ready)
        {
            foreach (var site in original.Skip(5).Take(12))
            {
                if (!zone.MoveEntity(ledger.Shelf, site.X, site.Y)) continue;
                if (!Prepare()) continue;
                ready = true;
                break;
            }
        }
        if (!ready) throw new InvalidOperationException("Fixture has no disclosed longer and faster walk");
        var destination = Path.Combine(Work, "fixture", Game);
        Directory.CreateDirectory(destination);
        File.Copy(Path.Combine(Source, "Quick.json"), Path.Combine(destination, "Quick.json"), true);
        File.Copy(Path.Combine(Source, "Quick.json.bak"), Path.Combine(destination, "Quick.json.bak"), true);
        using (var os = File.Create(Path.Combine(destination, "Quick.sav.gz")))
        using (var gzip = new GZipStream(os, CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.Copy(Path.Combine(destination, "Quick.sav.gz"), Path.Combine(destination, "Quick.sav.gz.bak"), true);
        File.WriteAllLines(Path.Combine(Work, "fixture-terms.txt"), new[] {
            "shelf=" + zone.GetEntityPosition(ledger.Shelf),
            "short=" + ordinary.Steps.Count + "," + ordinary.ClearWalkingTurns + "," + ordinary.Fare,
            "faster=" + selected.Steps.Count + "," + selected.ClearWalkingTurns + "," + selected.Fare,
            "shortCells=" + string.Join(" ", ordinary.Steps.Select(c => $"({c.X},{c.Y})")),
            "fasterCells=" + string.Join(" ", selected.Steps.Select(c => $"({c.X},{c.Y})")),
            "box=" + ledger.Box.ID, "clay=" + ledger.Box.GetPart<ContainerPart>().Contents.Single().ID
        });
        CodexCandidateBuild.Run();
    }

    public static void Inspect()
    {
        var factory = CreateFactory();
        var sources = File.ReadAllLines(Path.Combine(Work, "inspect-list.txt"));
        File.WriteAllLines(Path.Combine(Work, "native-state.txt"), sources.Select(path =>
        {
            var state = SaveGameService.LoadState(path, factory);
            var zone = state.ZoneManager.ActiveZone;
            var ledger = zone.GetReadOnlyEntities().Single(e => e.ID == "2696").GetPart<LocalPorterLedgerPart>();
            return string.Join("|", path, state.TurnManager.TickCount, ledger.Phase, zone.GetEntityPosition(ledger.Worker),
                ledger.Box.ID, ledger.Box.GetPart<PhysicsPart>().InInventory?.ID, ledger.Shelf.ID,
                ledger.Box.GetPart<ContainerPart>().Contents.Single().ID, ledger.Fare,
                TradeSystem.GetDrams(state.Player), TradeSystem.GetDrams(ledger.Worker),
                TradeSystem.GetDrams(ledger.ParentEntity), ledger.NextFasterStep,
                string.Join(",", ledger.FasterWalk ?? new System.Collections.Generic.List<int>()));
        }));
        UnityEditor.EditorApplication.Exit(0);
    }
}
