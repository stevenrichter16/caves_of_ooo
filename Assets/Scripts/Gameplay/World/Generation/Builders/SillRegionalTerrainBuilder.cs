using System;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Sill keeps its civic court, square and services. Houses avoid the
    /// regional passages at layout time; the river never bulldozes existing buildings.</summary>
    internal sealed class SillRegionalTerrainBuilder : IZoneBuilder
    {
        public string Name=>"SillRegionalTerrain";
        public int Priority=>3850;
        private readonly SpreadRegionCell region;

        public SillRegionalTerrainBuilder(SpreadRegionCell region) { this.region=region; }

        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            for (int y=0;y<Zone.Height;y++)
            for (int x=0;x<Zone.Width;x++)
            {
                var features=region.TileAt(x,y);
                if(features==SpreadTerrainFeature.None) continue;
                var cell=zone.GetCell(x,y);
                if((features&SpreadTerrainFeature.Road)!=0)
                {
                    // The central square already owns permanent paving. Preserve it
                    // and any other town fixture while connecting the road approach.
                    if (!cell.HasObjectWithTag("Stairs") && !cell.IsInterior && cell.IsPassable())
                    {
                        var grass=cell.Objects.Find(e=>e.BlueprintName=="Grass");
                        if(grass!=null)
                        {
                            if(BuilderSpawn.TryPlace(zone,factory,"RoadStone",x,y)==null)return false;
                            zone.RemoveEntity(grass);
                        }
                    }
                }
                else if ((features&SpreadTerrainFeature.River)!=0)
                {
                    if(cell.IsInterior || !cell.IsPassable())continue;
                    var water=BuilderSpawn.TryPlace(zone,factory,"WaterPuddle",x,y);
                    if(water==null)return false;
                    string flow=region.SillFlowTag(x,y);
                    if (flow!=null) water.SetTag(flow,"0.50");
                    zone.TileState.WriteCoating(x,y,"water",ZoneTileState.Permanent);
                }
                zone.GenReservedCells.Add((x,y));
            }
            return true;
        }
    }
}
