const string owner="Codex.ProofingTroughReader20261129.";var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if(input==null)return new {playing=EditorApplication.isPlaying,compiling=EditorApplication.isCompiling,missing=true};
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone?.GetEntityCell(actor);
var trade=input.TradeUI;
System.Func<CavesOfOoo.Core.Entity,object> describe=e=>new {id=e.ID,name=e.GetDisplayName(),bp=e.BlueprintName,qty=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,drams=CavesOfOoo.Core.TradeSystem.GetDrams(e)};
var vender=trade!=null&&trade.IsOpen?trade.GetType().GetField("_trader",f)?.GetValue(trade) as CavesOfOoo.Core.Entity:null;
Color summaryColor;
return new {
  playing=EditorApplication.isPlaying,mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f)?.GetValue(input)?.ToString(),
  tick=input.TurnManager?.TickCount, zone=zone?.ZoneID,x=at?.X,y=at?.Y,drams=actor==null?0:CavesOfOoo.Core.TradeSystem.GetDrams(actor),
  talk=input.DialogueUI?.IsOpen,trade=trade?.IsOpen,deal=trade?.IsDealMode,status=trade?.StatusMessage,summary=trade?.IsDealMode==true?trade.DealSummary(out summaryColor):null,
  labels=trade?.GetComponentsInChildren<UnityEngine.UI.Text>(false).Select(t=>t.text).ToArray(),
  tiles=trade?.Tilemap?.GetUsedTilesCount(),hp=actor?.GetStatValue("Hitpoints"),
  pack=actor?.GetPart<CavesOfOoo.Core.InventoryPart>()?.Objects.Select(describe).ToArray(),
  vendor=vender==null?null:describe(vender),stock=vender?.GetPart<CavesOfOoo.Core.InventoryPart>()?.Objects.Select(describe).ToArray(),
  log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(6).ToArray()
};
