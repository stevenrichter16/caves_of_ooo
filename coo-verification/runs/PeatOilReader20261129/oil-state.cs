const string owner="Codex.PeatOilReader20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root==null || root!=SessionState.GetString(owner+"root",""))
    throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;var player=input.PlayerEntity;
var bench=zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.OilStrainingPart>().Single();
var at=zone.GetEntityCell(player);var site=zone.GetEntityCell(bench);
var pack=player.GetPart<CavesOfOoo.Core.InventoryPart>();
return new { tick=input.TurnManager.TickCount,player=new[]{at.X,at.Y},hp=player.GetStatValue("Hitpoints"),
    bench=bench.ID,at=new[]{site.X,site.Y},weight=pack.GetCarriedWeight(),
    contents=pack.Objects.Select(e=>new{e.ID,e.BlueprintName,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
        fuel=e.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass,lit=e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled}),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(10).Select(e=>e.Text).ToArray()};
