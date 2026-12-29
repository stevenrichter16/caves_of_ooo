const string owner = "Codex.LampveinFanPreview20261127.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying||root==null||root!=SessionState.GetString(owner+"root",""))
    throw new InvalidOperationException("Expected the isolated Lampvein runtime");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity; var zone=input.CurrentZone;
var target=zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID=="gas_marsh-gas_44_12_bae453");
var gas=target?.GetPart<CavesOfOoo.Core.GasPoolPart>();
var cell=zone.GetEntityCell(target); var at=zone.GetEntityCell(actor);
if(zone.ZoneID!="Overworld.15.8.0"||actor.ID!="2699"||gas?.Creator?.ID!="11384"||
    gas.Stable||gas.Density<=5||cell?.X!=44||cell?.Y!=12||!cell.IsVisible||at.X!=43||at.Y!=12)
    throw new InvalidOperationException("Expected the exact previously fanned natural cloud");
int before=gas.Density;
gas.Density=5;
return new{target.ID,before,after=gas.Density,gas.GasId,creator=gas.Creator.ID};
