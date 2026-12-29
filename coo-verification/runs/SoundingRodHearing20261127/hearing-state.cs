var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var p=i.PlayerEntity;
var z=i.CurrentZone;
var pos=z.GetEntityCell(p);
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var rod=p.GetPart<CavesOfOoo.Core.InventoryPart>()?.Objects.FirstOrDefault(e=>e.GetPart<CavesOfOoo.Core.SoundingRodPart>()!=null);
var part=rod?.GetPart<CavesOfOoo.Core.SoundingRodPart>();
var hunters=z.GetReadOnlyEntities().Where(e=>e.GetPart<CavesOfOoo.Core.HuntsBySoundPart>()!=null).Select(e=>{
    var c=z.GetEntityCell(e);
    var brain=e.GetPart<CavesOfOoo.Core.BrainPart>();
    return new{e.ID,e.BlueprintName,x=c.X,y=c.Y,distance=System.Math.Max(System.Math.Abs(c.X-pos.X),System.Math.Abs(c.Y-pos.Y)),
        hp=e.GetStatValue("Hitpoints"),state=brain.CurrentState.ToString(),target=brain.Target?.ID,energy=i.TurnManager.GetEnergy(e),
        radius=brain.SightRadius,window=e.GetPart<CavesOfOoo.Core.HuntsBySoundPart>().Window,
        goals=brain.GetGoalsSnapshot().Select(g=>new{type=g.GetType().Name,acted=(g as CavesOfOoo.Core.WanderRandomlyGoal)?.Acted,target=(g as CavesOfOoo.Core.KillGoal)?.Target?.ID}).ToArray()};
}).ToArray();
var refusal=CavesOfOoo.Core.SoundingRodPart.Refusal(p,z,out string why,out int reach);
return new{seed=(i.ZoneManager as CavesOfOoo.Core.OverworldZoneManager)?.WorldSeed,zone=z.ZoneID,x=pos.X,y=pos.Y,tick=i.TurnManager.TickCount,
    player=p.ID,hp=p.GetStatValue("Hitpoints"),noise=p.GetIntProperty(CavesOfOoo.Core.Noise.Property,int.MinValue),hunters,reach,refusal,why,
    rod=rod?.ID,last=part?.LastTick,reading=part?.LastReading,notebook=part?.Log.ToArray(),
    mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(i).ToString(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(18).Select(e=>e.Text).ToArray()};
