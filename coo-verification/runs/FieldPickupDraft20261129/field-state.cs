const string owner="Codex.FieldPickupDraft20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Private run only");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=i.CurrentZone;var p=i.PlayerEntity;var at=zone.GetEntityCell(p);
var pack=p.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(e=>new {
    e.ID,e.BlueprintName,units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
    volume=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume,
    contents=e.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(c=>new {c.ID,c.BlueprintName,units=c.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray()
}).ToArray();
var local=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="MawToad"||e.BlueprintName=="CampPumpIntake"||e.BlueprintName=="CampGuard"||e.BlueprintName=="CampBox"
    ||e.BlueprintName=="PouredLiquidPool"||e.BlueprintName=="SoddenWorksSalvage"
    ||e.BlueprintName=="CreatureCorpse"||e.BlueprintName=="SariSnake"
    ||e.BlueprintName=="MirePool"&&zone.ZoneID=="Overworld.19.7.0"&&zone.GetEntityCell(e).X<17&&zone.GetEntityCell(e).Y>=17)
    .Select(e=>{ var binding=e.GetPart<CavesOfOoo.Core.FieldPickupPlanPart>(); return new {
       e.ID,e.BlueprintName,x=zone.GetEntityCell(e).X,y=zone.GetEntityCell(e).Y,visible=zone.GetEntityCell(e).IsVisible,
       origin=e.GetProperty("MireResidentOrigin"),sourceAnchor=e.GetProperty("MireSourceHabitat"),
       plan=binding != null ? new {
            owner=binding.SiteOwner?.ID,storage=binding.Storage?.ID,loadingGround=binding.LoadingGround?.ID,
            machineGround=binding.MachineGround?.ID,storageGround=binding.StorageGround?.ID,
            binding.LoadingX,binding.LoadingY,binding.Revision,binding.MachinePlacement,binding.StoragePlacement
       } : null,
       draw=e.GetIntProperty("MireDrawTick",-1),volume=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume,
       hp=e.GetStat("Hitpoints")?.Value??e.GetPart<CavesOfOoo.Core.DestructiblePart>()?.HP,
       reserved=e.GetPart<CavesOfOoo.Core.FieldSitePart>()?.Attacker?.ID,
       spent=e.GetPart<CavesOfOoo.Core.FieldSitePart>()?.AttackerID,
       attacked=e.GetPart<CavesOfOoo.Core.FieldSitePart>()?.Attempted,
       stopped=e.GetPart<CavesOfOoo.Core.FieldSitePart>()?.Intercepted,
       guard=e.GetPart<CavesOfOoo.Core.FieldSitePart>()?.Defense?.ID,
       cause=e.GetPart<CavesOfOoo.Core.FieldSitePart>()?.MireSource?.ID,
       target=e.GetPart<CavesOfOoo.Core.BrainPart>()?.Target?.ID,
       goal=e.GetPart<CavesOfOoo.Core.BrainPart>()?.PeekGoal()?.GetType().Name,
       contents=e.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(c=>new {c.ID,c.BlueprintName,units=c.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
       corpseSource=e.GetProperty("SourceID"),killer=e.GetProperty("KillerID")
    }; }).ToArray();
var world=CavesOfOoo.Core.TurnManager.World;
return new {zone=zone.ZoneID,x=at.X,y=at.Y,tick=CavesOfOoo.Core.WorldClock.CurrentTick,hp=p.GetStat("Hitpoints")?.Value,
   xp=p.GetStatValue("Experience"),pack,local,roster=world.GetProperty("MireHabitatRoster:"+zone.ZoneID),
   lastClaim=world.GetIntProperty("MireHabitatClaim:"+zone.ZoneID,-1),
   log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(20).Select(e=>e.Text).ToArray() };
