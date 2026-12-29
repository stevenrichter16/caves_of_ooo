const string owner = "Codex.GleanersBuyerQualification20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")
    || input?.CurrentZone?.ZoneID != "Overworld.11.10.0" || input.TurnManager.TickCount != 1060)
    throw new InvalidOperationException("Run only from the private original Gleaners crossing checkpoint");
var z = input.CurrentZone;
var world = z.GetReadOnlyEntities();
var well = world.Single(e => e.GetProperty(CavesOfOoo.Core.GleanersDistrict.RoleKey)=="well");
var marker = world.Single(e => e.BlueprintName == "GleanersLoadingMarker");
var shelf = world.Single(e => e.BlueprintName == "LiningClayReceivingShelf");
var wall = world.Single(e => e.GetProperty(CavesOfOoo.Core.GleanersDistrict.RoleKey)=="crossing");
var r = well.GetPart<CavesOfOoo.Core.RepairablePart>();
var cell = z.GetEntityCell(well);
var neighbors = new (int, int)[] { (0,-1), (1,0), (0,1), (-1,0), (1,1), (-1,1), (1,-1), (-1,-1) };
return new { tick=input.TurnManager.TickCount, zone=z.ZoneID,
    well=new { well.ID, at=z.GetEntityPosition(well).ToString(), usable=well.GetPart<CavesOfOoo.Core.WellPart>().IsUsable, recipe=r.RecipeId },
    marker=new { marker.ID, at=z.GetEntityPosition(marker).ToString() },
    shelf=new { shelf.ID, at=z.GetEntityPosition(shelf).ToString() },
    wall=new { wall.ID, at=z.GetEntityPosition(wall).ToString() },
    residents=world.Where(e=>e.HasTag("Creature")).Where(e=>e.GetTag("Faction")=="Villagers" || e.HasTag("Player")).Select(e=>new{ e.ID,e.BlueprintName, at=z.GetEntityPosition(e).ToString()}).ToArray(),
    fittingCells=neighbors.Select(d=>z.GetCell(cell.X+d.Item1,cell.Y+d.Item2)).Select(c=>new {c.X,c.Y,solid=c.BlocksMovement(),fixtures=c.Objects.Where(e=>!e.HasTag("Terrain")).Select(e=>e.BlueprintName).ToArray()}).ToArray() };
