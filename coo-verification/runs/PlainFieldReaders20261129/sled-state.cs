const string owner="Codex.PlainFieldReaders20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var sled=zone.GetReadOnlyEntities().Concat(pack.Objects).Single(e=>e.ID=="2143");
var load=zone.GetReadOnlyEntities().Single(e=>e.ID=="2142");
var s=zone.GetEntityCell(sled);var l=zone.GetEntityCell(load);
return new { tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),speed=actor.GetStatValue("Speed"),
    grip=CavesOfOoo.Core.DragSystem.GetDragged(actor)?.ID, sled=pack.Objects.Contains(sled)?"pack":"ground",
    sledX=s?.X,sledY=s?.Y, load=load.ID,loadX=l?.X,loadY=l?.Y,
    linked=sled.GetPart<CavesOfOoo.Core.CargoSledPart>().Load?.ID,
    weight=CavesOfOoo.Core.HandlingService.GetWeight(load) };
