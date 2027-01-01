using System;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Woodland=ShelfEnd, Broadleaf=Woodland+8, WoodlandEnd=Broadleaf+8*6;
        internal static int GroveForm(int x,int y) => PeatWorksRelief.Pattern(x,y)%8;
        internal static int GroveFrame(int x,int y) => Broadleaf+6*GroveForm(x,y);

        // Two rows of 48-square silhouettes, for the seated and tall
        // forms respectively. Project the actual authored alpha, omitting
        // the translucent contact already painted at each foot. No colour
        // page, wind frame or new plant is generated on a step.
        Texture2D treeProfiles;
        internal Texture2D TreeProfiles => treeProfiles ? treeProfiles : treeProfiles = MakeProfiles();
        Texture2D MakeProfiles()
        {
            const int span = 3*W, stride = span*16;
            var profiles = new Texture2D(stride, 2*span, TextureFormat.R8, false, true)
            {
                name = "Grove crown silhouettes", hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = profiles.GetRawTextureData<byte>();
            // Rebuild from the original daylight sheet even during a
            // twilight blend. Root level is the bottom of each profile.
            for (int key=0; key<32; key++)
            {
                int form = key%16;
                bool high = key>=16;
                int basis = key/16*span*stride + form*span;
                var mark = (GroveLandmark)(form-7);
                for (int y=0; y<span; ++y)
                for (int x=0; x<span; ++x)
                {
                    int column = x/W;
                    int source = -1;
                    // A laden bower also occupies the two low side slices.
                    // Use the same neutral pose as the live branch layer.
                    if (high && form==14)
                        source = Bower + LeafStride + (y<H ? 3 : 0) + column;
                    else if (form<15 && (y<H ? column==1 : high))
                    {
                        if (form<8)
                            source = high ? Broadleaf+6*form+(y<H ? 4 : column) : Woodland+form;
                        else if (form==14)
                            source = FieldOrchard;
                        else
                            source = y<H ? LandmarkBody(mark,high) : LandmarkCrown(mark,column-1,true,true);
                    }
                    int alpha = source<0 ? 0 : endpoints[MemoryIndex(source,x%W,y%H)].a;
                    pixels[basis+y*stride+x] = alpha>=220 ? (byte)alpha : (byte)0;
                }
            }
            profiles.Apply(false,true);
            return profiles;
        }

        // The larger trees keep their lower three tiles fixed. Only the upper
        // branches and the single-cell forms need two extra wind positions.
        private const int WindStride=8+8*3, WindEnd=FieldEnd+2*WindStride;
        private const int TrimStride=8*3, ProfileEnd=WindEnd+TrimStride*3;
        internal static int RoundedCrown(int x,int y,bool west,bool east)
        {
            int trim=(west?0:1)+(east?0:2);
            return trim==0 ? GroveFrame(x,y)+1 : WindEnd+(trim-1)*8+GroveForm(x,y);
        }

        private SeasonalStandTile WindTile(int index)
        {
            bool trimmed=index>=WindEnd;
            int form=trimmed ? (index-WindEnd)%8 : index<Broadleaf ? index-Woodland : (index-Broadleaf)/6;
            int off=index<Broadleaf ? form : 8+form*3+(index-Broadleaf)%6;
            var tile=ScriptableObject.CreateInstance<SeasonalStandTile>();
            var still=Frame(page+index);
            var left=Frame(page+(trimmed ? index+TrimStride : FieldEnd+off));
            var right=Frame(page+(trimmed ? index+2*TrimStride : FieldEnd+off+WindStride));
            tile.breeze=new[]{still,still,left,still,still,right,still,still};
            tile.speed=2.5f+.25f*(form%4);
            return tile;
        }

        private sealed partial class Painter
        {
            private void DrawWoodland()
            {
                for(int v=0;v<8;v++)
                for(int pose=0;pose<3;pose++)
                {
                    int offset=FieldEnd+(pose-1)*WindStride;
                    int drift=pose==0 ? 0 : pose==1 ? -1 : 1;
                    Start(pose==0 ? Woodland+v : offset+v,17+v);
                    GroveTree(v,drift,true);
                    Start(pose==0 ? Broadleaf+6*v : offset+8+3*v,81+v,3,pose==0 ? 2 : 1);
                    GroveTree(v,drift,false);
                    FitBranches(v,pose);
                }
            }

            // Make three additional center tiles once, on the same sheet.
            // Where a wing would cross a wall, fold that half of the silhouette
            // into the eight pixels above its root. Keep the other half intact.
            private void FitBranches(int form,int pose)
            {
                int source=frame;
                // The spire only reaches 13 pixels from its center. Including
                // the full transparent margins would pinch it to twig width.
                int reach=form switch {3=>14,5=>17,0 or 2 or 7=>19,_=>22};
                for(int trim=1;trim<=3;trim++)
                {
                    Start(WindEnd+pose*TrimStride+8*(trim-1)+form,0);
                    for(int y=0;y<H;y++)
                    for(int x=0;x<W;x++)
                    {
                        int u=(trim & (x<8?1:2))==0 ? W+x : 24-reach+(2*x+1)*reach/W;
                        int src=source+u/W;
                        int row=(H-1-y)*Width;
                        pixels[frame/Columns*H*Width+frame%Columns*W+row+x]=
                            pixels[src/Columns*H*Width+src%Columns*W+row+u%W];
                    }
                }
            }

            // All poses start from the same seed. The tips bend first. The
            // split in the bole, branch joints and the roots never move.
            private void GroveTree(int form,int drift,bool small)
            {
                int ink=dusk?0x091728:0x101d22, deep=dusk?0x0b2633:0x11332e;
                int bark=dusk?0x241e2a:0x39232a, brown=dusk?0x453338:0x75412b;
                int ridge=dusk?0x8b6443:0xd28a48, sun=dusk?0xc58c5b:0xf7bd60;
                bool willow=form is 1 or 6, needle=form is 3 or 5;
                int baseLeaf=dusk?0x174447:willow?0x276040:needle?0x1b6049:0x366139;
                int green=dusk?0x3c785b:willow?0x68a553:needle?0x4d9e60:0x779d42;
                int glade=dusk?0x88ad66:willow?0xabc956:needle?0x9bc966:0xc5cb49;
                int sunLeaf=dusk?0xb9db85:needle?0xd1e87c:0xf2df62;
                int dew=dusk?0x659a9c:0x91d2b8;
                int foot=small?7:23, floor=small?22:46;
                int lean=form is 1 or 4 or 7?-1:1;
                int bend=form switch {0=>4,1=>-3,2=>2,3=>0,4=>-4,5=>1,6=>3,_=>-2};
                if(small)bend/=2;

                void Limb(int x,int y,int u,int v,int w)
                {
                    Stroke(x-1,y,u-1,v,ink,w+2);
                    Stroke(x,y,u,v,bark,w);
                    Stroke(x,y,u,v,brown,Math.Max(1,w-1));
                    Stroke(x,y,(x+u)/2,(y+v)/2,ridge);
                }
                // Buttresses spread out along the base and fold into one
                // narrow waist. Negative space between forks survives at 1x.
                Span(foot-7,floor,15,Ink,155);Span(foot-5,floor+1,12,Ink,75);
                for(int side=-1;side<=1;side+=2)
                {
                    Limb(foot+side,floor-5,foot+side*6,floor-1,2);
                    Span(foot+side*6-1,floor,3,bark);
                    Dot(foot+side*5,floor-2,ridge);
                }
                int fork=small?14:form==3?28:form==4?36:31;
                int knee=floor-(small?4:8), waist=foot-lean*(small?1:2);
                if(form==3)waist=foot;
                for(int y=floor;y>=fork;y--)
                {
                    int x=y>=knee ? foot+(waist-foot)*(floor-y)/(floor-knee)
                        : waist+(foot+bend-waist)*(knee-y)/(knee-fork);
                    int w=(small || (form==3 && y<40)?2:3)+(y>floor-4?1:0)+(y>floor-2?1:0);
                    Span(x-w,y,w*2+2,ink);Span(x-w+1,y,w*2,bark);
                    Span(x-w+1,y,w,brown);
                    Dot(x-w+1,y,y%7==1?sun:ridge);
                    if(!small && y%6<4) Span(x+1,y,2,brown);
                    if(y%5==1)Dot(x,y,ridge);
                    if(y<fork+3 || (form==7 && y%3!=0)) Dot(x-w+1,y,glade);
                }
                int joint=foot+bend;
                Limb(joint-1,fork,foot,small?7:14,small?2:3);
                int spread=small?5:form==3?5:10;
                for(int s=-1;s<=1;s+=2)
                {
                    int tx=foot+spread*s, ty=small?9:form==4?21:18;
                    int ex=foot+(small?3:5)*s, ey=ty+(small?3:6)+(lean==s?0:2);
                    Limb(joint-1,fork,ex,ey,small?1:2);
                    Limb(ex,ey,tx,ty,1);
                }
                if(!small)
                {
                    Stroke(foot-1,43,foot-6,45,ridge);
                    Stroke(foot+1,41,foot+5,45,brown);
                    Dot(foot+4,44,ridge);
                }

                // Short broken shelves of leaves. Each cluster has a dark
                // underside, a patch facing the light and a cool outside rim.
                void Fan(int x,int y,int r,int h,int tilt=0,bool back=false)
                {
                    int reach=y<12?drift:0;
                    for(int j=0;j<=h;j++)
                    {
                        int shift=j<h/2?reach:0;
                        int radius=r-(j<h/2?(h/2-j)*r/(h/2+1):(j-h/2)*r/(h+1));
                        int start=x-radius+shift+tilt*(h/2-j)/3;
                        int n=2*radius+1;
                        int color=back ? (j<h/3?baseLeaf:deep)
                            : j<2?glade:j<=h/2?green:j<h*3/4?baseLeaf:deep;
                        Span(start-1,y+j,n+2,ink);Span(start,y+j,n,color);
                        for(int i=0;i<n;i+=2)
                        {
                            int p=N(9), at=start+i;
                            if(j==0 && p<5)Span(at,y-1,2,back?baseLeaf:sunLeaf);
                            else if(j<h/2 && p<4)Span(at,y+j,2,back?green:j<2?sunLeaf:glade);
                            else if(j>=h/2 && p<4)Span(at,y+j,2,p==0?ink:baseLeaf);
                            if(j==h && p<5)Span(at,y+j+1,2,p==0?green:deep);
                        }
                        if(!back && j<h/3)Dot(start-1,y+j,j==0?dew:glade);
                        if(j==h/2 && !back)
                        {
                            Span(x-2,y+j+1,2,green);
                            Dot(x-2,y+j+2,green);
                        }
                    }
                }
                void Pendant(int x,int y,int drop)
                {
                    for(int i=0;i<drop;i++)
                    {
                        int a=x+(i>drop/2?drift:0);
                        Span(a,y+i,2,deep);
                        Dot(a,y+i,i%4==0?glade:green);
                        if(i%3==0)Dot(a-1,y+i+1,baseLeaf);
                    }
                }
                if(small)
                {
                    Fan(7,6,6,6,0,true);
                    if(willow){Pendant(2,10,7);Pendant(12,9,6);}
                    Fan(4,form==0?8:6,3,5,-1);
                    Fan(11,form==4?8:5,3,5,1);
                    Fan(7+bend,form==3?1:form==4?5:2,needle?3:5,6,lean);
                    return;
                }
                Fan(23,14,7,9,0,true);
                switch(form)
                {
                    case 0: // Wind-combed fork
                        Fan(12,15,7,7,1);Fan(33,9,8,9,1);
                        Fan(21,11,10,9,1);Fan(29,5,8,8,1);break;
                    case 1: // Low trailing spray
                        Fan(33,14,8,7,1,true);Fan(12,9,9,8,-1);
                        Fan(32,8,8,8);Fan(21,4,10,10,-1);
                        Pendant(10,15,8);Pendant(13,15,6);Pendant(37,14,9);break;
                    case 2: // High fork
                        Fan(34,12,8,9,1);Fan(15,13,10,9,-1);
                        Fan(20,6,9,9);Fan(26,3,6,8,1);Fan(28,15,7,7,1);break;
                    case 3: // Spire
                        Fan(24,15,12,7);Fan(22,11,9,8);Fan(25,7,7,8);
                        Fan(23,2,4,8);Dot(23+drift,0,sunLeaf);
                        Fan(20,19,4,7,-1);Fan(27,17,4,7,1);break;
                    case 4: // Broad, low pollard
                        Fan(11,16,8,6,-1);Fan(34,15,9,7,1);Fan(24,14,9,8);
                        Fan(15,12,8,9,-1);Fan(30,12,7,7,1);break;
                    case 5: // Split leader
                        Fan(33,15,7,7,1);Fan(14,15,7,7,-1);
                        Fan(30,8,6,9);Fan(19,9,7,9);Fan(18,4,4,7);break;
                    case 6: // Umbrella
                        Fan(11,10,8,7,-1);Fan(35,9,9,7,1);
                        Fan(23,7,11,9);Fan(26,4,9,7,1);
                        Pendant(6,15,8);Pendant(10,15,5);Pendant(35,14,10);Pendant(38,15,6);break;
                    default: // Mossy twin bole
                        Limb(24,39,29,27,3);Limb(29,27,35,17,2);
                        Fan(14,12,9,9,-1);Fan(34,12,8,9,1);
                        Fan(22,6,9,9);Fan(34,8,6,8,1);break;
                }
            }
        }
    }
}
