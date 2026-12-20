using System;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string GreenfoldMarker="Overwrit.Greenfold";
        internal OverwritCompositionPlan PendingRimBank;
        public bool HasGreenfold { get; private set; }
        public bool HasSuncut { get; private set; }
        public bool HasRimBank => HasGreenfold || HasSuncut || HasWayside;

        internal static bool RimBankFoundation(Cell ground,Entity owner)
            => ground.Objects.Count==1 && ground.Objects[0]==owner && owner?.BlueprintName=="OverwritGround"
                && (OverwritCompositionPlan.RimFormation(ground.ParentZone?.ZoneID) switch
                {
                    OverwritFormation.GreenRim => owner.GetIntProperty(GreenfoldMarker)==1,
                    OverwritFormation.DryRim => owner.GetIntProperty(SuncutMarker)==1,
                    OverwritFormation.PilgrimageRim => owner.GetIntProperty(WaysideMarker)==1,
                    _ => false
                }) && owner.HasTag("Terrain")
                && !owner.HasTag("Solid") && !owner.HasTag("Creature") && !owner.HasTag("Item")
                && !owner.HasPart<CultivatedSoilPart>() && !owner.HasPart<CropPart>()
                && owner.GetPart<PhysicsPart>() is {Solid:false,Takeable:false};

        // In a stretch with no wild crop assignment, offer soil for the
        // player's own seed beside the last regrowth. No free plant, seed or
        // patch receipt. Keep the original deterministic population intact.
        List<(int score,Cell first,Cell second)> FindRimBeds(OverwritCompositionPlan p,HashSet<Cell> dry)
        {
            bool east=p.OutwardX==1, south=p.Formation==OverwritFormation.DryRim;
            var options=new List<(int score,Cell first,Cell second)>();
            bool Bare(Cell c)=>dry.Contains(c) && !p.IsApproach(c.X,c.Y) && p.IsRim(c.X,c.Y)
                && !c.IsInterior && c.Occupants.Count==1 && c.Objects.Count==1
                && c.Objects[0].BlueprintName=="OverwritGround" && !c.Objects[0].HasTag("Plantable")
                && !c.Objects[0].HasPart<CultivatedSoilPart>();
            for(int i=4;i<(east ? Height-6:Width-10);i++)
            {
                var a=south ? GetCell(i+5,20) : east ? GetCell(74,i) : GetCell(i+5,5);
                var b=south ? GetCell(i+8,19) : east ? GetCell(75,i+2) : GetCell(i+8,4);
                if(!Bare(a) || !Bare(b))continue;
                int score=0;
                for(int k=-4;k<=5;k++)
                for(int j=3;j<=7;j++)
                {
                    var c=east ? GetCell(Width-1-j,i+k) : GetCell(i+5+k,south ? Height-1-j : j);
                    if(c.Objects.Exists(e=>e.BlueprintName=="OverwritNewGrowth"))score++;
                    if(p.IsApproach(c.X,c.Y) || !dry.Contains(c) || c.Objects.Exists(e=>e.HasPart<StairsDownPart>()))score-=6;
                }
                if(score>=0)options.Add((score,a,b));
            }
            options.Sort((a,b)=>a.score!=b.score ? b.score.CompareTo(a.score) :
                east ? a.first.Y.CompareTo(b.first.Y) : a.first.X.CompareTo(b.first.X));
            return options;
        }

        // Fit to the actual pair of beds after population. Never introduce a
        // crop, move its address or draw another generation random number.
        internal void FinishRimBank(OverworldZoneManager manager)
        {
            var p=PendingRimBank;
            PendingRimBank=null;
            if(p==null || LairStacks.HasSavedColumn(manager,ZoneID) || p.ZoneID!=ZoneID || UpperLayout!=null) return;
            bool green=p.Formation==OverwritFormation.GreenRim && (p.OutwardY==-1 || p.OutwardX==1);
            bool south=p.Formation==OverwritFormation.DryRim && p.OutwardY==1;
            bool pilgrim=p.Formation==OverwritFormation.PilgrimageRim && p.OutwardX==1;
            if(!green && !south && !pilgrim)return;
            var origin=GetCell(Width/2,Height/2);
            var keep=new List<Cell>{GetCell(0,p.WestY),GetCell(Width-1,p.EastY),
                GetCell(p.NorthX,0),GetCell(p.SouthX,Height-1)};
            var plants=new List<Cell>(2);
            Entity receipt=null;
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.HasPart<StairsDownPart>()) keep.Add(GetEntityCell(e));
                if(e.HasPart<CropPart>()) plants.Add(GetEntityCell(e));
                if(!e.HasPart<BiomeCropPatchPart>()) continue;
                if(receipt!=null) return;
                receipt=e;
            }
            if(origin.BlocksMovement()) return;
            var dry=SurfaceReach(origin,dry:true,groundOnly:true);
            foreach(var c in keep) if(!dry.Contains(c)) return;
            bool fallow=receipt==null;
            if(fallow)
            {
                if(plants.Count!=0 || BiomeCropPlan.ForZone(manager,ZoneID)!=null)return;
            }
            else
            {
                var ripe=GetEntityCell(receipt);
                if(plants.Count!=2 || plants[0]==plants[1] || !plants.Contains(ripe) ||
                    !ripe.Objects.Exists(e=>e.GetPart<CropPart>() is { GrowthStage:2, HarvestAtMaturity:true, YieldCount:>0 }
                        && e.BlueprintName==receipt.GetPart<BiomeCropPatchPart>().CropBlueprint))return;
                foreach(var c in plants)
                    if(!dry.Contains(c) || !p.IsRim(c.X,c.Y) || CultivatedSoilPart.ExactBed(this,c)==null) return;
                FitRimBank(p,origin,keep,dry,plants,receipt);
                if(!pilgrim || HasRimBank)return;
                // Wild beds can flank opposite sides of the protected road.
                // Keep the whole pair at ground level in that case.
                keep.AddRange(plants);
            }
            // A good-looking pocket can cut off a stretch of low ground.
            // Try another part of the rim before abandoning the whole bank.
            var options=pilgrim ? WaysideBeds(p,dry) : FindRimBeds(p,dry);
            for(int i=0;i<Math.Min(pilgrim?16:8,options.Count);i++)
            {
                plants.Clear();
                plants.Add(options[i].first);
                plants.Add(options[i].second);
                FitRimBank(p,origin,keep,dry,plants,null);
                if(HasRimBank)return;
            }
        }

        IEnumerable<Cell> GreenShoulder(OverwritCompositionPlan p,List<Cell> plants,bool fallow,int trim)
        {
            // Follow the grove. The north lip extends past the patch in a
            // long sweep. The eastern pocket curls back around the new shoots.
            bool east=p.OutwardX==1;
            int Along(Cell c)=>east ? c.Y:c.X;
            int Depth(Cell c)=>east ? Width-1-c.X:c.Y;
            int start=Math.Min(Along(plants[0]),Along(plants[1]));
            int end=Math.Max(Along(plants[0]),Along(plants[1]));
            int inner=Math.Max(Depth(plants[0]),Depth(plants[1]));
            int outer=Math.Min(Depth(plants[0]),Depth(plants[1]));
            int lo=Math.Max(east?1:Math.Min(3,start),start-(east ? 3-trim:fallow?5-trim:9-trim*3));
            int hi=Math.Min(east?Math.Max(Height-3,end):Math.Max(Width-4,end),end+(east ? 5-trim:fallow?10-trim*3:8-trim*2));
            for(int t=lo;t<=hi;t++)
            {
                int edge=Math.Min(t-lo,hi-t);
                int gap=Math.Max(start-t,t-end);
                int back=east ? Math.Min(outer,2+trim) : Math.Max(2,outer-3+trim);
                int lip=Math.Min(7,Math.Max(inner,back+3)+1);
                if(fallow && !east && t>end+1 && t<=end+5)
                {
                    // A second lobe of high turf shelters the empty beds.
                    lip=Math.Min(7,lip+1);
                    back++;
                }
                else if(gap>0)
                {
                    if(east)
                    {
                        if(t>end) lip-=Math.Min(3,gap);
                        else back+=edge==0?1:0;
                    }
                    else
                    {
                        lip-=Math.Min(3,(gap+1)/2);
                        if(t>end+3) back++;
                    }
                    if(edge==0)back++;
                }
                for(int depth=back;depth<=lip;depth++)
                    yield return east ? GetCell(Width-1-depth,t) : GetCell(t,depth);
            }
        }

        void FitRimBank(OverwritCompositionPlan p,Cell origin,List<Cell> keep,HashSet<Cell> dry,
            List<Cell> plants,Entity receipt)
        {
            bool fallow=receipt==null;
            bool south=p.Formation==OverwritFormation.DryRim;
            bool pilgrim=p.Formation==OverwritFormation.PilgrimageRim;
            for(int trim=0;trim<(pilgrim?5:3);trim++)
            {
                var layout=new UpperLevelLayout();
                var approved=new List<Entity>();
                var move=new List<Entity>();
                var shape=pilgrim ? WaysideShoulder(p,plants,keep,trim) :
                    south ? DryShoulder(p,plants,keep,trim) : GreenShoulder(p,plants,fallow,trim);
                foreach(var c in shape)
                {
                    if(!dry.Contains(c) || c.IsInterior || !p.IsRim(c.X,c.Y) || keep.Contains(c)
                        || p.IsApproach(c.X,c.Y) || c.Occupants.Count!=c.Objects.Count ||
                        c.Objects.Count==0 || c.Objects[0].BlueprintName!="OverwritGround") continue;
                    bool bed=plants.Contains(c);
                    bool ok=true;
                    for(int k=1;k<c.Objects.Count;k++)
                    {
                        var item=c.Objects[k];
                        if(item.BlueprintName!="OverwritNewGrowth" && !(bed && (item==receipt || item.HasPart<CropPart>()))) ok=false;
                    }
                    if(!ok || !layout.TryAddSurface(c.X,c.Y,UpperSupport.Solid)) continue;
                    // Retain the original cultivated soil including its rain
                    // clock on the playable surface. No usable bed below it.
                    approved.AddRange(c.Objects);
                    for(int k=bed?0:1;k<c.Objects.Count;k++)move.Add(c.Objects[k]);
                }
                if(layout.Count<10 || !plants.TrueForAll(c=>layout.TrySupport(c.X,c.Y,out _))) continue;
                bool Clean(Cell c)=>c!=null && dry.Contains(c) && !keep.Contains(c) &&
                    c.Objects.Count==1 && c.Occupants.Count==1 && c.Objects[0].BlueprintName=="OverwritGround" &&
                    !c.IsInterior && !plants.Contains(c);
                var exits=new List<(Cell top,Cell foot,Cell away)>();
                void TryFlight(int x,int y,int dx,int dy)
                {
                    var top=GetCell(x,y);
                    var foot=GetCell(x+dx,y+dy);
                    var away=GetCell(x+dx*2,y+dy*2);
                    if(!Clean(top) || !Clean(foot) || !Clean(away) || !Clean(GetCell(x-dx,y-dy)) ||
                        layout.TrySupport(foot.X,foot.Y,out _) || layout.TrySupport(away.X,away.Y,out _) ||
                        !layout.TrySupport(x-dx,y-dy,out _)) return;
                    // The near lip can hide the foot of a side stair. The
                    // far face can cut across its top two treads as well.
                    if((south || pilgrim) && dx!=0 && (layout.TrySupport(foot.X,foot.Y-1,out _) ||
                        layout.TrySupport(foot.X,foot.Y+1,out _) ||
                        layout.TrySupport(away.X,away.Y+1,out _)))return;
                    // A recessed flight needs both cheeks on the same face.
                    if(dy>0 && (!layout.TrySupport(x-1,y,out _) || !layout.TrySupport(x+1,y,out _) ||
                        layout.TrySupport(x-1,y+1,out _) || layout.TrySupport(x+1,y+1,out _)))return;
                    exits.Add((top,foot,away));
                }
                foreach(var pair in layout.Supports)
                {
                    var pos=pair.Key;
                    TryFlight(pos.x,pos.y,-1,0);
                    TryFlight(pos.x,pos.y,1,0);
                    TryFlight(pos.x,pos.y,0,1);
                }
                int best=-1,a=-1,b=-1;
                for(int i=0;i<exits.Count;i++)
                for(int j=i+1;j<exits.Count;j++)
                {
                    var left=exits[i];var right=exits[j];
                    int span=Math.Abs(left.top.X-right.top.X)+Math.Abs(left.top.Y-right.top.Y);
                    if(span<4 || left.foot==right.away || right.foot==left.away || left.away==right.away) continue;
                    int score=span+((left.top.Y==left.foot.Y)!=(right.top.Y==right.foot.Y) ? 6:0);
                    // On the southern shoulder, favor a straight crossing
                    // with no dogleg over a return along the same edge.
                    if(south && left.top.Y==left.foot.Y && right.top.Y==right.foot.Y &&
                        left.foot.X-left.top.X!=right.foot.X-right.top.X)
                    {
                        score+=24-4*Math.Abs(left.foot.Y-right.foot.Y);
                        if(left.top.Y==right.top.Y)
                        {
                            bool direct=true;
                            for(int x=Math.Min(left.top.X,right.top.X);x<=Math.Max(left.top.X,right.top.X);x++)
                                if(!layout.TrySupport(x,left.top.Y,out _)){direct=false;break;}
                            if(direct)score+=10;
                        }
                    }
                    if(pilgrim)
                        score+=WaysideScore(left.top,left.foot,right.top,right.foot);
                    if(score>best){best=score;a=i;b=j;}
                }
                bool Add(int i)=>layout.TryAddStair(exits[i].foot.X,exits[i].foot.Y,exits[i].top.X,exits[i].top.Y);
                if(best<0 || !Add(a) || !Add(b) || !InstallUpperLevel(layout,false,approved)) continue;
                bool accepted=false;
                try
                {
                    foreach(var e in move)
                    {
                        var c=GetEntityCell(e);
                        if(!PlaceEntity(e,GetCell(c.X,c.Y,WalkLevel.Upper))) return;
                    }
                    var low=SurfaceReach(origin,dry:true,groundOnly:true);
                    bool accessible=true;
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) accessible=false;
                    var high=SurfaceReach(GetCell(plants[0].X,plants[0].Y,WalkLevel.Upper),sameLevel:true);
                    if(!accessible || high.Count!=layout.Count) continue;
                    foreach(var c in plants)
                    {
                        var bed=GetCell(c.X,c.Y,WalkLevel.Upper);
                        if(!high.Contains(bed) || (!fallow && CultivatedSoilPart.ExactBed(this,bed)==null) ||
                            !(high.Contains(GetCell(c.X-1,c.Y,bed.Level)) || high.Contains(GetCell(c.X+1,c.Y,bed.Level)) ||
                              high.Contains(GetCell(c.X,c.Y-1,bed.Level)) || high.Contains(GetCell(c.X,c.Y+1,bed.Level))))accessible=false;
                    }
                    foreach(int i in new[]{a,b})
                    {
                        var (top,foot,away)=exits[i];
                        var landing=GetCell(top.X,top.Y,WalkLevel.Upper);
                        if(!low.Contains(foot) || !low.Contains(away) || !high.Contains(landing) ||
                            StepDestination(foot,top.X,top.Y)!=landing || StepDestination(landing,foot.X,foot.Y)!=foot)accessible=false;
                    }
                    if(!accessible)continue;
                    if(fallow)
                    {
                        foreach(var c in plants)
                        {
                            var terrain=GetCell(c.X,c.Y,WalkLevel.Upper).Objects[0];
                            terrain.SetTag("Plantable");
                            NotifyEntityTagAdded(terrain,"Plantable");
                            terrain.AddPart(new CultivatedSoilPart());
                        }
                    }
                    foreach(var pair in layout.Supports)
                    {
                        var baseCell=GetCell(pair.Key.x,pair.Key.y);
                        if(baseCell.Objects.Count!=0)baseCell.Objects[0].SetIntProperty(pilgrim?WaysideMarker:south?SuncutMarker:GreenfoldMarker,1);
                    }
                    RegisterSurfaceAccess(layout,rimBank:true);
                    accepted=true;
                    Diag.Record("worldgen",pilgrim?"WaysideOpened":south?"SuncutOpened":"GreenfoldOpened",payload:new{zoneId=ZoneID,area=layout.Count,bed=receipt?.ID});
                    return;
                }
                finally
                {
                    if(!accepted)
                    {
                        RemoveUnoccupiedSurface(layout);
                        foreach(var e in move)
                        {
                            var c=GetEntityCell(e);
                            if(c.Level==WalkLevel.Upper) PlaceEntity(e,GetCell(c.X,c.Y));
                        }
                    }
                }
            }
        }
    }
}
