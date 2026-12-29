var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var manager=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var map=manager.WorldMap;
var candidates=(from y in Enumerable.Range(0,CavesOfOoo.Core.WorldMap.Height) from x in Enumerable.Range(0,CavesOfOoo.Core.WorldMap.Width)
                where map.GetBiome(x,y)==CavesOfOoo.Core.BiomeType.Grovelands&&CavesOfOoo.Core.WorldMapAuthoring.TierAt(x,y)==3
                orderby Math.Abs(x-6)+Math.Abs(y-6) select new{x,y,cached=manager.CachedZones.ContainsKey(CavesOfOoo.Core.WorldMap.ToZoneID(x,y,0)),poi=map.GetPOI(x,y)!=null}).Take(18).ToArray();
return candidates;
