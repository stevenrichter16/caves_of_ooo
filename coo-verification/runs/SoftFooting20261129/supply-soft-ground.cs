const string owner = "Codex.EquipmentPlacement20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Only supply ground in the private route comparison.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
if (zone?.ZoneID != "Overworld.11.10.0" || input.TurnManager.TickCount != 1020)
    throw new InvalidOperationException("Use the exact pre-booking checkpoint.");
var cells = new[] { zone.GetCell(28,20), zone.GetCell(27,18), zone.GetCell(27,17) };
var ground = cells.Select(c => c.Objects.Single(o => o.HasTag("Terrain") && !o.HasTag("Solid"))).ToArray();
if (ground.Any(o => o.GetPart<CavesOfOoo.Core.WalkingFootingPart>() != null))
    throw new InvalidOperationException("One comparison ground owner already has a surcharge.");
foreach (var floor in ground)
    floor.AddPart(new CavesOfOoo.Core.WalkingFootingPart { ExtraStepEnergy = 500 });
return cells.Select(c => new {c.X,c.Y,c.IsVisible,c.Explored}).ToArray();
