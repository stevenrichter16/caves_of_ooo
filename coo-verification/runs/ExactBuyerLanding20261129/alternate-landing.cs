const string owner = "Codex.ExactBuyerLanding20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Outside the private buyer trial");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z = input.CurrentZone;
var marker = z.GetReadOnlyEntities().Single(e => e.BlueprintName == "GleanersLoadingMarker");
var buy = marker.GetPart<CavesOfOoo.Core.GleanersClayBuyerPart>();
var route = typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("Route",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
var flexible = (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)route.Invoke(null, new object[] { buy.Buyer, marker, z, null });
var landing = flexible?.LastOrDefault() ?? z.GetEntityCell(buy.Buyer);
return new { bound = new[] { buy.PickupX, buy.PickupY }, available = flexible != null,
    boundAlternative = new[] { landing.X, landing.Y }, steps = flexible?.Count, tick = input.TurnManager.TickCount };
