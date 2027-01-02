using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private CinderholdCompositionPlan foundry;
        private int foundrySeed;

        private void PrepareIronTown(Zone zone)
        {
            int seed=WorldLocationContext.For(zone).WorldSeed;
            if(foundry!=null && seed==foundrySeed)return;
            foundrySeed=seed;
            foundry=CinderholdCompositionPlan.Create(zone.ZoneID,seed,true,true,true,true);
        }

        private static int ShiftIndex(CinderholdCompositionPlan.Room room) => room.Role switch
        {
            "LedgerOffice"=>0,"ForgeWorkshop"=>1,"WorkersHouse"=>2,_=>3
        };

        int FoundryMasonry(int x,int y,int mask)
        {
            for(int i=0;i<foundry.Rooms.Count;i++)
            {
                var r=foundry.Rooms[i];
                if(x<r.X || x>=r.X+r.Width || y<r.Y || y>=r.Y+r.Height)continue;
                if(foundry.ObjectAt(x,y)!="SandstoneWall")return -1;
                int k=ShiftIndex(r);
                int dx=x-r.DoorX;
                // Public openings are three cells wide. Dress only their
                // two remaining jambs, never the walkable central strip.
                if(y==r.DoorY && Math.Abs(dx)==2 && mask==(dx<0?8:2))
                    return Art.IPier+k*2+(dx>0?1:0);
                if(mask!=10 || y!=(r.DoorY==r.Y?r.Y+r.Height-1:r.Y))return -1;
                int length=k==0?9:k==1?13:k==2?9:7;
                int u=x-r.X-(k==1?3:(r.Width-length)/2);
                if(u<0 || u>=length)return -1;
                return (k==0?Art.ICount:k==1?Art.IForge:k==2?Art.IPegs:Art.IRest)+u;
            }
            int start=foundry.ObjectAt(46,8)=="SandstoneWall"?45:47;
            if(y==(start==45?8:15) && x>=start && x<start+3 && foundry.ObjectAt(x,y)=="SandstoneWall")
            {
                int v=x-start;
                if(mask==(v==0?2:v==1?10:8))return Art.IScreen+v;
            }
            return -1;
        }

        private int? ShiftProp(Zone zone,Entity q,int x,int y)
        {
            var at=zone.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(zone,at,q,out var render))return null;
            if(q.BlueprintName==CinderholdReclamation.Blueprint &&
                q.HasTag("Item") && PlainForm(q,"/") && render.ColorString=="&R" &&
                q.GetPart<MaterialProcessInputPart>()?.ParentEntity==q &&
                q.GetPart<PhysicsPart>() is {Takeable:true,InInventory:null,Equipped:null})return Art.ITool;
            if(q.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(q))
                return Art.THob+(q.GetPart<ThermalPart>().IsAflame &&
                    !q.GetPart<FuelPart>().IsExhausted?1:0);
            if(!TownFixture(zone,q,at,out var r))return null;
            switch(q.BlueprintName)
            {
                case "SmithAnvil" when r.RenderString=="=" && r.RenderLayer==4 &&
                    q.GetPart<ProductionBenchPart>() is {Goods:"IronSpikeComponent"} bench &&
                    bench.ParentEntity==q && q.HasTag("Furniture"): return Art.IDressing;
                case "PhysicalObject" when r.RenderString=="%" && r.RenderLayer==3 &&
                    q.GetPart<LocalYieldPart>() is {Goods:"Starapple",StoreOnSite:true} fruit &&
                    fruit.ParentEntity==q && fruit.Site==zone.ZoneID && fruit.X==x && fruit.Y==y:
                    return Art.IBough;
                case "CinderholdNoticeBoard" when r.RenderString=="I" && q.HasPart<ExaminablePart>():
                    return Art.IBoard;
                case CinderholdOilRecovery.Blueprint when r.RenderString=="u" &&
                    q.GetPart<ContainedLiquidSourcePart>()?.ParentEntity==q &&
                    q.GetPart<ContainerPart>()?.ParentEntity==q: return Art.ITray;
                case "Well" when r.RenderString=="O" && q.GetPart<WellPart>() is { } w && w.ParentEntity==q:
                    var water=q.GetPart<LiquidPoolPart>();
                    if(water!=null && (water.ParentEntity!=q || water.LiquidId!="water"))return null;
                    return Art.IWater+((water?.Volume ?? w.Stock)==0?1:0);
                case "WatchLantern" when r.RenderString=="!" && q.GetPart<LightSourcePart>()?.ParentEntity==q:
                    return Art.TSignal+(WarmLamp(zone,q,out _)?2:0);
                case "Oven" when r.RenderString=="#": return Art.TOven+1;
                case "Chest": case "TinkersForge": return null;
            }
            return Furniture(q,r,x,y);
        }

        private static int Haulage(Zone zone,int x,int y)
        {
            if(x>=32 && x<38 && y>=12 && y<16)return Art.IDrag+(x-32)+6*(y-12);
            if(x>=41 && x<47 && y>=9 && y<=12)return Art.IDrag+24+(x-41)+6*(y-9);
            int n=Art.TownGrain(x,y);
            if(y<9 && x is 42 or 43)return Art.INorthRuts+(n&7);
            if(y>=16 && x is 35 or 36)return Art.ISouthRuts+(n&7);
            return Art.ISkid+16*(n&3)+CurrentRoad(zone,x,y);
        }

        private Tile WorkshopFloor(Zone zone,int x,int y,Entity owner)
        {
            // Keep the flame under a real walker, with the neighbouring
            // hood and floor light tied to the same disclosed station.
            if(owner!=null && FlatPixelSoddenTravelCatalog.BoardCover(owner) &&
                WorkHearth(zone,x,y))return town.Get(Art.ISpark);

            for(int i=0;i<foundry.Rooms.Count;i++)
            {
                var r=foundry.Rooms[i];
                if(x<=r.X || x>=r.X+r.Width-1 || y<=r.Y || y>=r.Y+r.Height-1)continue;
                int u=x-r.DoorX;
                if(Math.Abs(u)>1)return null;
                int k=ShiftIndex(r);
                if(Math.Abs(y-r.DoorY)==1)
                    return town.Get(Art.IThreshold+k*3+u+1);
                if(k==0 && y>=r.Y+3 && y<=r.Y+4)
                    return town.Get(Art.IMat+3*(y-r.Y-3)+u+1);
                if(k!=1)return null;
                int v=y-(r.Y+3);
                if(Math.Abs(v)>1 || !WorkHearth(zone,r.DoorX,r.Y+3))return null;
                if(v==-1 && u==0 && owner?.BlueprintName=="StoneFloor")return town.Get(Art.IHood);
                return town.Get(Art.IHearth+(v+1)*3+u+1);
            }
            return null;
        }

        private static bool WorkHearth(Zone zone,int x,int y)
        {
            var c=zone.GetCell(x,y);
            if(c is not {IsVisible:true,Explored:true})return false;
            foreach(var item in c.Occupants)
            {
                if(item.BlueprintName!="TinkersForge" ||
                    !FlatPixelFallbackCatalog.CurrentOwner(zone,c,item,out _) ||
                    TownSubject(zone,item)!=Art.ShopForge)continue;
                var top=VisibleSource(zone,x,y);
                return top==item || FlatPixelSoddenTravelCatalog.BoardCover(top);
            }
            return false;
        }
    }
}
