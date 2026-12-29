const string owner = "Codex.PeatWorksBuyerRoute20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", "")) throw new InvalidOperationException("Private game only");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
if (zone.ZoneID != "Overworld.17.7.0" || input.PlayerEntity.ID != "2699" || zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.PeatWorksCutterPart>().Count != 1)
    throw new InvalidOperationException("Native new-generation candidate required");
var factory = ((CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager).Factory;
var pack = input.PlayerEntity.GetPart<CavesOfOoo.Core.InventoryPart>();
if (pack.Objects.Any(e => e.BlueprintName == "CampBox" || e.BlueprintName == "HandPump")) throw new InvalidOperationException("Controls already present");
var controlled = new [] {factory.CreateEntity("CampBox"),factory.CreateEntity("HandPump")};
foreach (var item in controlled) if (!pack.AddObject(item)) throw new InvalidOperationException("Cannot carry test control");
return controlled.Select(e => new {e.ID,e.BlueprintName}).ToArray();
