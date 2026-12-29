const string owner = "Codex.GleanersBuyerQualification20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")
    || input?.CurrentZone?.ZoneID != "Overworld.11.10.0" || input.TurnManager.TickCount != 1060)
    throw new InvalidOperationException("Run only from the private Gleaners checkpoint");
var zone = input.CurrentZone;
var marker = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "GleanersLoadingMarker");
var well = zone.GetReadOnlyEntities().Single(e => e.GetProperty(CavesOfOoo.Core.GleanersDistrict.RoleKey) == "well");
var wall = zone.GetReadOnlyEntities().Single(e => e.GetProperty(CavesOfOoo.Core.GleanersDistrict.RoleKey) == "crossing");
var wallCell = zone.GetEntityCell(wall);
var home = zone.GetCell(40,8);
var proxy = input.EntityFactory.CreateEntity("GleanersPorter");
var role = proxy.GetPart<CavesOfOoo.Core.LocalPorterPart>();
proxy.RemovePart(role);
proxy.GetPart<CavesOfOoo.Core.BrainPart>().CurrentZone = zone;
var methods = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var route = typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("RouteToCell",methods);
var canWork = typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("CanDoLocalWork",methods);
if (route == null || canWork == null || !zone.CanPlaceFootprint(proxy, home.X, home.Y) || !zone.AddEntity(proxy, home.X, home.Y))
    throw new InvalidOperationException("The proposed steward cannot stand beside the well");
bool removed = false;
try {
    System.Func<object> quote = () => {
        var post = zone.GetEntityCell(marker);
        var outbound = (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)route.Invoke(null,new object[] { proxy, post, zone, null });
        bool ableWell = (bool)canWork.Invoke(null,new object[] { proxy, zone });
        if (outbound == null || outbound.Count == 0) return new { ableWell, outbound=(int?)null, inbound=(int?)null };
        var stopAt=outbound[outbound.Count-1];
        if (!zone.MoveEntity(proxy,stopAt.X,stopAt.Y)) throw new InvalidOperationException("Unable to compare from the actual selected stop cell");
        try {
            System.Func<CavesOfOoo.Core.Cell,bool> atHome = c => c == home;
            var returning = (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)route.Invoke(null,new object[] { proxy,zone.GetEntityCell(well),zone,atHome });
            return new { ableWell, ablePost=(bool)canWork.Invoke(null,new object[] { proxy, zone }), outbound=(int?)outbound.Count, inbound=(int?)returning?.Count,
                post=string.Format("{0},{1}",stopAt.X,stopAt.Y),
                outboundUsesCrossing=outbound.Any(c=>c.X==wallCell.X&&c.Y==wallCell.Y),
                inboundUsesCrossing=returning?.Any(c=>c.X==wallCell.X&&c.Y==wallCell.Y) };
        }
        finally { if (!zone.MoveEntity(proxy,home.X,home.Y)) throw new InvalidOperationException("The controlled candidate could not return to its start"); }
    };
    var intact=quote();
    removed=zone.RemoveEntity(wall);
    if (!removed) throw new InvalidOperationException("The matching crossing could not be opened in the test copy");
    var opened=quote();
    return new { tick=input.TurnManager.TickCount, zone=zone.ZoneID, candidateHome=string.Format("{0},{1}",home.X,home.Y), well=well.ID,
        marker=marker.ID, wall=wall.ID, control="Path queries on a private copy with a stand-in and one removed wall. No walked journey or sale.", intact,opened };
}
finally {
    zone.RemoveEntity(proxy);
    if (removed && !zone.AddEntity(wall,wallCell.X,wallCell.Y)) throw new InvalidOperationException("Private wall could not be restored");
}
