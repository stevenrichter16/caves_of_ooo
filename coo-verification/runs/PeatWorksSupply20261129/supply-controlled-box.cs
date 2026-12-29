const string owner = "Codex.PeatWorksSupply20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Supply fixture permitted only in the owned private Peat Works fork.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var player = input?.PlayerEntity;
if (zone?.ZoneID != "Overworld.17.7.0" || player?.ID != "2699"
    || input.TurnManager.TickCount != 5260 || zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.PeatWorksCutterPart>().Count != 1
    || zone.GetCell(8,11).Objects.Any(e => e.HasPart<CavesOfOoo.Core.PeatWorksClayOrderPart>())
    || zone.GetCell(40,3).Objects.Count(e => e.ID == "17872" && e.BlueprintName == "CampBox") != 1)
    throw new InvalidOperationException("The settled, unbooked earned-cargo checkpoint is required.");
var pack = player.GetPart<CavesOfOoo.Core.InventoryPart>();
string token = SessionState.GetString(owner + "token", "");
if (pack.Objects.Any(e => e.BlueprintName == "CampBox") || string.IsNullOrEmpty(token)
    || SessionState.GetString(owner + "controlledBoxToken", "") == token)
    throw new InvalidOperationException("A portable CampBox already exists.");
var factory = ((CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager).Factory;
var box = factory.CreateEntity("CampBox");
if (box?.BlueprintName != "CampBox" || box.GetPart<CavesOfOoo.Core.PackableFixturePart>()?.Kind != CavesOfOoo.Core.CampKinds.Box
    || box.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Count != 0 || !pack.AddObject(box))
    throw new InvalidOperationException("Cannot supply exactly one ordinary empty portable CampBox.");
SessionState.SetString(owner + "controlledBoxToken", token);
return new { box.ID, box.BlueprintName, source = "Test-supplied empty portable supply box. Existing paid cargo / still / freight box / flask were not supplied." };
