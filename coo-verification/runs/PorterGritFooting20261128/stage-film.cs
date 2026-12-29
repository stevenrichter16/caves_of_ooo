const string owner="Codex.PorterGritFooting20261128.";
if (!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No isolated porter replay");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;var actor=input.PlayerEntity;
if(zone.ZoneID!="Overworld.11.10.0" || input.TurnManager.TickCount!=1060)
    throw new InvalidOperationException("Wrong replay state");
var order=zone.GetReadOnlyEntities().Select(e=>e.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>()).Single(p=>p?.Worker?.ID=="2697");
var routeMethod=typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("Route",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
var route=(System.Collections.Generic.List<CavesOfOoo.Core.Cell>)routeMethod.Invoke(null,new object[]{order.Worker,order.Shelf,zone,null});
var step=route[0];
var here=zone.GetEntityCell(actor);
if (here == step || Math.Max(Math.Abs(here.X-step.X),Math.Abs(here.Y-step.Y))!=1 || !step.IsVisible
    || zone.TileState.Get(step.X,step.Y)?.IsEmpty==false)
    throw new InvalidOperationException("The natural first leg is not an observable adjacent dry step");
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
if (pack.Objects.Any(e=>e.BlueprintName=="CoarseGrit")) throw new InvalidOperationException("Expected a matched material-free source");
var grit=CavesOfOoo.Core.ForgePart.Factory.CreateEntity("CoarseGrit");
if (grit?.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount!=1 || !pack.AddObject(grit))
    throw new InvalidOperationException("Could not supply the disclosed test unit");
zone.TileState.WriteCoating(step.X,step.Y,"oil",40);
SessionState.SetInt(owner+"stepX",step.X);SessionState.SetInt(owner+"stepY",step.Y);
return new {X=step.X,Y=step.Y,dx=step.X-here.X,dy=step.Y-here.Y,grit=grit.ID,actor=actor.ID,supplied="40-turn loose oil film and one canonical coarse grit only"};
