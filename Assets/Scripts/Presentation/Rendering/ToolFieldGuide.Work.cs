using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        // A guide chapter and a world action draw the same poses, implements and
        // particles. The world supplies two local planes and the actual worksite.
        // No chapter camera, caption, inventory or simulation belongs here.
        internal sealed partial class WorkArt
        {
            internal Sheet back, front;
            internal float t, crouch;
            internal int actorX, actorY;
            internal bool moving, strike;
            internal Tool tool;

            float S(float a,float b) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float Bump(float start,float peak,float end) => S(start,peak)*S(end,peak);
            int Wave(int range,float rate,float offset=0) => R(range*Mathf.Sin(t*rate+offset));

            internal void Stand(int x=77,int y=44,float bend=0,bool walk=false,bool attack=false)
            {
                actorX=x; actorY=y; moving=walk; crouch=bend; strike=attack;
            }

            internal void FootShadow()
            {
                back.Oval(actorX,actorY+1,9,3,Ink,135);
                back.Oval(actorX,actorY+1,6,1,Ink,150);
            }

            internal void Hand(int x,int y)
            {
                shoulder = new Vector2(actorX+2,actorY+12-2*crouch);
                WorkGrip(new Vector2(x,y));
            }

            internal void Burst(int x,int y,float when,int color,int count=9,int size=17)
            {
                for(int i=0;i<count;i++)
                {
                    float u=(t-when-i%3*.019f)*1.75f;
                    if(u<0 || u>=1) continue;
                    int px=x+R((i*13%19-9)*size*u/9);
                    int py=y+R(size*((1+i%5*.28f)*u-2*u*u));
                    if(py<y-6) continue;
                    front.Box(px,py,i%3==0?2:1,1,color,255-R(u*u*245));
                }
            }

            internal void Shine(int x,int y,float when=3.75f,int color=GoldLight)
            {
                for(int i=0;i<3;i++)
                {
                    float u=(t-when-i*.19f)*1.55f;
                    if(u<0 || u>=1) continue;
                    int px=x+(i==1?-10:i==0?8:4),py=y+R(u*5)+i%2*4;
                    int a=R(Mathf.Sin(u*Mathf.PI)*3);
                    front.Line(px-a,py,px+a,py,color);
                    front.Line(px,py-a-1,px,py+a+1,color);
                    front.Dot(px,py,White);
                }
            }

            internal void Ripple(int x,int y,float progress,int radius=14)
            {
                if(progress<0 || progress>=1) return;
                int r=R(2+radius*progress);
                front.Ring(x,y,r,r/3,Foam,230-R(progress*214));
            }

            internal void Fish(Sheet p,int x,int y,bool roasted=false)
            {
                int c=roasted?Tan:Silver;
                p.Line(x-7,y+2,x-3,y-1,Ink,3);
                p.Line(x-7,y-2,x-3,y+1,Ink,3);
                p.Line(x-7,y+2,x-3,y-1,c);
                p.Line(x-7,y-2,x-3,y+1,c);
                p.Oval(x+1,y,6,3,Ink);
                p.Oval(x+1,y,5,2,roasted?Wood:Water);
                p.Line(x-3,y,x+5,y,c,2);
                p.Line(x-1,y+1,x+2,y+1,roasted?Gold:White);
                p.Dot(x+4,y+1,Ink);
                if(roasted) for(int i=-2;i<=2;i+=2) p.Line(x+i,y+1,x+i+1,y-1,Bark);
            }

            internal void Timber(Sheet p,int x,int y)
            {
                for(int i=0;i<2;i++)
                {
                    p.Line(x-8,y+2+i*4,x+7,y+4+i*4,Ink,5);
                    p.Line(x-8,y+2+i*4,x+7,y+4+i*4,Wood,3);
                    p.Line(x-8,y+3+i*4,x+7,y+5+i*4,Tan);
                    p.Oval(x+7,y+4+i*4,1,1,Gold);
                }
                p.Line(x,y+1,x,y+9,Bark,2);
                p.Line(x,y+1,x,y+9,Straw);
            }

            internal void Crystal(int x,int y,int color)
            {
                for(int i=-4;i<=4;i++)
                {
                    int r=4-Mathf.Abs(i);
                    front.Box(x-r-1,y+i,2*r+3,1,Ink);
                    front.Box(x-r,y+i,2*r+1,1,color);
                    front.Dot(x-r,y+i,White);
                }
            }

            internal void Swing(int x,int y,float degrees,bool hammer=false,bool world=false)
            {
                float a=degrees*Mathf.Deg2Rad,dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                int X(int l,int w=0) => x+R(l*dx+w*dy);
                int Y(int l,int w=0) => y+R(l*dy-w*dx);
                int reach=tool==Tool.WoodenHoe?15:13;
                front.Line(X(-5),Y(-5),X(reach),Y(reach),Ink,4);
                front.Line(X(-5),Y(-5),X(reach),Y(reach),Tan,2);
                front.Line(X(-5),Y(-5),X(-2),Y(-2),Red,2);
                if(tool==Tool.WoodenHoe)
                {
                    front.Line(X(reach,-1),Y(reach,-1),X(reach-2,7),Y(reach-2,7),Ink,5);
                    front.Line(X(reach,-1),Y(reach,-1),X(reach-2,7),Y(reach-2,7),Wood,3);
                    front.Line(X(reach,-1),Y(reach,-1),X(reach-2,7),Y(reach-2,7),Straw);
                }
                else
                {
                    bool mallet=tool==Tool.PeatMallet;
                    for(int w=-5;w<=5;w++)
                    {
                        int span=hammer?3:w<0?2:2+w/2;
                        for(int i=-span;i<=span;i++)
                        {
                            int c=System.Math.Abs(i)==span || w==-5 || w==5 ? Ink :
                                w==4 || w==-4 ? (mallet?Gold:White) : i==1 ? (mallet?Umber:Iron) :
                                w<=0 ? (mallet?Tan:Steel) : mallet?Wood:Silver;
                            front.Dot(X(reach+i,w),Y(reach+i,w),c);
                        }
                    }
                    front.Dot(X(reach),Y(reach),Gold);
                }
                if (world) WorkGrip(new Vector2(x,y));
                else Hand(x,y);
            }

            internal void CastNet(int pondX,int pondY,bool world)
            {
                float reach=Bump(1,1.83f,2.51f);
                Stand(76+R(3*reach),44,reach,false,reach>.55f);
                if(t<3.1f)
                {
                    int fishX=pondX+Wave(world?2:5,3);
                    Fish(back,fishX,pondY+Wave(1,5));
                    Ripple(fishX,pondY-1,Mathf.Repeat(.92f*t,1),10);
                }
                float fly=S(1.48f,2.36f),pull=S(2.66f,3.91f),spread=fly-pull;
                // Feed out the line as the net opens, then draw it back
                // hand over hand without changing where the rim lands.
                float haul = Bump(2.58f,3.18f,3.65f)+Bump(3.48f,3.87f,4.45f);
                int grip=(world?84:85)+R(3*reach-2*haul), home=world?87:90;
                int wrist=55+R(2*reach+haul);
                int x=L(home,pondX,spread);
                int y=53+R((pondY-53)*fly)+R(18*Mathf.Sin(fly*Mathf.PI)+(60-pondY)*pull);
                int width=5+R((world?7:14)*spread),h=6+R((world?1:3)*spread);
                front.Line(grip,wrist,x,y,Gold);
                front.Oval(x,y,width,h,Silver,50);
                // Fewer strands at cell scale keep clear gaps in the mesh.
                int steps=world ? 3 : 5;
                for(int i=1-steps;i<steps;i++)
                {
                    float s=i/(float)steps, span=Mathf.Sqrt(1-s*s);
                    int a=R(width*s),b=R(h*span);
                    front.Line(x+a,y-b,x+a,y+b+i%2,Straw);
                    int radius=R(width*span);
                    front.Line(x-radius,y+R(s*h),x+radius,y+R(s*h),Straw);
                }
                front.Ring(x,y,width,h,White);
                for(int i=0;i<10;i++) front.Oval(x+R(width*Mathf.Cos(.6283f*i)),y+R(h*Mathf.Sin(.6283f*i)),1,1,Iron);
                Ripple(pondX+1,pondY+1,(t-2.35f)*1.65f,world?14:21);
                Burst(pondX+2,pondY+1,2.35f,Foam);
                if(t>=3.1f) Fish(front,x,y+Wave(1,12));
                if (pull>0 && pull<1) supportHand = new Vector2(grip+2,wrist-1);
                Hand(grip,wrist);
                Shine(home+1,58,3.95f);
            }

            internal void Skin(int x,int y)
            {
                front.Ring(x-4,y+7,5,7,Tan);
                front.Oval(x,y+5,5,6,Ink); front.Oval(x,y+5,4,5,Wood);
                front.Line(x-3,y+3,x+3,y+3,Bark);
                front.Line(x+1,y+8,x+3,y+11,Straw,3);
                front.Line(x-2,y+6,x+2,y+6,Water,2);
            }

            internal void Scrape(int px,int py,float reach)
            {
                int x=L(83,px-12,reach), y=L(55,py+2,reach)+(reach>.4f?Wave(1,16):0);
                front.Line(x,y,x+12,y-3,Ink,4); front.Line(x,y,x+11,y-3,Tan,2);
                front.Line(x+9,y-3,x+13,y-2,Silver,3);
                Hand(x,y);
                Burst(px,py,2.41f,Foam);
                if(t>2.41f)
                {
                    float pull=S(2.41f,3.65f);
                    Crystal(L(px,91,pull),L(py+1,56,pull),Foam);
                    Shine(91,56);
                }
            }

            internal void SwingWork()
            {
                bool hoe=tool==Tool.WoodenHoe;
                float wind=WindUp, hit=DownStroke;
                Stand(77+R(3*hit),44,.76f*hit,false,hit>.63f);
                GuideSurface(hoe);
                Swing(actorX+8-R(6*wind),actorY+11+R(wind*7-hit*2),68+69*wind-73*hit);
                Burst(102,47,2.08f,hoe?Wood:Straw);
                Burst(102,47,3.28f,hoe?Tan:Gold,14);
                if(hoe) Shine(103,48,3.8f,Light);
            }

            float WindUp => Bump(.85f,1.7f,2.08f)+Bump(2.28f,2.91f,3.28f);
            float DownStroke => Bump(1.83f,2.08f,2.55f)+Bump(3.02f,3.28f,3.89f);

            void GuideSurface(bool hoe)
            {
                back.Oval(103,45,20,5,Ink,125);
                if(hoe)
                {
                    for(int i=0;i<3;i++)
                    {
                        int y=40+i*4;
                        if(t<2.08f || (t<3.28f && i>0))
                            for(int j=0;j<12;j++)
                            {
                                int x=92+j*2;
                                back.Line(x,y,x+Wave(1,2,j)+j%3-1,y+3+j%4,0x204e33,3);
                                back.Line(x,y+1,x+Wave(1,2,j)+j%3-1,y+3+j%4,j%2==0?Leaf:Green);
                            }
                        else
                        {
                            back.Oval(103,y,14,3,Bark);
                            back.Line(91,y+1,115,y+1,Wood,2);
                            for(int j=0;j<9;j++) back.Dot(92+j*3,y+1+j%2,Tan);
                        }
                    }
                }
                else if(t<3.28f)
                {
                    back.Line(91,44,119,50,Ink,7);
                    back.Line(91,44,119,50,Umber,5);
                    back.Line(91,45,119,51,Tan,2);
                    back.Line(112,49,118,58,Ink,4);
                    back.Line(112,49,118,58,Wood,2);
                    back.Line(116,55,123,55,Tan);
                    back.Oval(91,44,2,2,Straw);
                    if(t>=2.08f) back.Line(101,48,103,45,Ink,2);
                }
                else
                {
                    Timber(back,105,41);
                    Shine(105,50);
                }
            }

        }
    }
}
