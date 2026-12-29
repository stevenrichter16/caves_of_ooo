var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var manager=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var result=(from y in Enumerable.Range(0,20) from x in Enumerable.Range(0,20) let poi=manager.WorldMap.GetPOI(x,y) let tier=CavesOfOoo.Core.WorldMapAuthoring.TierAt(x,y) where poi!=null&&Math.Abs(x-6)+Math.Abs(y-2)<15 orderby Math.Abs(x-6)+Math.Abs(y-2) select new{x,y,tier,name=poi.ToString(),type=poi.GetType().Name}).Take(20).ToArray();
return new{lampwell=CavesOfOoo.Core.WorldMapAuthoring.TierAt(12,3),nearby=result};
