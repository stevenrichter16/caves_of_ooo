using UnityEngine;
using P=CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        Place? built;
        void Dress()
        {
            var setting=current.Setting;
            if(built==setting) return;
            built=setting;
            bool cave=setting==Place.Cave, shop=setting==Place.Shop, dark=setting==Place.Camp;
            land.SetLight(cave?18:shop?11:dark?16:5);
            scenery.ClearAllTiles();
            var random=new System.Random(57+(int)setting);
            void Set(int x,int y,int frame) => scenery.SetTile(new Vector3Int(x,y),land.Get(frame));
            int Ground(int x,int y)
            {
                int d=(x-6)*(x-6)+(2*y-4)*(2*y-4);
                return d<6?2:d<15?1:0;
            }
            for(int y=0;y<5;y++)
            for(int x=0;x<12;x++)
            {
                int r=(x-6)*(x-6)+3*(y-2)*(y-2);
                int frame=cave?P.FloorFrame(x,y):shop?P.CastFloor+random.Next(4):
                    P.MossFrame(Ground(x,y+1)+3*Ground(x+1,y+1)+9*Ground(x,y)+27*Ground(x+1,y),random.Next(12));
                soil.SetTile(new Vector3Int(x,y),land.Get(frame));
                if(cave || shop)
                {
                    if(y==3 || (x==0 || x==11) && y==2)
                        Set(x,y,shop?P.KilnStone+random.Next(32):P.Wall+random.Next(8)*16+15);
                }
                else if(r>14 && random.Next(3)>0) Set(x,y,P.Fern+random.Next(16));
            }
            if(!cave && !shop)
            {
                foreach(int x in new[]{0,9})
                {
                    int tree=P.GroveFrame(x,4);
                    for(int j=0;j<2;j++)
                    for(int i=0;i<3;i++) Set(x+i,3-j,tree+3*j+i);
                }
                for(int i=0;i<3;i++) { Set(i,1,P.Bower+i); Set(i+9,1,P.Bower+i); }
            }
            if(shop)
            {
                Set(2,2,P.ShopForge);
                Set(10,2,P.IronAnvil);
                Set(1,1,P.Locker);
                Set(9,3,P.Lamp);
            }
            if(cave) { Set(1,2,P.Pillar); Set(10,2,P.ColdPillar); Set(0,1,P.Seep); }
            soil.color=cave?new Color(.52f,.64f,.84f):new Color(.76f,.78f,.82f);
            scenery.color=new Color(.75f,.79f,.84f);
        }

        void Air()
        {
            bool shop=built==Place.Shop, cave=built==Place.Cave;
            if(shop)
            {
                back.Glow(39,59+Wave(1,4),27,Fire,85+Wave(15,7));
                back.Glow(150,80,20,Fire,72);
                back.Line(150,91,150,84,Ink,2);
                back.Box(147,76,7,9,Ink); back.Box(148,77,5,6,Tan); back.Box(149,78,3,4,GoldLight);
            }
            if(cave) back.Glow(26,51,26,Water,62+Wave(10,2));
            back.Glow(93,51,49,cave?0x77cdef:0xffcd80,cave?29:21);
            for(int i=0;i<16;i++)
            {
                float u=Mathf.Repeat(t*(.13f+i%3*.05f)+i*.317f,1);
                int x=(i*83)%190+Wave(4,1.8f,i),y=R(23+62*u);
                back.Dot(x,y,cave?Foam:Gold,R(150*Mathf.Sin(u*Mathf.PI)));
            }
            for(int i=0;i<32;i++)
            {
                int a=R(115*Mathf.Pow(1-i/32f,2));
                front.Box(i,18,1,73,Night,a);
                front.Box(W-1-i,18,1,73,Night,a);
            }
        }

        void Burst(int x,int y,float when,int color,int count=9,int size=17) => work.Burst(x,y,when,color,count,size);

        void Shine(int x,int y,float when=3.75f,int color=GoldLight) => work.Shine(x,y,when,color);

        void FireAt(int x,int y,float size=1)
        {
            if(size<=0) return;
            back.Glow(x,y+4,R(28*size),Fire,152+Wave(18,7));
            var p=front;
            for(int i=-6;i<=6;i++)
            {
                int h=R((13-Mathf.Abs(i)*1.4f+Wave(3,11,i)+Wave(2,17,i*3))*size);
                for(int j=0;j<h;j++)
                {
                    int r=x+R(i*size+.16f*j*Mathf.Sin(t*9+j*.3f));
                    p.Dot(r,y+j,j>h*.71f?Red:j>h*.36f?Fire:j>h*.2f?Gold:White);
                }
            }
            for(int i=0;i<5;i++)
            {
                float f=Mathf.Repeat(t*.96f+i*.34f,1);
                p.Dot(x+(i-2)*2+Wave(2,4,i),y+R((9+13*f)*size),Gold,R((1-f)*236));
            }
        }

        void Plank(Sheet p,int x,int y,int width,int height)
        {
            p.Box(x,y,width,height,Ink);
            p.Box(x+1,y+1,width-2,height-2,Umber);
            p.Box(x+1,y+2,width-2,height-3,Wood);
            p.Box(x+1,y+height-2,width-2,1,Tan);
            p.Box(x+2,y+height-2,width/3,1,Straw);
            p.Dot(x+2,y+2,Bark); p.Dot(x+width-3,y+2,Bark);
        }

        void Hearth(int x,int y,float size=1)
        {
            back.Oval(x,y,15,5,Ink,120);
            for(int j=-1;j<=1;j+=2)
            {
                back.Line(x+j*7,y+6,x+j*10,y,Ink,3);
                back.Line(x+j*7,y+6,x+j*10,y,Iron);
            }
            back.Oval(x,y+6,12,4,Ink);
            back.Oval(x,y+7,11,3,Iron);
            back.Oval(x,y+8,10,2,Bark);
            back.Line(x-6,y+8,x+6,y+8,Red,2);
            back.Line(x-5,y+4,x+6,y+4,Steel);
            FireAt(x,y+8,size);
        }

        void WaterPatch(int x,int y,int w,int h,int color=Water)
        {
            var p=back;
            p.Oval(x,y,w+2,h+1,Ink,185);
            p.Oval(x,y,w+1,h,Silver);
            p.Oval(x,y,w,h,Blue);
            p.Oval(x,y+1,w-1,h-1,color);
            p.Oval(x+1,y+2,w*4/5,h*2/3,Blue,114);
            for(int i=0;w>2 && i<w/2;i++)
            {
                int dx=(i*7)%(w*2-4)-w+2,dy=(i*17)%(h+1)-h/2;
                p.Line(x+dx,y+dy,x+dx+2+Wave(1,3,i),y+dy,Foam,1,121+Wave(96,3,i));
            }
        }
        void Ripple(int x,int y,float progress,int radius=14) => work.Ripple(x,y,progress,radius);

        void Fish(Sheet p,int x,int y,bool roasted=false) => work.Fish(p,x,y,roasted);

        void Bottle(Sheet p,int x,int y,int liquid,float amount,int rim=Silver)
        {
            p.Oval(x,y+5,5,5,Ink);
            p.Oval(x,y+5,4,4,rim);
            p.Oval(x,y+5,3,4,Deep);
            for(int j=0;j<R(8*amount);j++)
            {
                int w=j==0 || j==7?1:j==1 || j==6?2:3;
                p.Box(x-w,y+2+j,w*2+1,1,j==R(8*amount)-1?White:liquid);
            }
            p.Box(x-2,y+8,5,5,Ink);
            p.Box(x-1,y+8,3,4,rim);
            p.Box(x-2,y+11,5,1,White);
            p.Line(x-3,y+5,x-3,y+7,White);
        }
        void Bench(int x,int y)
        {
            back.Oval(x,y,22,5,Ink,119);
            foreach(int d in new[]{-1,1})
            {
                back.Line(x+d*12,y+10,x+d*14,y,Ink,5);
                back.Line(x+d*12,y+10,x+d*14,y,Wood,3);
                back.Line(x+d*12,y+9,x+d*14,y+1,Tan);
            }
            Plank(back,x-18,y+9,37,6);
            back.Line(x-16,y+14,x+16,y+14,Gold);
        }
        void Timber(Sheet p,int x,int y) => work.Timber(p,x,y);
        void Spike(Sheet p,int x,int y)
        {
            p.Line(x-7,y,x+6,y+4,Ink,4);
            p.Line(x-6,y,x+6,y+4,Steel,2);
            p.Line(x-6,y+1,x+6,y+5,White);
            p.Line(x+5,y+7,x+7,y+1,Ink,3);
            p.Line(x+5,y+7,x+7,y+2,Silver);
        }
    }
}
