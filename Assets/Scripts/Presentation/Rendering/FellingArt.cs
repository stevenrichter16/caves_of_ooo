using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // Cutscene-only extensions to the Peat Works logical-pixel art. Draw once
    // at load, then animate the transparent layers with ordinary sprite poses.
    internal sealed partial class FellingArt : IDisposable
    {
        readonly List<Object> owned=new();
        readonly System.Random rng=new(1080);
        int N(int count) => rng.Next(count);
        internal static Color32 Rgb(int c,byte a=255) => new((byte)(c>>16),(byte)(c>>8),(byte)c,a);

        // Integer positions relative to the joint of each branch or tool.
        sealed class Plate
        {
            readonly int w,h,ox,oy;
            readonly Color32[] pixels;
            internal Plate(int width,int height,int x,int y)
            {
                w=width; h=height; ox=x; oy=y;
                pixels=new Color32[w*h];
            }
            internal void Dot(int x,int y,int c,byte a=255)
            {
                x+=ox; y+=oy;
                if ((uint)x<w && (uint)y<h) pixels[y*w+x]=Rgb(c,a);
            }
            internal void Line(int x,int y,int u,int v,int c,int size=1,byte a=255)
            {
                int dx=u-x,dy=v-y,n=Math.Max(1,Math.Max(Math.Abs(dx),Math.Abs(dy)));
                for(int i=0;i<=n;i++)
                {
                    int px=x+Mathf.RoundToInt(i*dx/(float)n),py=y+Mathf.RoundToInt(i*dy/(float)n);
                    for(int k=0;k<size;k++)
                    for(int j=0;j<size;j++) Dot(px+k-size/2,py+j-size/2,c,a);
                }
            }
            internal Sprite Bake(List<Object> assets,string name)
            {
                var sheet=new Texture2D(w,h,TextureFormat.RGBA32,false)
                {
                    name=name, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
                sheet.SetPixels32(pixels);
                sheet.Apply(false,true);
                var s=Sprite.Create(sheet,new Rect(0,0,w,h),new Vector2((float)ox/w,(float)oy/h),
                    16,0,SpriteMeshType.FullRect);
                s.name=name;
                s.hideFlags=HideFlags.HideAndDontSave;
                assets.Add(s);
                assets.Add(sheet);
                return s;
            }
        }

        internal readonly Sprite[] AxePoses=new Sprite[20], Arms=new Sprite[20], Wounds=new Sprite[7], Sprays=new Sprite[8];
        internal readonly Sprite[] Crowns=new Sprite[6];
        internal readonly Sprite Shadow, Glow, Shade, Chip, Leaf, Star, Dust, Earth, Stump, Trunk, Grain, Rings;
        internal FellingArt()
        {
            int[] gripX={6,5,2,0,5,7,8}, gripY={10,14,18,19,18,15,11};
            int[] angles={68,82,112,145,68,32,0};
            for(int i=0;i<angles.Length;i++) AxePose(i,gripX[i],gripY[i],angles[i],0);
            for(int i=0;i<=4;i++)
            {
                // Two hands at different heights on the same upright haft.
                AxePose(7+i,6+i,11,86+i,i<2?1:2);
                AxePose(12+i,6+i,11,86+i,-1,i>=2?-1:i==1?3:1);
            }
            AxePose(17,0,10,90,0);
            AxePose(18,3,10,82,0);
            AxePose(19,6,10,87,0);
            var p=new Plate(16,5,8,2);
            p.Line(-6,0,6,0,0x0a0817,3,124);
            p.Line(-5,-1,5,-1,0x0a0817,1,177);
            Shadow=p.Bake(owned,"Contact");
            // Memory, substrate, preservation, beauty, exchange and roots.
            string[][] signs=
            {
                new[]{ "...###...", ".##...##.", "#...#...#", ".##...##.", "...###..." },
                new[]{ "....#....", "##..#..##", ".##.#.##.", "...###...", "....#...." },
                new[]{ "....#....", "...#.#...", "..#...#..", "...#.#...", "....#...." },
                new[]{ "....#....", "..#.#.#..", ".#######.", "...###...", "..#...#.." },
                new[]{ ".....#...", ".######..", ".........", "..######.", "...#....." },
                new[]{ "....#....", "....#....", "..#####..", "..#.#.#..", ".#..#..#." }
            };
            for(int i=0;i<Crowns.Length;i++)
            {
                p=new Plate(13,9,6,3);
                for(int x=-5;x<=5;x++)
                {
                    int y=Math.Abs(x)/3;
                    p.Dot(x,y-2,0x412337);
                    p.Dot(x,y-1,0xffe9a2);
                }
                for(int y=0;y<5;y++)
                for(int x=0;x<9;x++)
                    if(signs[i][y][x]=='#') p.Dot(x-4,5-y,0xffffef);
                Crowns[i]=p.Bake(owned,"Sign "+i);
            }
            p=new Plate(64,64,32,32);
            for(int y=-31;y<=31;y++)
            for(int x=-31;x<=31;x++)
            {
                float k=Mathf.Max(0,1-(x*x+y*y)/980f);
                p.Dot(x,y,0xffffff,(byte)(180*k*k*k));
            }
            Glow=p.Bake(owned,"Light");
            p=new Plate(240,136,120,68);
            for(int y=-68;y<68;y++)
            for(int x=-120;x<120;x++)
            {
                float r=(x+.5f)*(x+.5f)/14400+(y+.5f)*(y+.5f)/4624;
                p.Dot(x,y,0x030717,(byte)(210*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1.93f,r))));
            }
            Shade=p.Bake(owned,"Nightfall");
            p=new Plate(4,3,2,1);
            p.Line(-1,0,1,1,0xffaf76);
            p.Line(-1,-1,1,0,0x93432c);
            Chip=p.Bake(owned,"Splinter");
            p=new Plate(5,4,2,2);
            p.Line(-2,1,1,0,0xc5b59d);
            p.Line(-1,0,1,-1,0x6b4e48);
            Leaf=p.Bake(owned,"Loose leaf");
            p=new Plate(7,7,3,3);
            p.Line(-2,0,2,0,0xbdb7b2);
            p.Line(0,-3,0,3,0xbdb7b2);
            p.Line(0,-1,0,1,0xfffff1);
            Star=p.Bake(owned,"Spark");
            p=new Plate(31,19,15,9);
            for(int y=-9;y<=9;y++)
            for(int x=-15;x<=15;x++)
            {
                int d=x*x+3*y*y+N(40);
                if(d<219) p.Dot(x,y,y>2?0xc9c1b6:y>-2?0x948c91:0x574957,(byte)((219-d)*.59f));
            }
            Dust=p.Bake(owned,"Dust");
            Earth=Roots();
            Stump=Foot();
            Rings=Heartwood();
            Trunk=Bole(false);
            Grain=Bole(true);
            for(int i=0;i<Wounds.Length;i++) Wounds[i]=Scar(i);
            for(int i=0;i<Sprays.Length;i++) Sprays[i]=Foliage(i);
        }

        void AxePose(int index,int x,int y,int angle,int handOffset,int bladeSide=1)
        {
            const int ink=0x161322;
            var p=new Plate(48,36,24,0);
            float radians=angle*Mathf.Deg2Rad;
            Vector2 dir=new(Mathf.Cos(radians),Mathf.Sin(radians));
            // The sharpened edge leads the clockwise swing. Paint the bevel in
            // local blade coordinates to keep even the diagonal poses solid.
            int a=x-Mathf.RoundToInt(7*dir.x),b=y-Mathf.RoundToInt(7*dir.y);
            int u=x+Mathf.RoundToInt(13*dir.x),v=y+Mathf.RoundToInt(13*dir.y);
            p.Line(a,b,u,v,ink,3);
            p.Line(a,b,u,v,0xf6bc77);
            p.Line(a,b,a+Mathf.RoundToInt(3*dir.x),b+Mathf.RoundToInt(3*dir.y),0xc94735,2);
            p.Dot(a,b,0xffce83);
            for(int j=-6;j<=6;j++)
            for(int i=-6;i<=6;i++)
            {
                int along=Mathf.RoundToInt(i*dir.x+j*dir.y);
                // During the change of grip the blade turns briefly edge-on.
                int across=bladeSide*Mathf.RoundToInt(i*dir.y-j*dir.x);
                int length=Math.Abs(along);
                int edge=6-length*length/10;
                if (across< -3 || across>edge || length>2+Math.Max(0,across-1)) continue;
                int c=across==-3 || across==edge || length==2+Math.Max(0,across-1) ? ink :
                    across==edge-1 ? 0xfffbed : across>=3 ? 0xb4ddea : across>=1 ? 0x568197 : 0x293450;
                p.Dot(u+i,v+j,c);
            }
            p.Dot(u,v,0xffbd42);
            AxePoses[index]=p.Bake(owned,"Felling axe "+angle);
            p=new Plate(32,24,16,0);
            y+=handOffset;
            p.Line(3,12,x,y,ink,4);
            p.Line(3,12,x,y,0x885342,2);
            p.Line(x-1,y,x+1,y,ink,3);
            p.Line(x-1,y+1,x+1,y+1,0xffcf85);
            p.Line(x-1,y,x+1,y,0xc98053);
            Arms[index]=p.Bake(owned,"Hand "+index);
        }

        public void Dispose()
        {
            foreach(var item in owned) Object.Destroy(item);
            owned.Clear();
        }
    }
}
