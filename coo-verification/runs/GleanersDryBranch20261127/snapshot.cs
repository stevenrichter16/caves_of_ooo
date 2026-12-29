const string owner = "Codex.GleanersDryBranch20261127.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying||root==null||root!=SessionState.GetString(owner+"root",""))
    throw new InvalidOperationException("No isolated Gleaners runtime");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone.GetEntityCell(actor);
var world=input.ZoneManager as CavesOfOoo.Core.OverworldZoneManager;
int tick=input.TurnManager.TickCount;
var weather=CavesOfOoo.Core.RegionalWeather.Current(zone,tick,CavesOfOoo.Core.RegionalWeather.PolicyVersion);
var source=zone.GetReadOnlyEntities().SingleOrDefault(e=>e.BlueprintName=="GleanersDryBranch");
var cell=source==null?null:zone.GetEntityCell(source);
var lines=new System.Collections.Generic.List<string>();
if(source!=null&&cell?.IsVisible==true)CavesOfOoo.Core.StateReader.Collect(source,true,zone,cell,actor,lines);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var items=pack.Objects.Where(e=>e.BlueprintName=="Hatchet"||e.BlueprintName=="SalvagedTimber"||e.BlueprintName=="FieldHaftComponent")
    .Select(e=>new{e.ID,e.BlueprintName,qty=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,holder=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID}).ToArray();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
return new{zone=zone.ZoneID,seed=world.WorldSeed,actor=actor.ID,x=at.X,y=at.Y,tick,hp=actor.GetStatValue("Hitpoints"),
    drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),mode=input.GetType().GetField("_inputState",flags).GetValue(input).ToString(),
    weather.Valid,weather.Raining,weather.Season,weather.Window,source=source==null?null:new{source.ID,x=cell.X,y=cell.Y,
        visible=cell.IsVisible,explored=cell.Explored,spent=source.GetPart<CavesOfOoo.Core.HarvestablePart>().Harvested,
        description=lines.ToArray(),ground=source.GetPart<CavesOfOoo.Core.DryBranchStockPart>().Ground?.ID},items,
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(12).Select(e=>e.Text).ToArray()};
