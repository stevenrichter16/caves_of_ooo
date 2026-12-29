const string owner = "Codex.WestBankSavedWalk20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner+"root",""))
    throw new System.InvalidOperationException("Private control only.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (input.CurrentZone.ZoneID != "Overworld.2.6.0") throw new System.InvalidOperationException("Wrong branch origin.");
var town = input.ZoneManager.CachedZones["Overworld.3.6.0"];
var wall = input.ZoneManager.Factory.CreateEntity("Wall");
if (town.GetCell(0,21).BlocksMovement() || !town.AddEntity(wall,0,21) || !town.GetCell(0,21).BlocksMovement())
    throw new System.InvalidOperationException("Control blocker failed.");
return new { x=0, y=21, id=wall.ID, kind=wall.BlueprintName };
