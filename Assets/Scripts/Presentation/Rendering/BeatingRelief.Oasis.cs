using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed class OasisWaterTile : Tile { internal bool Spent; }
    internal sealed class BankFanTile : Tile
    {
        internal byte Layer;
    }

    internal sealed partial class BeatingRelief
    {
        // One lazy page. The existing wind mask drives the water and the
        // separate, under-foot leaf layer. The eight neighbour joins fit the
        // renderer's existing one-cell invalidation radius.
        const int SpringMemory=Count+ExtraSlots, FanStart=3*256, RushStart=FanStart+18, SpentStart=RushStart+6, Wake=SpentStart+3;
        Texture2D oasisSheet;
        Color32[] springPixels;
        Tile[] springTiles;
        int[] wet,leaves;
        internal bool AtOasis { get; private set; }

        internal static Entity OasisAt(Zone zone,int x,int y)
        {
            if(zone?.GetCell(x,y) is not { IsVisible:true,Explored:true,IsInterior:false } cell) return null;
            var state=zone.TileState.Get(x,y);
            if(!FlatPixelStumpMaterialsCatalog.PermanentWater(state) || state.Cold>0 || state.Heat>0
                || state.Charge>0 || state.Residues.Count!=0 || !string.IsNullOrEmpty(state.Cloud))return null;
            Entity pool=null;
            bool sand=false;
            foreach(var e in cell.Occupants)
            {
                if(e.HasPart<LiquidPoolPart>())
                {
                    if(pool!=null || !BeatingOasis.Holds(e,cell) || !WorldResourceActions.DisclosedGroundOccupant(e,zone,cell)
                        || e.HasEffect<FrozenEffect>() || !FlatPixelSillRiverCatalog.OrdinaryPool(e,allowSpent:true))return null;
                    pool=e;
                }
                else if(e.HasTag("Terrain"))
                {
                    if(sand || e.BlueprintName!="Sand" || !FlatPixelBeatingMaterialsCatalog.OrdinaryGround(e)
                        || !WorldResourceActions.DisclosedGroundOccupant(e,zone,cell))return null;
                    sand=true;
                }
            }
            return sand ? pool : null;
        }

        internal static bool ShowsOasis(Zone zone,int x,int y,in FlatPixelGreyboxCell flat)
        {
            if(flat.Remembered || flat.Owner==null || BeatingOasis.Site(zone.ZoneID)==0 ||
                !flat.ForegroundTile || zone.TileState.Get(x,y) is not {IsEmpty:false})return false;
            var water=OasisAt(zone,x,y);
            return water!=null && (flat.Owner==water || flat.Owner.HasTag("Player") ||
                flat.Owner.HasTag("Creature") || flat.Owner.HasTag("Item")) &&
                flat.Owner==PeatWorksRelief.VisibleSource(zone,x,y) &&
                FlatPixelBeatingMaterialsCatalog.IsSupportedZone(zone);
        }

        void CollectPools(Zone zone)
        {
            AtOasis=openFlats && BeatingOasis.Site(zone.ZoneID)!=0;
            if(!AtOasis)return;
            wet??=new int[Zone.Width*Zone.Height];
            leaves??=new int[Zone.Width*Zone.Height];
            Array.Clear(wet,0,wet.Length);
            Array.Clear(leaves,0,leaves.Length);
            foreach(var owner in zone.GetReadOnlyEntitiesWithPart<LiquidPoolPart>())
            {
                var c=zone.GetEntityCell(owner);
                if(c is not {IsVisible:true,Explored:true} || OasisAt(zone,c.X,c.Y)!=owner)continue;
                int i=c.Y*Zone.Width+c.X;
                // An exhausted natural pool is still a permanent coating.
                // Keep the damp hollow but withdraw the depth, shine and wake.
                wet[i]=owner.GetPart<LiquidPoolPart>().Volume>0?1:2;
                int bank=owner.GetIntProperty(BeatingOasis.Bank);
                if(bank is >=1 and <=3)
                {
                    if(c.X==0 || c.X>=Zone.Width-1 || c.Y==0)continue;
                    for(int j=-1;j<=0;j++)
                    for(int k=-1;k<=1;k++)
                        leaves[i+j*Zone.Width+k]=FanStart+(bank-1)*6+(j+1)*3+k+1;
                }
                else if(bank is >=4 and <=9)leaves[i]=RushStart+bank-4;
            }
        }

        internal bool ShingleBank(Zone z,int x,int y)=>Floor(z,x,y)==Gravel;

        int WetShape(int x,int y)
        {
            int At(int u,int v)=>(uint)u<Zone.Width && (uint)v<Zone.Height && wet[v*Zone.Width+u]==1?1:0;
            return At(x,y-1) | At(x+1,y)<<1 | At(x,y+1)<<2 | At(x-1,y)<<3 |
                At(x-1,y-1)<<4 | At(x+1,y-1)<<5 | At(x+1,y+1)<<6 | At(x-1,y+1)<<7;
        }

        void PaintOasis(int x,int y,in FlatPixelGreyboxCell flat,ref Tile ground,ref Tile front,ref Color tint)
        {
            ground=Spring(wet[y*Zone.Width+x]==2?SpentStart+Style(x,y)%3:Style(x,y)%3*256+WetShape(x,y));
            if(flat.Owner.BlueprintName==BeatingOasis.Blueprint)front=null;
            tint=light;
            Fog.Observe(x,y,SeenTerrain.OasisPool);
        }

        bool BankFan(int x,int y,in FlatPixelGreyboxCell flat,Tile ground,ref Tile detail,ref Color tint)
        {
            if(!AtOasis || flat.Remembered || detail)return false;
            int id=leaves[y*Zone.Width+x];
            if(id==0)return false;
            if(ground is not OasisWaterTile)
            {
                // A sand backdrop cannot hide a hazard, footprint, floor edit
                // or new structure. Visitors always sort above the fronds.
                if(ground is not BeatingFloorTile || flat.Owner?.SpatialZone is not Zone z ||
                    z.GetCell(x,y) is not {IsVisible:true,Explored:true} cell ||
                    z.TileState.Get(x,y) is {IsEmpty:false} ||
                    !FlatPixelBeatingMaterialsCatalog.OrdinaryGround(BeatingWildGround.Bed(cell)))return false;
                if(flat.Owner.BlueprintName!="Sand" && !flat.Owner.HasTag("Creature") &&
                    !flat.Owner.HasTag("Player") && !flat.Owner.HasTag("Item"))return false;
            }
            detail=Spring(id);
            tint=standingLight;
            return true;
        }

        void DrawSpring()
        {
            if(oasisSheet)return;
            int size=Wake+1;
            int height=((size+Columns-1)/Columns)*H;
            springTiles=new Tile[size];
            springPixels=new Color32[Width*height];
            void Copy(int index,BeatingForms f,int stride,int offset)
            {
                int start=(index/Columns*H+H-1)*Width+index%Columns*W;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int c=f.Pixels[offset+y*stride+x];
                    if(c!=0)springPixels[start-y*Width+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                }
            }
            var small=new BeatingForms();
            for(int i=0;i<FanStart;i++)
            {
                small.Spring(i%256,i/256);
                Copy(i,small,W,0);
            }
            var fan=new BeatingForms(W*3,H*2);
            for(int a=0;a<3;a++)
            {
                fan.Palm(a);
                for(int n=0;n<6;n++)Copy(FanStart+a*6+n,fan,3*W,n%3*W+n/3*H*3*W);
            }
            for(int i=0;i<6;i++)
            {
                small.WaterRush(i);
                Copy(RushStart+i,small,W,0);
            }
            for(int i=0;i<3;i++)
            {
                small.SpentBank(i);
                Copy(SpentStart+i,small,W,0);
            }
            small.BootWake();
            Copy(Wake,small,W,0);
            oasisSheet=new Texture2D(Width,height,TextureFormat.RGBA32,false)
            {
                name="Oasis banks",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            oasisSheet.SetPixelData(springPixels,0);
            oasisSheet.Apply(false,true);
        }

        internal Tile Heel => Spring(Wake);
        internal Color HeelTint => waterLight;

        Tile Spring(int id)
        {
            DrawSpring();
            if(springTiles[id])return springTiles[id];
            Tile t;
            if(id==Wake)t=ScriptableObject.CreateInstance<Tile>();
            else if(id<FanStart || id>=SpentStart)
            {
                var pool=ScriptableObject.CreateInstance<OasisWaterTile>();
                pool.Spent=id>=SpentStart;
                t=pool;
            }
            else
            {
                var fan=ScriptableObject.CreateInstance<BankFanTile>();
                fan.Layer=(byte)(id>=RushStart?3:1+(id-FanStart)%6/3);
                t=fan;
            }
            var frame=new Rect(id%Columns*W,id/Columns*H,W,H);
            t.sprite=Sprite.Create(oasisSheet,frame,new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
            t.flags=TileFlags.None;
            t.colliderType=Tile.ColliderType.None;
            t.hideFlags=t.sprite.hideFlags=HideFlags.HideAndDontSave;
            t.name=t.sprite.name="Bank "+id;
            return springTiles[id]=t;
        }
    }
}
