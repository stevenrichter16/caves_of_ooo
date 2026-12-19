using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        internal BeatingCompositionPlan PendingDunes;
        const string DuneMarker="Beating.DunePass";
        internal const string RidgeCloth="Beating.RidgeCloth";
        public bool HasDunePass { get; private set; }

        // Both original terrain entities stay in place. This is the same
        // steep sand as before, with a walkable cap and two cuts in its lip.
        static bool SteepSand(Cell c)
        {
            if(c?.Objects.Count!=2) return false;
            var sand=c.Objects[0];
            var crest=c.Objects[1];
            return sand?.BlueprintName=="Sand" && crest?.BlueprintName=="DuneCrest" &&
                   sand.GetPart<PhysicsPart>()?.Solid!=true && !sand.HasTag("Solid") &&
                   crest.GetPart<PhysicsPart>()?.Solid==true && crest.HasTag("Solid") &&
                   !sand.HasTag("Creature") && !crest.HasTag("Creature");
        }

        internal static bool DuneFoundation(Cell c)
            => SteepSand(c) && c.Objects[0].GetIntProperty(DuneMarker)==1;

        // Fixed public shade shares the kit's normal cover and damage rules.
        // The public fixture cannot be packed into an extra kit.
        internal static Entity FixedCanopy(EntityFactory factory,string marker,string name,string description)
        {
            var cloth=factory.CreateEntity("CampAwning");
            if(cloth?.GetPart<PackableFixturePart>() is not PackableFixturePart kit ||
               cloth.GetPart<PhysicsPart>() is not PhysicsPart physical ||
               cloth.GetPart<ShadePart>() is not ShadePart shade || shade.Radius!=1 ||
               cloth.GetPart<RenderPart>() is not RenderPart render ||
               cloth.GetPart<ExaminablePart>() is not ExaminablePart examine) return null;
            cloth.RemovePart(kit);
            cloth.SetIntProperty(marker,1);
            physical.Takeable=false;
            physical.Solid=false;
            render.DisplayName=name;
            examine.Text=description;
            cloth.AddPart(new DestructiblePart { HP=12, MaxHP=12 });
            return cloth;
        }

        sealed class Dune
        {
            internal readonly List<Cell> Sand=new();
            internal int Left=Width,Right,Rear=Height,Front,Rank;
            internal Cell Cut,End,Tent;
            internal int Side;
        }

        // Use complete native ridges, including their taper and one-cell
        // jogs. Never bridge the valley, fill a saddle or move a brush stand.
        internal void FinishDunes(EntityFactory factory)
        {
            var site=PendingDunes;
            PendingDunes=null;
            if(site==null || site.ZoneID!=ZoneID || site.Formation!=Formation.DuneBelt || UpperLayout!=null ||
               !factory.Blueprints.ContainsKey("CampAwning") || !factory.Blueprints.ContainsKey("Bones")) return;
            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement()) return;
            var low=SurfaceReach(origin);
            if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
               !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1)) ||
               !low.Contains(GetCell(site.FocalX,site.FocalY))) return;
            foreach(var e in GetReadOnlyEntities())
                if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e))) return;

            bool Bare(int x,int y)
            {
                var c=GetCell(x,y);
                return c!=null && low.Contains(c) && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Sand"
                    && TileState.Get(x,y) is not { IsEmpty:false };
            }
            bool Native(int x,int y)=>site.ObjectAt(x,y)=="DuneCrest";
            var visited=new bool[Width,Height];
            var dunes=new List<Dune>();
            for(int y=1;y<Height-1;y++)
            for(int x=1;x<Width-1;x++)
            {
                if(visited[x,y] || !Native(x,y)) continue;
                var d=new Dune();
                bool clear=true;
                void Visit(int i,int j)
                {
                    if(!Native(i,j) || visited[i,j]) return;
                    visited[i,j]=true;
                    var c=GetCell(i,j);
                    d.Sand.Add(c);
                    d.Left=Math.Min(d.Left,i); d.Right=Math.Max(d.Right,i);
                    d.Rear=Math.Min(d.Rear,j); d.Front=Math.Max(d.Front,j);
                    if(!SteepSand(c) || c.IsInterior || site.IsApproach(i,j) ||
                       TileState.Get(i,j) is { IsEmpty:false }) clear=false;
                }
                Visit(x,y);
                for(int k=0;k<d.Sand.Count;k++)
                {
                    var c=d.Sand[k];
                    Visit(c.X-1,c.Y); Visit(c.X+1,c.Y); Visit(c.X,c.Y-1); Visit(c.X,c.Y+1);
                }
                if(!clear || d.Sand.Count is <24 or >120 || d.Right-d.Left<8) continue;
                // A lateral approach near the central gap, and a south-facing
                // slope further along the ridge. Both need a run-out at each end.
                int sideCost=int.MaxValue,frontCost=int.MaxValue,tentCost=int.MaxValue;
                foreach(var c in d.Sand)
                for(int side=-1;side<=1;side+=2)
                {
                    int i=c.X,j=c.Y;
                    int cost=4*Math.Abs(i-origin.X)+Math.Abs(j-origin.Y);
                    if(cost>=sideCost || Native(i+side,j+1) || !Native(i-side,j) || !Bare(i+side,j) || !Bare(i+2*side,j)) continue;
                    sideCost=cost;d.End=c;d.Side=side;
                }
                if(d.End==null) continue;
                foreach(var c in d.Sand)
                {
                    int i=c.X,j=c.Y,dist=Math.Abs(i-d.End.X);
                    if(dist>=5 && Native(i,j-1) && Bare(i,j+1) && Bare(i,j+2))
                    {
                        int cost=Math.Abs(dist-(d.Right-d.Left)*2/3)*3+Math.Abs(j-origin.Y);
                        if(cost<frontCost) { frontCost=cost; d.Cut=c; }
                    }
                    // Peg the cloth on a full three-by-three top. No pole or
                    // corner may project into a lower lane or onto either step.
                    int score=Math.Abs(dist-5)*4+Math.Abs(j-origin.Y);
                    if(dist<2 || score>=tentCost) continue;
                    bool wide=true;
                    for(int a=i-1;a<=i+1;a++)
                    for(int b=j-1;b<=j+1;b++) if(!Native(a,b)) wide=false;
                    if(wide) { tentCost=score; d.Tent=c; }
                }
                if(d.Cut==null) continue;
                d.Rank=sideCost+Math.Abs(d.Sand.Count-65)/3;
                dunes.Add(d);
            }
            dunes.Sort((a,b)=>a.Rank!=b.Rank ? a.Rank-b.Rank : a.Left!=b.Left ? a.Left-b.Left : a.Rear-b.Rear);
            var main=dunes.Find(d=>d.Tent!=null);
            if(main==null) return;
            // A nearby opposing spur can hold a second destination across
            // the gap. Leave an open hollow and quiet stretches elsewhere.
            var addr=WorldMap.FromZoneID(ZoneID);
            Dune other=null;
            if(((site.Seed+addr.x+addr.y)&1)!=0)
                other=dunes.Find(d=>d!=main && d.Side!=main.Side &&
                    Math.Abs(d.End.X-main.End.X)<=16 && Math.Abs(d.End.Y-main.End.Y)<=6 &&
                    (d.Right<main.Left || d.Left>main.Right));

            var plan=new UpperLevelLayout();
            var foundation=new List<Entity>();
            bool Raise(Dune d)
            {
                foreach(var c in d.Sand)
                {
                    if(!plan.TryAddSurface(c.X,c.Y,UpperSupport.Solid)) return false;
                    foundation.AddRange(c.Objects);
                }
                return plan.TryAddStair(d.End.X+d.Side,d.End.Y,d.End.X,d.End.Y) &&
                       plan.TryAddStair(d.Cut.X,d.Cut.Y+1,d.Cut.X,d.Cut.Y);
            }
            if(!Raise(main) || other!=null && !Raise(other) || !InstallUpperLevel(plan,false,foundation)) return;
            bool kept=false;
            Entity cloth=null,bones=null;
            try
            {
                var street=SurfaceReach(origin,groundOnly:true);
                if(!low.SetEquals(street)) return;
                var reach=SurfaceReach(origin);
                foreach(var c in UpperCells)
                    if(!reach.Contains(c)) return;
                cloth=FixedCanopy(factory,RidgeCloth,"ridge awning",
                    "Waxed cloth pegged into the crest. Stand within one step on the ridge for shade.");
                if(cloth?.GetPart<ShadePart>() is not ShadePart shade) return;
                var tent=main.Tent;
                if(!AddEntity(cloth,tent.X,tent.Y,WalkLevel.Upper) || !shade.Shading ||
                   !ShadePart.CoversFromAbove(this,GetEntityCell(cloth))) return;
                if(other!=null)
                {
                    var find=other.Tent ?? other.Sand.Find(c=>Math.Abs(c.X-other.End.X)>=3 && Math.Abs(c.X-other.Cut.X)>=2);
                    bones=factory.CreateEntity("Bones");
                    if(find==null || bones?.GetPart<HarvestablePart>()?.YieldBlueprint!="Bone" ||
                       !AddEntity(bones,find.X,find.Y,WalkLevel.Upper) || GetEntityCell(bones).BlocksMovement()) return;
                }
                foreach(var c in UpperCells) GetCell(c.X,c.Y).Objects[0].SetIntProperty(DuneMarker,1);
                RegisterSurfaceAccess(plan,dune:true);
                kept=true;
                Diag.Record("worldgen","DunePassOpened",payload:new {zoneId=ZoneID,cells=plan.Count,paired=other!=null});
            }
            finally
            {
                if(!kept)
                {
                    if(cloth?.SpatialZone==this) RemoveEntity(cloth);
                    if(bones?.SpatialZone==this) RemoveEntity(bones);
                    RemoveUnoccupiedSurface(plan);
                }
            }
        }
    }
}
