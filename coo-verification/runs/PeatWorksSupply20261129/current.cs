const string owner = "Codex.PeatWorksSupply20261129.";
var ownedRoot = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || ownedRoot == null || ownedRoot != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Observe only the owned private Peat Works session.");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player=input.PlayerEntity;
var z=input.CurrentZone;
var at=z.GetEntityCell(player);
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var world=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var effects=player.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetAllEffects().Select(e=>new{type=e.GetType().Name,e.Duration}).ToArray();
var contents=at.Objects.Select(e=>new{id=e.ID,bp=e.BlueprintName,name=e.GetDisplayName()}).ToArray();
return new { zone=z.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=player.GetStatValue("Hitpoints"),effects,contents,mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(input).ToString(), log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(18).Select(e=>e.Text).ToArray()};
