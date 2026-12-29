var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
if (zone.ZoneID != "Overworld.19.14.0" || input.TurnManager.TickCount != 2930 ||
    !EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != SessionState.GetString("Codex.WellmeetMiddayShade20261128.root", "") ||
    string.IsNullOrEmpty(CavesOfOoo.Core.SaveGameService.SaveRootOverride))
    throw new InvalidOperationException("This supplies only the awning to the exact isolated baseline.");
var world = (CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var pack = input.PlayerEntity.GetPart<CavesOfOoo.Core.InventoryPart>();
var kit = pack.Objects.SingleOrDefault(e => e.BlueprintName == "CampAwning");
bool supplied = kit == null;
if (supplied)
{
    kit = world.Factory.CreateEntity("CampAwning");
    if (!pack.AddObject(kit)) throw new InvalidOperationException("Authored kit did not fit");
}
var spec = CavesOfOoo.Core.PackableFixtureRegistry.Get("camp-awning").Spec;
var result = new CavesOfOoo.Core.PlacementCheck.PlacementBatch(world, zone).Evaluate(42, 16, spec, kit);
var merchant = zone.GetReadOnlyEntities().Single(e => e.ID == "traveller:65:Overworld.19.14.0");
return new { kit = kit.ID, supplied, valid = result.Ok, result.Reasons,
    receipt = merchant.GetProperty("TravellerReceipt"), playerPin = input.PlayerEntity.GetProperty(merchant.GetProperty("TravellerReceipt")),
    price = kit.GetPart<CavesOfOoo.Core.CommercePart>().Value,
    home = zone.GetEntityPosition(merchant).ToString() };
