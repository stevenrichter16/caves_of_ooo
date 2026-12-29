using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
 public sealed class CampSurfaceTrial {
    [Test] public void EstimateRoomSites() {
      var path=Environment.GetEnvironmentVariable("COO_SURFACE_OUTPUT");
      Assert.IsFalse(string.IsNullOrEmpty(path));
      using(var scope=new HaulingContentScope()){
        scope.Seed(64);var m=OverworldZoneManager.CreateDetached(scope.Factory,64,true);
        var panel=scope.Factory.CreateEntity("TimberWallPanel");
        var solid=new PlacementSpec { Solid=true, GroundClass=PlacementCheck.OpenGround };
        var bench=new PlacementSpec { Solid=false, GroundClass=PlacementCheck.OpenGround };
        var method=typeof(PlacementCheck).GetMethod("StoneBacking",BindingFlags.Static|BindingFlags.NonPublic);
        Assert.NotNull(method);
        foreach(var biome in HeldPlaceZones.AllowedBiomes) {
          var candidates=Enumerable.Range(0,WorldMap.Width*WorldMap.Height)
          .Where(i=>m.WorldMap.GetBiome(i%WorldMap.Width,i/WorldMap.Width)==biome)
          .Select(i=>WorldMap.ToZoneID(i%WorldMap.Width,i/WorldMap.Width,0))
          .Where(id=>HeldPlaceZones.RefusalCode(HeldPlaceZones.Classify(m,id))==null).ToArray();
          var step=Math.Max(1,candidates.Length/8);
          foreach(string id in candidates.Where((id,i)=>i%step==0).Take(8)){
            var z=m.GetZone(id);Assert.NotNull(z);
            z.ForEachCell((c,x,y)=>{c.Explored=true;c.IsVisible=true;});
            var check=new PlacementCheck.PlacementBatch(m,z);
            bool[,] valid=new bool[Zone.Width,Zone.Height];
            int rocks=0,runs=0,benches=0,clear=0;
            z.ForEachCell((c,x,y)=>{
              if(c.Occupants.Any(e=>e.HasTag("Wall")) && (bool)method.Invoke(null,new object[]{z,c})){valid[x,y]=true;rocks++;}
            });
            string spot="";
            for(int x=3;x<Zone.Width-3;x++)for(int y=3;y<Zone.Height-3;y++){
             if(!valid[x,y])continue;
             foreach(var dir in new[]{(1,0),(-1,0),(0,1),(0,-1)}){
              int X(int i,int j)=>x+dir.Item2*i+dir.Item1*j;
              int Y(int i,int j)=>y-dir.Item1*i+dir.Item2*j;
              if(!z.InBounds(X(0,5),Y(0,5))||!Enumerable.Range(-2,5).All(i=>valid[X(i,0),Y(i,0)]))continue;
              runs++;
              if(!check.Evaluate(X(0,1),Y(0,1),bench,scope.Factory.CreateEntity("CampBench")).Ok)continue;
              benches++;
              bool ok=true;
              for(int j=1;j<=4;j++)for(int i=-2;i<=2;i++){
                if(Math.Abs(i)==2||j==4)ok&=check.Evaluate(X(i,j),Y(i,j),solid,panel).Ok;
                else ok&=!z.GetCell(X(i,j),Y(i,j)).Occupants.Any(e=>e.GetPart<PhysicsPart>()?.Solid==true);
              }
              if(ok){clear++;if(spot=="")spot=$" wall {x},{y} door {X(0,4)},{Y(0,4)}";}
             }
            }
            File.AppendAllText(path,$"{biome} {id} {rocks} {runs} {benches} {clear}{spot}\n");
          }
        }
      }
    }
 }
}
