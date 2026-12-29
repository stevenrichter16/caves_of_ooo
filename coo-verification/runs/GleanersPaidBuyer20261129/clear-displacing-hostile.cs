const string owner="Codex.GleanersPaidBuyer20261129.";
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root","") || input?.TurnManager?.TickCount!=1990 || input?.CurrentZone?.ZoneID!="Overworld.11.10.0")
    throw new InvalidOperationException("Only the privately archived interruption may be cleared");
var zone=input.CurrentZone;
var post=zone.GetReadOnlyEntities().Single(e=>e.ID=="2696");
var account=post.GetPart<CavesOfOoo.Core.GleanersClayBuyerPart>();
var buyer=account.Buyer;
var brain=buyer.GetPart<CavesOfOoo.Core.BrainPart>();
var threat=zone.GetReadOnlyEntities().Single(e=>e.ID=="2075");
if (buyer.ID!="7221" || account.Phase.ToString()!="Delivered" || brain.Target!=threat || !(brain.PeekGoal() is CavesOfOoo.Core.FleeGoal))
    throw new InvalidOperationException("The restored seller and displacement no longer match");
var at=zone.GetEntityPosition(threat).ToString();
if(!zone.RemoveEntity(threat)) throw new InvalidOperationException("Hostile was not removed from private test copy");
if(input.TurnManager.IsRegistered(threat)) input.TurnManager.RemoveEntity(threat);
return new { threat=threat.ID,kind=threat.BlueprintName,at,buyer=buyer.ID,tick=input.TurnManager.TickCount,method="Exact displacing hostile leaves only this private comparison; steward and goal unchanged." };
