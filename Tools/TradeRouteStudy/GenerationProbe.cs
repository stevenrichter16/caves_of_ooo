using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using Newtonsoft.Json;
using NUnit.Framework;

namespace CavesOfOoo.Tests;

// Extended form of the archived ReviewGeneration probe, compiled in the private runner only.
public partial class RouteStudyTests
{
    [Test]
    public void ReviewGeneration()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        var map = new Map(scope, 64);
        Assert.That(map.Worker, Is.Not.Null);
        var extra = Environment.GetEnvironmentVariable("EXTRA_PORTER") == "1";
        var early = Environment.GetEnvironmentVariable("EARLY_TOWN") == "1";
        if (extra)
        {
            var other = scope.Factory.CreateEntity("GleanersPorter");
            Assert.That(other, Is.Not.Null.And.Not.SameAs(map.Worker));
            Assert.That(other.SpatialZone, Is.Null);
        }
        if (early)
            Assert.That(map.Shop(Lines[0].B)?.SpatialZone, Is.Not.Null);

        var destination = Lines[1].B;
        var shop = map.Shop(destination);
        Assert.That(shop?.BlueprintName, Is.EqualTo(destination.Role));
        var zone = shop.SpatialZone;
        var cell = zone.GetEntityCell(shop);
        var state = shop.GetPart<MerchantStockPart>();
        Assert.That(state, Is.Not.Null);
        var stock = shop.GetPart<InventoryPart>().Objects.Select(item => new
        {
            blueprint = item.BlueprintName,
            special = MerchantStockService.IsSpecial(shop, item),
            units = BarterDeal.Units(item),
            document = item.GetPart<ReadableDocumentPart>()?.DocumentId,
            skill = item.GetPart<GrimoirePart>()?.SkillClassName,
            ink = item.GetPart<InkVialPart>()?.InkAmount,
            broken = item.HasEffect<BrokenEffect>(),
            hp = item.GetStat("Hitpoints")?.Value
        }).ToArray();
        Assert.That(stock.Any(s => s.ink.HasValue), Is.True, "Expected an ink payload for the control");
        var snapshot = new
        {
            extra, early,
            observed = new
            {
                site = destination.Place, role = shop.BlueprintName, zone.ZoneID, cell.X, cell.Y,
                floor = cell.Level.ToString(), purse = TradeSystem.GetDrams(shop),
                visited = map.Game.WorldMap.Visited.Cast<bool>().Select((v, i) => v ? i : -1).Where(i => i >= 0),
                state.ProfileId, state.Generation, state.BonusApplied, state.SelectionRaw,
                stock = stock.OrderBy(s => JsonConvert.SerializeObject(s), StringComparer.Ordinal)
            },
            diagnostic = new { shop.ID, original = stock, ids = shop.GetPart<InventoryPart>().Objects.Select(i => i.ID) }
        };
        File.WriteAllText("generation.json", JsonConvert.SerializeObject(snapshot, Formatting.Indented));
    }
}
