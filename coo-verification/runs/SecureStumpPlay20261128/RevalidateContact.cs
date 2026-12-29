if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.EditorApplication.isCompiling || !string.IsNullOrEmpty(CavesOfOoo.Core.SaveGameService.SaveRootOverride)) throw new System.InvalidOperationException("The editor must be idle and unowned");
var root = "/Users/steven/coo-verification/runs/SecureStumpPlay20261128/archives/";
var files = new [] {
    root + "BoxAt8460/50e670c30b6d48feb82756df64bd1cbc/Quick.sav.gz"
};
var graph = typeof(CavesOfOoo.Core.SaveGraphSerializer);
var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var rows = new System.Collections.Generic.List<object>();
System.Func<CavesOfOoo.Core.FindPath,CavesOfOoo.Core.Cell,CavesOfOoo.Core.Zone,object> XyPath=(path,from,zone)=>{
var list=new System.Collections.Generic.List<object>();
int x=from.X,y=from.Y;
foreach(var step in path.Steps) { x+=step.Item1;y+=step.Item2;var cell=zone.GetCell(x,y);
list.Add(new {x,y,pool=System.Linq.Enumerable.Any(cell.Objects,o=>o.HasPart<CavesOfOoo.Core.LiquidPoolPart>())}); }
return list;
};
foreach (var file in files)
{
    using (var raw = System.IO.File.OpenRead(file))
    using (var gzip = new System.IO.Compression.GZipStream(raw, System.IO.Compression.CompressionMode.Decompress))
    {
    var factory = new CavesOfOoo.Data.EntityFactory();
    factory.LoadBlueprints(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Content/Blueprints/Objects").text);
    var reader = new CavesOfOoo.Core.SaveReader(gzip, factory);
    reader.ReadHeader();
    reader.ExpectCheck("GameSession.Begin");
    reader.ReadInt();
    reader.ReadString();
    reader.ReadString();
    int seed = reader.ReadInt();
    string zoneId = reader.ReadString();
    reader.ReadInt();
    reader.ExpectCheck("Player");
    var player = reader.ReadEntityReference();
    reader.ExpectCheck("World");
    reader.ReadEntityReference();
    reader.ExpectCheck("ZoneManager");
    var manager = (CavesOfOoo.Core.OverworldZoneManager)graph.GetMethod("LoadOverworldZoneManager", flags, null, new[] { reader.GetType(), typeof(bool) }, null).Invoke(null, new object[] { reader, false });
    reader.ExpectCheck("TurnManager");
    graph.GetMethod("LoadTurnManager", flags, null, new[] { reader.GetType(), typeof(bool) }, null).Invoke(null, new object[] { reader, false });
    reader.ExpectCheck("MessageLog");
    graph.GetMethod("ReadMessageLog", flags).Invoke(null, new object[] { reader });
    reader.ExpectCheck("PlayerReputation");
    graph.GetMethod("ReadPlayerReputation", flags).Invoke(null, new object[] { reader });
    typeof(CavesOfOoo.Core.SaveReader).GetMethod("ReadEntityBodies", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(bool) }, null).Invoke(reader, new object[] {false});
    var zone = manager.CachedZones[zoneId];
    zone.RebuildEntityCellsFromCells();
    var tiles = graph.Assembly.GetType("CavesOfOoo.Core.SessionTileStateSerializer").GetMethod("ReadOptionalAndEnd", flags)
        .Invoke(null, new object[] { manager, reader });
    if (tiles != null) tiles.GetType().GetMethod("Apply", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(tiles, null);
    var box=System.Linq.Enumerable.Single(zone.GetReadOnlyEntities(),e=>e.ID=="71584");
    var at=zone.GetEntityCell(box);
    var actorRows=new System.Collections.Generic.List<object>();
    foreach (var actor in System.Linq.Enumerable.Where(zone.GetReadOnlyEntities(),e=>e.BlueprintName=="SariSnake"))
    {
        var brain=actor.GetPart<CavesOfOoo.Core.BrainPart>();
        var from=zone.GetEntityCell(actor);
        var path=CavesOfOoo.Core.FindPath.ToContact(zone,actor,box,128,true);
        var result=XyPath(path,from,zone);
        actorRows.Add(new {actor.ID,from.X,from.Y, target=brain.Target == null ? null : brain.Target.ID,
            goal=brain.PeekGoal() == null ? null : brain.PeekGoal().GetType().Name,
            path=path.Usable ? result : null, sight=brain.SightRadius,
            seesBox=CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,from.X,from.Y,at.X,at.Y) });
    }
    rows.Add(new { seed, zoneId, box=box.ID, boxX=at.X,boxY=at.Y, snakes=actorRows});
    }
}
return rows;
