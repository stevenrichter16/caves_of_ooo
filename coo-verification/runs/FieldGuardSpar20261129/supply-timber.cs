const string owner="Codex.FieldGuardSpar20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var p=i.PlayerEntity;
var pack=p.GetPart<CavesOfOoo.Core.InventoryPart>();
if(i.CurrentZone.ZoneID!="Overworld.19.7.0"||p.ID!="2699"||pack.Objects.Any(e=>e.BlueprintName=="SalvagedTimber"))
    throw new InvalidOperationException("Choose the exact Causeway archive with no timber.");
var timber=((CavesOfOoo.Core.OverworldZoneManager)i.ZoneManager).Factory.CreateEntity("SalvagedTimber");
if(!pack.AddObject(timber)||!pack.Objects.Contains(timber))throw new InvalidOperationException("Timber was not added");
return new { timber.ID,timber.BlueprintName,count=timber.GetPart<CavesOfOoo.Core.StackerPart>().StackCount };
