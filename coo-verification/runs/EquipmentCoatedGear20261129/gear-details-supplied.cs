const string owner = "Codex.EquipmentCoatedGear20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
string token = SessionState.GetString(owner + "token", "");
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")
    || !Guid.TryParseExact(token, "N", out _) || token == SessionState.GetString(owner + "gearDetailSparesToken", ""))
    throw new InvalidOperationException("Equipment fixtures require a new owned private fork.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var actor = input?.PlayerEntity;
var location = zone?.GetEntityCell(actor);
if (zone?.ZoneID != "Overworld.17.7.0" || actor?.ID != "2699" || input.TurnManager.TickCount != 5980
    || location == null || location.X != 56 || location.Y != 4 || input.InventoryUI.IsOpen)
    throw new InvalidOperationException("Use the unmodified AuthorizedRepaired checkpoint.");

var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var equipped = actor.GetPart<CavesOfOoo.Core.Body>().GetParts().Select(slot => slot._Equipped).Where(item => item != null).Distinct().ToArray();
var expectedWorn = new[] { "Dagger", "Buckler", "Cloak" };
if (expectedWorn.Any(name => equipped.Count(item => item.BlueprintName == name) != 1))
    throw new InvalidOperationException("The original dagger, buckler and cloak must already be equipped.");
var blueprints = new[] { "FlamingSword", "ColdwardCloak", "Torch", "ShortSword", "IceSword", "ThunderHammer", "LongSword", "Hatchet", "LeatherArmor", "IronshodBoots", "AcidworkerApron", "GroundwireScreen", "LampveinFan" };
if (pack.Objects.Any(item => blueprints.Contains(item.BlueprintName))
    || equipped.Any(item => blueprints.Contains(item.BlueprintName)))
    throw new InvalidOperationException("The controlled spare items already exist.");

var factory = ((CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager).Factory;
var spares = blueprints.Select(name => factory.CreateEntity(name)).ToArray();
if (spares.Where((item, index) => {
        var physics = item?.GetPart<CavesOfOoo.Core.PhysicsPart>();
        return item?.BlueprintName != blueprints[index] || item.GetPart<CavesOfOoo.Core.EquippablePart>() == null
            || physics == null || !physics.Takeable || physics.InInventory != null || physics.Equipped != null;
    }).Any())
    throw new InvalidOperationException("One of the exact authored spare blueprints is unavailable.");
var added = new System.Collections.Generic.List<CavesOfOoo.Core.Entity>();
foreach (var item in spares)
{
    if (!pack.AddObject(item))
    {
        foreach (var prior in added) pack.RemoveObject(prior);
        throw new InvalidOperationException("The private player cannot carry the controlled spare items.");
    }
    added.Add(item);
}
var cloak = spares.Single(item => item.BlueprintName == "ColdwardCloak");
cloak.AddPart(new CavesOfOoo.Core.EnhancementSteeped { Kind = "cold" });
SessionState.SetString(owner + "gearDetailSparesToken", token);
return new
{
    note = "Thirteen authored spare items. The spare ColdwardCloak has a supplied cold coat.",
    spares = spares.Select(item => new { item.ID, item.BlueprintName }).ToArray()
};
