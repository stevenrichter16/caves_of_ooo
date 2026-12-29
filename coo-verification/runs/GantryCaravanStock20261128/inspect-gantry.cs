var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z = input.CurrentZone;
var player = input.PlayerEntity;
var at = z.GetEntityCell(player);
var people = z.GetReadOnlyEntities().Where(e => e.HasPart<CavesOfOoo.Core.TraderPart>() || e.GetDisplayName().ToLowerInvariant().Contains("registrar"))
    .Select(e => new { id=e.ID,bp=e.BlueprintName,name=e.GetDisplayName(), x=z.GetEntityCell(e).X,y=z.GetEntityCell(e).Y,
        stock=e.GetPart<CavesOfOoo.Core.TraderPart>()?.StockTable, profile=e.GetPart<CavesOfOoo.Core.MerchantStockPart>()?.ProfileId,
        goods=e.GetPart<CavesOfOoo.Core.InventoryPart>()?.Objects.Select(item=>new { item.ID,item.BlueprintName, name=item.GetDisplayName(),
            count=item.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1 }).ToArray() }).ToArray();
var manager = CavesOfOoo.Core.SettlementManager.Current;
return new { tick=input.TurnManager.TickCount, zone=z.ZoneID,x=at.X,y=at.Y,hp=player.GetStatValue("Hitpoints"),
    manifest=manager.HasExistingCondition(z.ZoneID,"Gantry.ManifestEntered"),
    shortCount=manager.HasExistingCondition(z.ZoneID,"Gantry.ShortCountSigned"),people };
