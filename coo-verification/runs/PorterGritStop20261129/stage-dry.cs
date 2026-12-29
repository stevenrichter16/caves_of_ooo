const string owner = "Codex.PorterGritStop20261129.";
const bool oily = false;
if (!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No isolated porter replay");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
if (zone.ZoneID != "Overworld.11.10.0" || input.TurnManager.TickCount != 1060)
    throw new InvalidOperationException("Wrong replay state");
var marker = zone.GetReadOnlyEntities().Single(e => e.ID == "2696" && e.BlueprintName == "GleanersLoadingMarker");
var order = marker.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>();
var worker = order.Worker;
var origin = zone.GetEntityCell(worker);
var post = zone.GetEntityCell(marker);
var staged = zone.GetCell(28, 20);
if (worker.ID != "2697" || order.Box.ID != "2694" || order.Phase.ToString() != "Carrying"
    || order.Box.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory != worker || origin.X != 27 || origin.Y != 20
    || post.X != 29 || post.Y != 19 || Math.Max(Math.Abs(staged.X - post.X), Math.Abs(staged.Y - post.Y)) != 1)
    throw new InvalidOperationException("Wrong saved worker, custody or post geometry");
var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var role = typeof(CavesOfOoo.Core.LocalPorterPart);
var routeMethod = role.GetMethod("Route", flags);
var clearStep = role.GetMethod("ClearStep", flags);
var canOpen = role.GetMethod("CanOpenStepWithGrit", flags);
Func<System.Collections.Generic.List<CavesOfOoo.Core.Cell>> route = () =>
    (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)routeMethod.Invoke(null, new object[] { worker, order.Shelf, zone, null });
if (!(bool)clearStep.Invoke(null, new object[] { worker, zone, staged }) || !zone.MoveEntity(worker, staged.X, staged.Y))
    throw new InvalidOperationException("The authorized standing square is not an open ordinary step");
if (!origin.IsVisible || !(bool)clearStep.Invoke(null, new object[] { worker, zone, origin })
    || zone.TileState.Get(origin.X, origin.Y)?.IsEmpty == false)
    throw new InvalidOperationException("The old standing square is not an observable adjacent dry step");
var factory = CavesOfOoo.Core.ForgePart.Factory;
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
if (pack.Objects.Any(e => e.BlueprintName == "CoarseGrit"))
    throw new InvalidOperationException("Expected a matched material-free source");
var grit = factory.CreateEntity("CoarseGrit");
if (grit?.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount != 1 || !pack.AddObject(grit))
    throw new InvalidOperationException("Could not supply the disclosed test unit");

// Both slippery branches and the dry branch need identical approach geometry.
// If the oil leaves a live alternative, close only that alternative's first exit.
zone.TileState.WriteCoating(origin.X, origin.Y, "oil", 40);
var controls = new System.Collections.Generic.List<string>();
var bypass = route();
while (bypass != null)
{
    if (bypass.Count == 0 || controls.Count >= 3)
        throw new InvalidOperationException("Could not isolate a single blocked first step");
    var next = bypass[0];
    if (next == origin || next == post || next == zone.GetEntityCell(actor)
        || Math.Abs(next.X - staged.X) + Math.Abs(next.Y - staged.Y) != 1)
        throw new InvalidOperationException("Refused to obstruct a non-alternative or occupied first step");
    var obstruction = factory.CreateEntity("Wall");
    if (obstruction == null || !zone.AddEntity(obstruction, next.X, next.Y))
        throw new InvalidOperationException("Could not stage the required bypass control");
    controls.Add(obstruction.ID + "@" + next.X + "," + next.Y);
    bypass = route();
}
if (!(bool)canOpen.Invoke(null, new object[] { worker, zone, origin, order.Shelf }))
    throw new InvalidOperationException("Grit on the western first step does not enable the ordinary remaining route");
if (!oily)
{
    if (!zone.TileState.RemoveCoating(origin.X, origin.Y, "oil"))
        throw new InvalidOperationException("Could not restore the dry comparison step");
    var dry = route();
    if (dry == null || dry.Count == 0 || dry[0] != origin)
        throw new InvalidOperationException("The dry branch must take the same first step");
}
SessionState.SetInt(owner + "stepX", origin.X);
SessionState.SetInt(owner + "stepY", origin.Y);
return new { X = origin.X, Y = origin.Y, worker = worker.ID, fromX = origin.X, fromY = origin.Y,
    toX = staged.X, toY = staged.Y, marker = marker.ID, postX = post.X, postY = post.Y,
    grit = grit.ID, actor = actor.ID, controls = controls.ToArray(), oily,
    supplied = oily ? "one canonical coarse grit and a 40-turn loose oil film" : "one canonical coarse grit" };
