using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int Scoured=((Landing+21+Columns-1)/Columns)*Columns, Cactus=Scoured+64, Ribs=Cactus+6,
            Rag=Ribs+4, Strongbox=Rag+1, Count=Strongbox+2;
        bool abandoned;

        // Landmark addresses are deliberately outside the wilderness plan.
        // Check the receiving world, even for a zone with the expected name.
        static bool RetiredPost(Zone z)=>z?.ZoneID switch
        {
            OverworldZoneManager.AbandonedCounterZoneA=>FlatPixelBeatingMaterialsCatalog.OpenSurface(z,19,18),
            OverworldZoneManager.AbandonedCounterZoneB=>FlatPixelBeatingMaterialsCatalog.OpenSurface(z,19,19),
            _=>false
        };

        void LoadSupplement(int id)
        {
            if(id>=Indigo && id<Frontier && !encampments)
            {
                DrawEncampments();
                encampments=Upload(Indigo,Frontier);
            }
            if(id>=Track && id<Indigo && !crossings)
            {
                DrawCrossings();
                crossings=Upload(Track,Indigo);
            }
        }

        Tile Remnant(Zone z,int x,int y,in FlatPixelGreyboxCell flat,RenderPart r)
        {
            var e=flat.Owner;
            if(e.HasTag("Item") || e.GetPart<PhysicsPart>() is not {InInventory:null,Equipped:null}
                || e.GetPart<DestructiblePart>() is { Gone:true }
                || !string.IsNullOrEmpty(r.GlyphVariants)) return null;
            int v=Style(x,y);
            switch(e.BlueprintName)
            {
                case "SandstoneWall":
                    if(FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(e,x,y)<0)return null;
                    int shape=Shape(z,x,y,Wall);
                    return Get(e.GetProperty("SecondExploration.Stamp")=="AbandonedCounter"
                        ? Scoured+(shape-Wall):shape);
                case "StoneWall" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)>=0:
                    return Get(Shape(z,x,y,Stone));
                case "DuneCrest" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)>=0:
                    return Get(Shape(z,x,y,Crest));
                case "BrinePool":
                    int f=FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,z.TileState.Get(x,y),x,y);
                    return f is >=20 and <28 ? Get(Shape(z,x,y,f<24?Pool:Film)) : null;
                case "TarSeep":
                    int tar=FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,z.TileState.Get(x,y),x,y);
                    return tar<0?null:Get(Join(tar==0?Seep:Trace,x,y,0));
                case "DryBrush" when FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(e):return Get(Grass+v%12);
                case "Bones" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)==29:return Get(Ribs+v%4);
                case "Rock" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)>=0:return Get(Boulder+v%8);
                case "PaleSaltVein" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)==28:return Get(Seam+v%4);
                case "Saltbriar" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)>=0:return Get(Briar+v%6);
                case "Pillar" when r.RenderString=="I":return Get(Pillar);
                case "Cactus" when r.RenderString=="t" && e.GetPart<PhysicsPart>().Solid:return Get(Cactus+v%6);
                case "FrontierClothScreen" when r.RenderString=="#" && e.HasPart<ReclaimClothPart>():return Get(Rag);
                case "CounterStoreChest" when r.RenderString=="=" && e.HasPart<LockPart>()
                    && e.GetPart<ContainerPart>() is ContainerPart chest:return Get(Strongbox+(chest.IsLocked?1:0));
                case "TentWall" or "GuestClothPole" or "TentRightHost" or "Well" or "WellGroundMarker":
                    return GuestBody(z,x,y,flat,r);
                default:return null;
            }
        }

        void DrawRetreat()
        {
            // Only the surviving masonry of the withdrawn posts has this
            // old red stripe. Keep the stone silhouette and all joins intact.
            for(int k=0;k<64;k++)
            {
                Start(Scoured+k);
                Bond(k%16,k/16,false);
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    var p=drawing[(oy-y)*Width+ox+x];
                    bool stripe=p.r==0xaa && p.g==0x36 && p.b==0x24;
                    int c=stripe ? 0x9c3930 : (p.r<<16)|(p.g<<8)|p.b;
                    if(stripe && N(4)!=0)c=N(3)==0?0x9e6546:0xca8959;
                    else if(!stripe)c=Mix(c,0xe0b477,p.r<100?12:30);
                    Dot(x,y,c);
                }
                int u=3+N(8);
                for(int j=0;j<6;j++)
                {
                    Bar(u,1+j,1+j%2,0x995d43);
                    if(j%2==0)Dot(u+1,j,0xf3cf86);
                    u+=N(3)-1;
                }
            }
            for(int k=0;k<6;k++)
            {
                Start(Cactus+k);Foot();
                int x=6+k%3,t=k switch { 2=>10,3=>6,4=>8,5=>1,_=>2+k };
                if(k is 2 or 4)
                {
                    Box(x-5,t+5,11,5,0x3c382c); Box(x-4,t+3,9,10,0x35392b);
                    for(int j=-3;j<=3;j+=2)
                    {
                        int y=t+2+System.Math.Abs(j);
                        Box(x+j,y,2,20-y,j<0?0x9b9a47:0x657139);
                        Box(x+j+1,y+1,1,19-y,0x414b2f);
                        Dot(x+j,y-1,0xe6cf75); Dot(x+j+1,y+2,0xb28d45);
                    }
                    Bar(x-2,t+1,4,0xc34d2e);Bar(x-2,t,2,0xffad57);
                    Bar(x-3,20,8,Umber);
                    continue;
                }
                Box(x-2,t+1,5,20-t,0x38352e);Bar(x-1,t,3,0x494029);
                Box(x-1,t+1,3,18-t,0x536535);Box(x-1,t+1,1,16-t,0xa7aa50);
                for(int i=0;i<2;i++)
                {
                    if(k%3==i)continue;
                    int side=i==0?-1:1, tip=x+5*side;
                    int elbow=12+(i*3+k)%5,baseY=elbow-4-(k+i)%3;
                    Box(tip-1,baseY,3,elbow-baseY+2,0x38352e);
                    Box(i==0?tip:x+1,elbow-1,5,3,0x38352e);
                    Box(tip-1,baseY+1,2,elbow-baseY,0x79833e);
                    Bar(i==0?tip:x+1,elbow-1,5,0x737735);Dot(tip-1,baseY,0xc7bf68);
                    Dot(tip+side,baseY+2,Straw);
                }
                for(int j=t+2;j<18;j+=4){Dot(x+1,j,0xbda45b);Dot(x-2,j+2,Straw);}
                if(k is 1 or 4){Bar(x-2,t-1,4,0xa83e2b);Bar(x-1,t-2,2,0xff9460);}
                Bar(x-3,20,4,Umber);Dot(x+2,20,Terra);Dot(x-2,19,Honey);
            }
            for(int k=0;k<4;k++)
            {
                Start(Ribs+k);
                for(int i=0;i<4;i++)
                {
                    int x=3+i*2,y=12+((i+k)%4);
                    Box(x,y,2,5,Umber);Box(x,y,1,4,Straw);Dot(x,y,Chalk);
                    Dot(x+1,y+4,0xe7bd85);
                }
                Bar(2,15,10,Umber);Bar(3,14,8,Chalk);
                Box(10,10+k,5,5,Umber);Box(10,9+k,4,4,Chalk);
                Bar(10,12+k,3,Straw);Dot(12,11+k,Ink);
                Bar(4+k,20,5,Umber);Bar(4+k,19,5,Straw);Dot(3+k,18,Chalk);
            }
            Start(Rag);Cloth(1,0);
            for(int k=0;k<2;k++)
            {
                Start(Strongbox+k);Foot();
                Box(1,9,14,12,Ink);Box(2,10,12,9,0x7b4133);Box(2,10,12,3,Terra);
                Bar(2,10,12,Straw);Bar(2,13,12,Ink);Bar(2,14,12,0xb26742);
                for(int i=3;i<=12;i+=9){Box(i,10,1,9,Ink);Dot(i,11,Honey);Dot(i,18,Honey);}
                Box(6,12,4,4,Ink);Bar(7,13,2,Honey);
                if(k>0){Box(7,14,2,3,0xb23020);Dot(7,14,0xff8854);}
            }
        }
    }
}
