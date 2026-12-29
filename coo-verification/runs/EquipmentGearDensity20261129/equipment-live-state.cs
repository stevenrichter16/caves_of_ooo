const string owner = "Codex.EquipmentGearDensity20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Observe only the owned private equipment session.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var actor = input?.PlayerEntity;
var ui = input?.InventoryUI;
if (zone?.ZoneID != "Overworld.17.7.0" || actor?.ID != "2699" || ui == null)
    throw new InvalidOperationException("Continue the original Peat Works fork first.");

var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
Func<object, string, object> field = (source, name) => source?.GetType().GetField(name, flags)?.GetValue(source);
var bounds = (UnityEngine.Rect)ui.GetType().GetField("GearBounds",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var parts = actor.GetPart<CavesOfOoo.Core.Body>().GetParts();
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var slots = field(ui, "_equipSlots") as System.Collections.Generic.IReadOnlyList<CavesOfOoo.Core.InventoryScreenData.EquipmentSlot>;
var coordinates = field(ui, "_anatomicalSlots") as System.Collections.Generic.IReadOnlyList<UnityEngine.Vector2Int>;
var gearRows = field(ui, "_equipmentGear") as System.Collections.IEnumerable;
var selected = field(ui, "_equipmentGearItem") as CavesOfOoo.Core.Entity;
var confirm = field(ui, "_displaceConfirm");
var target = field(confirm, "TargetPart") as CavesOfOoo.Core.Anatomy.BodyPart;
var proposed = field(confirm, "ItemToEquip") as CavesOfOoo.Core.Entity;
var pointer = UnityEngine.InputSystem.Mouse.current;

return new
{
    tick = input.TurnManager.TickCount,
    zone = zone.ZoneID,
    player = actor.ID,
    at = new[] { zone.GetEntityCell(actor).X, zone.GetEntityCell(actor).Y },
    hp = actor.GetStatValue("Hitpoints"),
    purse = CavesOfOoo.Core.TradeSystem.GetDrams(actor),
    open = ui.IsOpen,
    mode = field(input, "_inputState")?.ToString(),
    panel = (int)field(ui, "_panel"),
    gearFocus = (bool)field(ui, "_equipmentGearFocus"),
    fitsOnly = (bool)field(ui, "_equipmentFitsOnly"),
    activeSlotIndex = (int)field(ui, "_equipCursorIndex"),
    selectedGear = selected?.ID,
    selectedBlueprint = selected?.BlueprintName,
    equipPopup = field(ui, "_equipPopup") != null,
    gearBounds = new[] { bounds.x, bounds.y, bounds.width, bounds.height },
    mouse = pointer == null ? null : new { pointer.name, pressed = pointer.leftButton.isPressed,
        x = pointer.position.x.ReadValue(), y = pointer.position.y.ReadValue() },
    slots = slots?.Select((slot, index) => new
    {
        index,
        id = slot.BodyPartID,
        type = slot.SlotName,
        name = slot.BodyPartName,
        grid = coordinates != null && index < coordinates.Count ? new[] { coordinates[index].x, coordinates[index].y } : null,
        worn = slot.EquippedItem?.ID,
        blueprint = slot.EquippedItem?.BlueprintName
    }).ToArray(),
    gear = gearRows?.Cast<object>().Select((row, index) =>
    {
        var entity = field(row, "Item2") as CavesOfOoo.Core.Entity;
        return new { index, heading = (string)field(row, "Item1"), id = entity?.ID,
            blueprint = entity?.BlueprintName, fits = (bool)field(row, "Item3") };
    }).ToArray(),
    worn = parts.Where(part => part._Equipped != null).Select(part => new
    {
        partId = part.ID, name = part.GetDisplayName(), type = part.Type, laterality = part.GetLaterality(),
        id = part._Equipped.ID, blueprint = part._Equipped.BlueprintName
    }).ToArray(),
    pack = pack.Objects.Select(item => new { id = item.ID, blueprint = item.BlueprintName }).ToArray(),
    confirm = confirm == null ? null : new
    {
        candidate = proposed?.ID, target = target?.ID, yes = (bool)field(confirm, "CursorOnYes"),
        replacements = (field(confirm, "Displacements") as System.Collections.IEnumerable)?.Cast<object>().Select(move =>
        {
            var part = field(move, "BodyPart") as CavesOfOoo.Core.Anatomy.BodyPart;
            var item = field(move, "Item") as CavesOfOoo.Core.Entity;
            return new { part = part?.ID, name = part?.GetDisplayName(), item = item?.ID, blueprint = item?.BlueprintName };
        }).ToArray()
    },
    labels = ui.GetComponentsInChildren<CavesOfOoo.Rendering.SkillScreenText>(false)
        .Where(label => label.gameObject.activeInHierarchy).Select(label => label.Content).ToArray()
};
