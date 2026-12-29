if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.EditorApplication.isCompiling || !string.IsNullOrEmpty(CavesOfOoo.Core.SaveGameService.SaveRootOverride)) throw new System.InvalidOperationException("The editor must be idle and unowned");
var root = "/Users/steven/coo-verification/checkpoints/FishActivity20261127/";
var files = new [] {
    root + "Due8450/50e670c30b6d48feb82756df64bd1cbc/Quick.sav.gz"
};
var graph = typeof(CavesOfOoo.Core.SaveGraphSerializer);
var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var rows = new System.Collections.Generic.List<object>();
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
    var trap = System.Linq.Enumerable.SingleOrDefault(zone.GetReadOnlyEntities(), e => e.ID == "71547");
    if (trap == null) { rows.Add(new { file, zoneId, total=zone.GetReadOnlyEntities().Count, traps=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(zone.GetReadOnlyEntities(), e => e.BlueprintName != null && e.BlueprintName.IndexOf("Trap",System.StringComparison.OrdinalIgnoreCase)>=0), e => new {e.ID,e.BlueprintName} )) }); continue; }
    var at = zone.GetEntityCell(trap);
    var p = zone.GetEntityCell(player);
    var place = new CavesOfOoo.Core.PlacementCheck.PlacementBatch(manager,zone);
    var box = CavesOfOoo.Core.PackableFixtureRegistry.Get("camp-box").Spec;
    var snakeRows = new System.Collections.Generic.List<object>();
    var candidates = new System.Collections.Generic.List<object>();
    var directions = new[] { System.Tuple.Create(0,-1), System.Tuple.Create(1,0), System.Tuple.Create(0,1), System.Tuple.Create(-1,0), System.Tuple.Create(1,-1), System.Tuple.Create(1,1), System.Tuple.Create(-1,1), System.Tuple.Create(-1,-1) };
    var snakes = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(zone.GetReadOnlyEntities(), e => e.BlueprintName == "SariSnake" && !CavesOfOoo.Core.CombatSystem.IsDeathHandled(e) && e.GetStatValue("Hitpoints") > 0));
    foreach (var snake in snakes)
    {
        var s = zone.GetEntityCell(snake);
        snakeRows.Add(new { snake.ID, s.X, s.Y, hp=snake.GetStatValue("Hitpoints") });
    }
    for (int x = 44; x <= 46; ++x)
    for (int y = 12; y <= 14; ++y)
    {
        if (!zone.InBounds(x,y)) continue;
        var result = place.Evaluate(x,y,box);
        if (!result.Ok) { candidates.Add(new {x, y, placement = result.Reasons}); continue; }
        var contacts = new System.Collections.Generic.List<object>();
        foreach (var direction in directions)
        {
            var contact = zone.GetCell(x + direction.Item1,y + direction.Item2);
            if (contact == null || !contact.IsPassable() || CavesOfOoo.Core.PlacementCheck.Hazard(zone,contact)) continue;
            var accesses = new System.Collections.Generic.List<object>();
            foreach (var snake in snakes)
            {
                var s = zone.GetEntityCell(snake);
                var path = CavesOfOoo.Core.FindPath.Search(zone,s.X,s.Y,contact.X,contact.Y,actor:snake,avoidHazards:true);
                if (!path.Usable) continue;
                int sx=s.X, sy=s.Y;
                bool crossesProposedBox=false;
                var walked = new System.Collections.Generic.List<object>();
                foreach (var step in path.Steps)
                {
                    sx+=step.Item1; sy+=step.Item2;
                    if (sx==x && sy==y) crossesProposedBox=true;
                    var ground = zone.GetCell(sx,sy);
                    walked.Add(new {x=sx,y=sy, pool=System.Linq.Enumerable.Any(ground.Objects, o => o.HasPart<CavesOfOoo.Core.LiquidPoolPart>()), player=p.X==sx && p.Y==sy, creatures=System.Linq.Enumerable.Count(ground.Objects,o=>o.HasTag("Creature"))});
                }
                if (!crossesProposedBox) accesses.Add(new { snake.ID, steps=path.Steps.Count, walked });
            }
            contacts.Add(new { contact.X, contact.Y, accesses });
        }
        candidates.Add(new { x, y, placement = result.Reasons, contacts });
    }
    rows.Add(new { archive = file.Split('/')[file.Split('/').Length-3], seed, zoneId, trap=new { trap.ID,trap.BlueprintName,at.X,at.Y }, player=new { p.X,p.Y }, snakes=snakeRows, candidates });
    }
}
return rows;
