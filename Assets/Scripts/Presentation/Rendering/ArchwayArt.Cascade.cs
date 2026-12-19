using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // Local coordinates share the bank's original ground edge at y=0.
        // The basin, fall and landing share a clock, even between turns.
        private sealed class CascadeTile : Tile
        {
            const int Count=12, Height=64;
            readonly Sprite[] frames=new Sprite[Count];
            Texture2D sheet;
            internal Tile Still;

            internal void Build(bool gorge)
            {
                sheet=new Texture2D(16*(Count+1),Height,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                var pixels=new Color32[sheet.width*Height];
                for(int i=0;i<=Count;i++)
                {
                    Paint(pixels,i,gorge);
                    var frame=Sprite.Create(sheet,new Rect(i*16,0,16,Height),new Vector2(.5f,36f/Height),16,0,SpriteMeshType.FullRect);
                    frame.hideFlags=HideFlags.HideAndDontSave;
                    if(i==Count)
                    {
                        Still=CreateInstance<Tile>();
                        Still.hideFlags=HideFlags.HideAndDontSave;
                        Still.sprite=frame;
                        Still.colliderType=ColliderType.None;
                        Still.flags=TileFlags.None;
                    }
                    else frames[i]=frame;
                }
                sheet.SetPixels32(pixels);
                sheet.Apply(false,true);
                sprite=frames[0];
                hideFlags=HideFlags.HideAndDontSave;
                colliderType=ColliderType.None;
                flags=TileFlags.None;
            }

            static void Paint(Color32[] pixels,int frame,bool gorge)
            {
                void Dot(int x,int y,Color32 color)=>pixels[(y+24)*16*(Count+1)+frame*16+x]=color;
                Color32 soil=new(87,66,35,255), moss=new(140,153,58,255), deep=new(14,92,91,255),
                    river=new(12,146,138,255), jade=new(39,176,159,255), sky=new(108,207,193,255),
                    white=new(203,235,206,255), froth=new(154,224,209,205), wake=new(102,207,185,158);
                if(gorge)
                {
                    soil=new(93,57,48,255); moss=new(197,148,104,255);
                    deep=new(14,47,49,255); river=new(29,93,90,255); jade=new(71,145,133,255);
                    sky=new(161,211,191,255); white=new(242,242,211,255);
                    froth=new(192,218,199,222); wake=new(148,204,185,143);
                }
                // Shallow pebbled rim. A pair of small highlights drift
                // toward the notch before the water accelerates over it.
                for(int y=20;y<=36;y++)
                {
                    int edge=y switch {36=>5,35=>3,34 or 33=>2,32 or 31=>1,<23=>3,_=>0};
                    for(int x=edge;x<=15-edge;x++)
                    {
                        int rim=Mathf.Min(x-edge,15-edge-x,36-y,y-20);
                        Dot(x,y,rim==0 ? ((x+3*y)%4==0 ? moss : soil) : rim==1 ? deep :
                            y<26 ? jade : (x+2*y)%13==1 ? jade : river);
                    }
                }
                for(int i=0;i<2;i++)
                {
                    int y=32-(frame+i*6)%Count;
                    Dot(5+i*4,y,sky); Dot(6+i*4,y,jade);
                }
                if(frame==Count) return;
                int lip=ArchwayArt.Lift+5;
                // A darker core and thinner broken filaments on both edges.
                for(int y=lip;y>=-9;y--)
                {
                    int depth=lip-y;
                    int left=depth<5 ? 3 : depth<12 ? 4 : 5;
                    int right=depth<8 ? 12 : 11;
                    if(gorge) { left-=1+depth/20; right+=depth/12; }
                    Dot(left-1,y,new Color32(10,53,54,138));
                    for(int x=left;x<=right;x++)
                    {
                        int streak=(frame*3+36-depth+x*9)%12;
                        Dot(x,y,gorge && (x==5 || x==9) ? streak<6 ? white : sky : x==left || x==right ? streak<4 ? froth : jade :
                            x==7 || x==10 ? streak<5 ? sky : jade : x==8 ? deep : river);
                    }
                }
                for(int i=0;i<3;i++)
                {
                    int t=(frame+4*i)%Count;
                    int x=5+2*i,y=lip-(t+t*t/6);
                    Dot(x,y,white);
                    if(t>5) Dot(x,y+1,sky);
                    if(t>9) Dot(x,y+2,sky);
                }
                // Expanding, flattening rings and short ballistic spray.
                for(int i=0;i<2;i++)
                {
                    int age=(frame+i*6)%Count;
                    int radius=2+age/2;
                    for(int dx=-radius;dx<=radius;dx++)
                    {
                        int dy=1+age/3-dx*dx/(radius*2);
                        if((dx+age+9)%5!=0) Dot(8+dx,-10-dy,age<6 ? froth : wake);
                        if(Mathf.Abs(dx)>3) Dot(8+dx,-10+dy,wake);
                    }
                    int t=(frame+3*i)%6;
                    Dot(i==0 ? 4-t/2 : 12+t/2,-7+t*(6-t)/2,white);
                }
                for(int x=3;x<14;x++)
                {
                    int y=-9+(x*5+frame/2)%3;
                    Dot(x,y,white);
                    Dot(x,y-1,froth);
                    if(x%2==0) Dot(x,-11,sky);
                }
            }

            public override bool GetTileAnimationData(Vector3Int position,ITilemap map,ref TileAnimationData data)
            {
                data.animatedSprites=frames;
                data.animationSpeed=12;
                return true;
            }

            internal void Release()
            {
                static void Drop(Object o)
                {
                    if(Application.isPlaying) Destroy(o); else DestroyImmediate(o);
                }
                foreach(var frame in frames) Drop(frame);
                Drop(Still.sprite); Drop(Still); Drop(sheet); Drop(this);
            }
        }

        private Tilemap cascadeLayer;
        private CascadeTile cascade;
        private Vector3Int cascadeAt;

        private void PaintCascade(Color sky)
        {
            var source=upperZone.BankPool;
            if(source==null) return;
            var high=upperZone.GetEntityCell(source);
            if(high==null || !high.IsVisible || !high.Explored || source.GetPart<LiquidPoolPart>()?.Volume<=0 ||
                upperZone.GetCell(high.X,high.Y) is not {IsVisible:true,Explored:true})
            {
                if(cascadeLayer) PutUpper(cascadeLayer,cascadeAt,null,sky);
                return;
            }
            if(!cascadeLayer)
            {
                cascadeLayer=LeafLayer("Spring and spillway",OverlaySortingOrder+2);
                cascade=ScriptableObject.CreateInstance<CascadeTile>();
                cascade.Build(upperZone.HasSprayfall);
                cascadeAt=new Vector3Int(high.X,Zone.Height-1-high.Y,0);
            }
            var low=upperZone.GetCell(high.X,high.Y+1);
            bool moving=low is {IsVisible:true,Explored:true} && upperZone.CanSpill(out _);
            PutUpper(cascadeLayer,cascadeAt,moving ? cascade : cascade.Still,sky);
        }
    }
}
