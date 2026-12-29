const string owner="Codex.BrineTonicThrow20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var brew=pack.Objects.SingleOrDefault(e=>e.ID=="23322")?.GetPart<CavesOfOoo.Core.BrewItemPart>();
var pool=zone.GetReadOnlyEntities().Where(e=>e.ID=="12544" || e.ID=="12543").OrderBy(e=>e.ID).Select(e=>new{
    e.ID, volume=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume,available=e.GetPart<CavesOfOoo.Core.SourceStockPart>()?.Available
}).ToArray();
var film=zone.GetReadOnlyEntities().Select(e=>e.GetPart<CavesOfOoo.Core.FiniteLiquidFilmPart>()).Where(p=>p!=null&&p.SourceActorId==actor.ID).Select(p=>{
    var e=p.ParentEntity; var c=zone.GetEntityCell(e); var l=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>();
    return new {e.ID,x=c.X,y=c.Y,liquid=l.LiquidId,units=l.Volume,p.RemainingRounds,p.ThrowSerial};
}).OrderBy(v=>v.y).ThenBy(v=>v.x).ToArray();
var area=Enumerable.Range(16,9).SelectMany(y=>Enumerable.Range(28,10).Select(x=>{
    var c=zone.GetCell(x,y);
    var s=zone.TileState.Get(x,y);
    return new{x,y,seen=c?.IsVisible==true&&c.Explored,
        charge=s?.Charge??0,residues=s?.Residues.Select(k=>new{k.Id,k.Turns}).ToArray(),cloud=s?.Cloud,cloudTurns=s?.CloudTurns??0};
})).Where(s=>s.seen&&(s.charge>0||s.cloudTurns>0||(s.residues?.Length??0)>0)).ToArray();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var cursor=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_worldCursorState",flags)?.GetValue(input) as CavesOfOoo.Core.WorldCursorState;
var preview=cursor?.ThrowPreview;
var ground=zone.GetCell(34,19);
return new{zone=zone.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),
    tonic=brew?.EffectsRaw,form=brew?.Form,pool,film,area,
    dryEast=ground.IsVisible&&!ground.BlocksMovement()&&!ground.Objects.Any(e=>e.HasPart<CavesOfOoo.Core.LiquidPoolPart>()||e.HasTag("Creature")),
    aim=preview==null?null:new{cursor.X,cursor.Y,cursor.ThrowGroundAim,preview.Description,preview.Trace.Uncertain,
        burst=new[]{preview.Trace.BurstCell?.X??-1,preview.Trace.BurstCell?.Y??-1},
        splash=preview.Splash.Select(c=>new[]{c.X,c.Y}).ToArray()},
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(9).Select(e=>e.Text).ToArray()};
