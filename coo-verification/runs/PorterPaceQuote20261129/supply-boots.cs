const string owner = "Codex.PorterPaceQuote20261129.";
string root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
string token=SessionState.GetString(owner+"token","");
if (root==null || root!=SessionState.GetString(owner+"root","") || !Guid.TryParseExact(token,"N",out _)
    || token==SessionState.GetString(owner+"bootToken","")) throw new InvalidOperationException("Require a fresh private gear trial.");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var ledger=zone.GetReadOnlyEntities().Select(e=>e.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>()).Single(l=>l?.Worker?.ID=="2697");
if (zone.ZoneID!="Overworld.11.10.0" || input.TurnManager.TickCount!=1020 || actor?.HasTag("Player") != true || zone.GetEntityCell(actor)?.X != 29 || zone.GetEntityCell(actor)?.Y != 19
    || ledger.Phase.ToString()!="Open" || ledger.Box.ID!="2694" || zone.GetEntityCell(ledger.Box)==null)
    throw new InvalidOperationException("Require the original packed box before booking.");
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
if (pack.Objects.Any(e=>e.BlueprintName=="IronshodBoots")) throw new InvalidOperationException("Already has boots.");
var boots=((CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager).Factory.CreateEntity("IronshodBoots");
if (boots.GetPart<CavesOfOoo.Core.ArmorPart>()?.SpeedPenalty!=5 || !pack.AddObject(boots))
    throw new InvalidOperationException("Authored ironshod boots unavailable.");
SessionState.SetString(owner+"bootToken",token);
return new {boots.ID,boots.BlueprintName};
