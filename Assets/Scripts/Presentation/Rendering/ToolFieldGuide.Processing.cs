using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // The lesson and live action share the strokes. The second hand
            // replaces the demonstration bench when working from the pack.
            internal float Cutting => Bump(1.22f,2.11f,2.74f)+Bump(2.74f,3.27f,3.78f);
            internal float Shaking => S(1.25f,1.65f)*S(3.72f,3.25f);
            internal const float FixtureContact=2.42f;
            internal float Collecting => Bump(1.29f,FixtureContact,3.62f);
            internal bool placingFixture;
            internal Vector2 fixtureOffset;

            void Support(Vector2 palm)
            {
                int x=R(palm.x),y=R(palm.y);
                back.Line(actorX,actorY+10,x,y,Ink,4);
                back.Line(actorX,actorY+10,x,y,Umber,2);
                front.Oval(x,y,2,2,Ink);
                front.Box(x-1,y-1,3,2,Tan);
                front.Box(x-1,y+1,2,1,Straw);
            }

            void CutLeather()
            {
                bool armour=source=="LeatherArmor", sword=tool==Tool.ShortSword;
                float cut=Cutting, ready=S(.72f,1.31f), stow=S(3.88f,4.71f);
                float hold=ready*(1-stow);
                var panel=Feet+new Vector2(4+11*hold,6+hold-cut+2*Bump(3.3f,3.85f,4.35f));
                Reach(panel,.35f*hold+.52f*cut);
                int x=R(panel.x),y=R(panel.y);
                Support(panel+new Vector2(-4,-1));
                // Pin one end. Open the actual slit in two passes and let the
                // unsecured margin fall away as the second cut clears it.
                float slit=S(1.68f,2.11f)+S(2.91f,3.27f);
                float fall=S(3.27f,3.87f);
                int end=x+5-R(3*fall), top=y+(armour?3:2);
                if(armour && fall<1)
                {
                    int collar=top+1-R(fall*9);
                    for(int i=-1;i<=1;i+=2)
                    {
                        int side=x+i*(4+R(fall*3));
                        int alpha=R(255*(1-fall*fall));
                        front.Box(side-2,collar-2,5,5,Ink,alpha);
                        front.Box(side-1,collar-1,3,3,Wood,alpha);
                        front.Box(side-1,collar+1,3,1,Tan,alpha);
                    }
                }
                int bottom=y-(armour?3:2);
                front.Box(x-5,bottom,end-x+6,top-bottom+1,Ink);
                front.Box(x-4,bottom+1,end-x+4,top-bottom-1,armour?Umber:Wood);
                front.Line(x-4,top-1,end-1,top-1,Tan);
                for(int i=x-3;i<end;i+=3) front.Dot(i,bottom+1,armour?Gold:Bark);
                int split=R(9*slit*.5f);
                if(split>0 && fall<1) front.Line(x+5-split,y,x+5,y,Ink);
                if(fall>0)
                {
                    int loose=y-R(fall*8);
                    front.Line(x+1,loose,x+5+R(3*fall),loose+R(3*fall),Bark,2,R(255*(1-fall)));
                    if(!armour)
                    {
                        front.Box(x-5,bottom,8,top-bottom+1,Ink);
                        for(int i=0;i<3;i++)
                            front.Oval(x-4+i*2,y,1,2,i==1?Tan:Wood);
                        front.Line(x-4,y,x,y,Bark);
                        front.Box(x-2,y-1,1,3,Gold);
                    }
                    else front.Line(x-4,y,end-1,y,Wood);
                }
                front.Box(x-5,y-1,2,2,Straw);
                Burst(x,y,2.11f,Tan,3,5);
                Burst(x-4,y,3.27f,Straw,3,5);

                // Solve the grip from the blade's cutting edge. A longer
                // sword bears on its middle, a dagger near its tip.
                if(t>=3.9f)return;
                float draw=S(.72f,1.37f)*S(3.9f,3.33f);
                float angle=Mathf.Lerp(58,-29,cut)-69*(1-draw);
                Vector2 edge=Rotate(Vector2.right,angle);
                Vector2 normal=new(-edge.y,edge.x);
                var seam=new Vector2(x+5-split,y);
                var raised=shoulder+new Vector2(3+draw*2,3*draw-3);
                var hand=Vector2.Lerp(raised,seam-edge*(sword?8:7)+normal,Mathf.Min(1,cut*1.21f));
                int length=R((sword?14:9)*(.42f+.58f*draw));
                var guard=hand+edge*3;
                var tip=hand+edge*length;
                Stroke(hand-edge*2,tip,Ink,4);
                Stroke(guard,tip,Steel,2);
                Stroke(guard+normal,tip,White);
                Stroke(guard-normal*2,guard+normal*2,Gold,2);
                Stroke(hand-edge*2,hand+edge,Wood,2);
                Grip(hand);
            }

            void ReachFixture(Vector2 rim,float bend,float approach)
            {
                Reach(rim,bend);
                // A bare hand has no handle to span a 24-pixel row. Step
                // beside the rim before stretching out to it, then keep that
                // foot planted until the hand has withdrawn.
                float row=rim.y-Feet.y-10;
                if(Mathf.Abs(row)<12) return;
                var step=new Vector2(rim.x-Feet.x-9,Mathf.Clamp(row*.72f,-16,18));
                var foot=Feet+step*approach;
                actorX=R(foot.x); actorY=R(foot.y);
                lean=-5*bend;
                shoulder=new Vector2(actorX,actorY)+Rotate(new Vector2(2,12-2*crouch),lean);
            }

            void SeparateAt(Vector2 spot)
            {
                bool frame=tool==Tool.SeedFrame;
                bool flax=frame || source=="KnotflaxSeedHeads";
                float load=S(.8f,1.42f), lift=S(3.56f,4.42f);
                float hold=load*(1-lift), shake=Shaking;
                // The sieve has its own shallow collecting pan. On the public
                // cloth the fixed rail of the real tile is the catch surface.
                var pan=frame?spot:Feet+new Vector2(5+7*hold,6-4*hold+4*lift);
                if(frame) ReachFixture(pan,.70f*hold+.16f*shake,load*S(4.64f,4.04f));
                else Reach(pan,.70f*hold+.16f*shake);
                bool above=frame && pan.y>Feet.y+24;
                var mesh=pan+new Vector2(shake*Wave(2,22),4+hold*(frame?(above?0:2):5)+shake*Wave(1,14));
                if(frame) mesh=Vector2.Lerp(shoulder+new Vector2(6,-4),mesh,load);
                int px=R(pan.x), py=R(pan.y);
                var catchHand=Vector2.Lerp(pan+Vector2.left*3,shoulder+Vector2.down*4,lift);
                var pile=frame?Vector2.Lerp(pan,catchHand+Vector2.up*2,lift):pan;
                if(!frame)
                {
                    back.Oval(px,44,6,1,Ink,R(115*hold));
                    front.Oval(px,py,7,2,Ink);
                    front.Oval(px,py,6,1,Wood);
                    front.Line(px-4,py,px+4,py,Bark);
                    front.Line(px-4,py-1,px+4,py-1,Tan);
                }
                float putAway=S(3.20f,3.63f);
                var palm=Vector2.Lerp(mesh+Vector2.left*5,shoulder+Vector2.down*4,putAway);
                if(t<3.63f)
                {
                    int mx=R(palm.x)+5,my=R(palm.y);
                    int n=R(10*(1-S(1.45f,3.13f)));
                    for(int i=0;i<n;i++)
                    {
                        int dx=mx-4+i;
                        front.Line(dx,my,dx+1,my+2+i%3,flax?Straw:Steel);
                        front.Dot(dx,my+2+i%3,flax?Leaf:Silver);
                    }
                    if(!frame)
                    {
                        int span=R(6*(1-putAway));
                        int middle=mx-6+span;
                        for(int i=-span+1;i<span;i+=2) front.Line(middle+i,my,middle+i+1,my-2,Silver);
                        front.Line(middle-span,my-2,middle+span,my-2,Iron);
                        front.Line(middle-span,my+1,middle+span,my+1,Ink,3);
                        front.Line(middle-span,my+1,middle+span,my+1,Tan);
                        front.Line(middle+span,my+1,middle+span-1,my-2,Wood,2);
                    }
                    else if(n>0) front.Line(mx-4,my,mx-4+n,my+1,Tan,2);
                }
                // Freeze each grain's launch position at release so the stream
                // keeps falling freely as the wrist reverses direction.
                for(int i=0;i<28;i++)
                {
                    float launch=1.45f+i*.06f, d=t-launch;
                    if(d<0)continue;
                    float u=Mathf.Clamp01(d*2.4f);
                    bool chaff=flax && i%2==0;
                    bool drift=chaff && source!="DryKnotflaxChaff";
                    if(drift && u>=1) continue;
                    int a=px+R(2*Mathf.Sin(launch*22))+i%8-4;
                    int b=py+(frame?(above?4:6):7)+R(Mathf.Sin(launch*14));
                    int dest=R(pile.x)+R(((i%2==0?3:-3)+i%3-1)*(1-.65f*lift));
                    int color=flax?(chaff?Straw:Leaf):(i%2==0?Silver:White);
                    if(drift) {dest+=7; b+=2;}
                    front.Box(L(a,dest,u),L(b,R(pile.y)+1+i%2,u*u),i%4==0?2:1,1,color,drift?R(255*(1-u)):255);
                }
                Grip(Vector2.Lerp(palm,catchHand,S(3.24f,3.56f)));
            }

            // Offset is relative to the installed rim, in the same local pixel
            // coordinates used by the gripping hand and terrain transform.
            bool IsTrap => tool is Tool.CampFishTrap or Tool.WovenFishTrap;
            Vector2 FixtureCarry => Feet+(IsTrap || tool == Tool.CampStill ? new Vector2(10,18) : new Vector2(9,13));
            internal Vector2 InitialFixtureOffset(int x,int y) => FixtureCarry-new Vector2(x,y);

            void FixtureAt(Vector2 pan)
            {
                float reach=Collecting;
                ReachFixture(pan,reach,S(.78f,2.02f)*S(4.36f,3.03f));
                var carry=shoulder+new Vector2(4,-3);
                float lower=S(.73f,FixtureContact);
                var rim=Vector2.Lerp(FixtureCarry,pan,lower);
                rim.y+=3*Mathf.Sin(lower*Mathf.PI);
                fixtureOffset=rim-pan;
                if(placingFixture)
                {
                    var fingers=rim+Vector2.left*(tool==Tool.CampFishTrap?5:4);
                    Grip(Vector2.Lerp(fingers,carry,S(2.55f,3.85f)));
                    return;
                }
                if(IsTrap)
                {
                    TakeFish(pan,carry,reach);
                    return;
                }
                float lift=S(FixtureContact,3.98f);
                var palm=Vector2.Lerp(carry,pan,reach);
                if(t>=FixtureContact)
                {
                    palm=Vector2.Lerp(pan,carry,lift);
                    palm.y+=Mathf.Sin(lift*Mathf.PI)*6;
                }
                Grip(palm);
                if(t<FixtureContact || t>4.3f)return;
                int color=source switch
                {
                    "AcidCrust"=>Leaf, "RimeFlake"=>Foam,
                    "VentScale"=>Fire, _=>GoldLight
                };
                int x=R(palm.x),y=R(palm.y)+2, size=R(2*S(4.3f,3.83f));
                front.Oval(x,y,size+1,size,Ink);
                front.Oval(x,y,size,size-1,color);
                front.Dot(x-1,y+size-1,White);
                front.Dot(x+1,y+size,White);
            }
        }
    }
}
