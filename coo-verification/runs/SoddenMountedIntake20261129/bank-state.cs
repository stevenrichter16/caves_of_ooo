const string owner = "Codex.SoddenMountedIntake20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Not the Sodden test");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var player=input.PlayerEntity;
var spot=zone.GetEntityCell(player);
var contents=player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(e=>new {
    e.BlueprintName,e.ID, units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
    volume=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume
}).ToArray();
var sites=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="CampPumpIntake"||e.BlueprintName=="MawToad"
    || (zone.ZoneID=="Overworld.19.7.0" && e.HasPart<CavesOfOoo.Core.LiquidPoolPart>() && zone.GetEntityCell(e).X>=12 && zone.GetEntityCell(e).X<=15 && zone.GetEntityCell(e).Y>=16 && zone.GetEntityCell(e).Y<=20)).Select(e=>new{
    e.BlueprintName,e.ID, x=zone.GetEntityCell(e).X,y=zone.GetEntityCell(e).Y,visible=zone.GetEntityCell(e).IsVisible,
    volume=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume,liquid=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.LiquidId,
    hp=e.GetPart<CavesOfOoo.Core.DestructiblePart>()?.HP,
    installed=e.GetPart<CavesOfOoo.Core.InstallablePart>()?.State,
    serial=e.GetPart<CavesOfOoo.Core.PackableFixturePart>()?.PlacementSerial
}).ToArray();
return new { zone=zone.ZoneID,x=spot.X,y=spot.Y, tick=CavesOfOoo.Core.WorldClock.CurrentTick, hp=player.GetStat("Hitpoints")?.Value,contents,sites };
