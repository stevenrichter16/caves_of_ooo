using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            void SparkPath(Vector2 from, Vector2 to, float intensity)
            {
                if(intensity<=0) return;
                var end=Vector2.Lerp(from,to,intensity);
                int count=Mathf.Max(2,R(Vector2.Distance(from,end)/3));
                var d=(end-from).normalized;
                var cross=new Vector2(d.y,-d.x);
                var prev=from;
                for(int i=1;i<=count;i++)
                {
                    var p=Vector2.Lerp(from,end,(float)i/count);
                    if(i<count) p+=cross*Wave(2,38,2.4f*i);
                    Stroke(prev,p,Water,3);
                    Stroke(prev,p,White);
                    if(i%4==2) Stroke(p,p+cross*Wave(5,11,i)+d*2,Foam);
                    prev=p;
                }
                front.Oval(R(end.x),R(end.y),3,3,Foam,130);
            }

            void AimAt(Vector2 point)
            {
                bool heat=gesture==ToolGesture.DirectHeat;
                float raise=S(.89f,1.8f)*S(4.52f,3.38f);
                float pulse=S(1.81f,heat ? 2.39f : 2.03f)*S(heat ? 3.48f : 2.88f,heat ? 3.07f : 2.56f);
                var joint=Feet+new Vector2(3,12);
                var dir=(point-joint).normalized;
                var axis=Vector2.Lerp(Vector2.right,dir,raise).normalized;
                var grip=Present(joint+dir*(5-1.5f*pulse),raise,2,.3f);
                var tip=grip+axis*(heat ? 6 : 9);
                var perp=new Vector2(-axis.y,axis.x);
                Stroke(grip-axis*3,tip,Ink,4);
                Stroke(grip-axis*3,tip,heat ? Tan : Steel,2);
                if(heat)
                {
                    supportHand=grip-axis*2;
                    for(int i=-2;i<=2;i++) Stroke(tip-axis*2,tip+perp*i,i==2 ? Gold : Wood);
                    if(pulse>0)
                    {
                        for(int i=-2;i<=2;i++)
                        {
                            var tongue=Vector2.Lerp(tip,point,pulse*(1-.08f*Mathf.Abs(i)));
                            tongue+=perp*(i+Wave(1,33,i));
                            Stroke(tip,tongue,i==0 ? GoldLight : i%2==0 ? Red : Fire);
                        }
                        Stroke(tip,Vector2.Lerp(tip,point,.67f*pulse),GoldLight);
                    }
                    Burst(R(point.x),R(point.y),2.34f,source=="ice" ? Foam : Fire,7,9);
                }
                else
                {
                    for(int i=-1;i<=1;i++) Stroke(tip-axis*4,tip+perp*i*2,i==0 ? Gold : Tan);
                    SparkPath(tip,point,pulse);
                    Burst(R(point.x),R(point.y),1.99f,Foam,8,11);
                }
                WorkGrip(grip);
            }

            void LoadMechanism()
            {
                bool trap=gesture==ToolGesture.LoadTrap;
                float load=S(1.15f,2.46f), lockIt=Bump(2.49f,2.89f,3.28f);
                var mount=Feet+new Vector2(7,9);
                var hand=Present(mount+new Vector2(-1,1-lockIt),S(.87f,1.23f)*S(4.31f,3.47f),1);
                var core=hand+new Vector2(2,1);
                int x=R(core.x),y=R(core.y);
                if(trap)
                {
                    front.Oval(x,y-2,6,3,Ink);
                    front.Ring(x,y-2,5,2,Steel);
                    for(int i=-1;i<=1;i++)
                    {
                        int h=R(6-4*lockIt);
                        front.Line(x-5,y-2,x+i*2,y+h-2,Silver);
                    }
                }
                else
                {
                    Stroke(core+new Vector2(-5,-3),core+new Vector2(7,4),Ink,4);
                    Stroke(core+new Vector2(-5,-3),core+new Vector2(7,4),Steel,2);
                    front.Ring(x+6,y+3,2,2,Gold);
                }
                var root=core+new Vector2(-3,5)*(1-load);
                int color=source=="heat" ? Fire : source=="cold" ? Foam : GoldLight;
                front.Oval(R(root.x),R(root.y),2,2,Umber);
                front.Oval(R(root.x),R(root.y),1,1,color);
                supportHand=root-Vector2.right*3;
                WorkGrip(hand);
                if(!trap) SparkPath(core,core+new Vector2(6,3),Bump(2.55f,2.84f,3.17f));
                else Burst(x,y,2.83f,color,4,4);
            }

            void WindAt(Vector2 point)
            {
                bool fan=gesture==ToolGesture.FanCloud;
                float blow=Bump(1.29f,1.88f,2.51f)+Bump(2.52f,2.98f,3.59f);
                float raise=S(.85f,1.49f)*S(4.48f,3.41f);
                var dir=(point-Feet-Vector2.up*11).normalized;
                var axis=Vector2.Lerp(Vector2.right,dir,raise).normalized;
                var normal=new Vector2(-axis.y,axis.x);
                var hand=Present(Feet+new Vector2(4,11)+axis*(3+blow*2),raise);
                var tip=hand+axis*9;
                if(fan)
                {
                    for(int i=-3;i<=3;i++)
                    {
                        var shaft=Rotate(axis,47-79*blow+i*9);
                        Stroke(hand+shaft*3,hand+shaft*10,i%2==0 ? Green : Light,2);
                        Stroke(hand,hand+shaft*7,i==0 ? Gold : Leaf);
                    }
                }
                else
                {
                    var nose=hand+axis*6;
                    for(int side=-1;side<=1;side+=2)
                    {
                        var handle=hand+normal*(side*(3-2*blow));
                        Stroke(handle,nose,Bark,3);
                        Stroke(handle-axis*2,nose,Tan);
                        if(side==-1) supportHand=handle-axis;
                    }
                    for(int i=1;i<=4;i++)
                    {
                        var pleat=hand+axis*i;
                        var w=normal*((1-i*.15f)*(3-2*blow));
                        Stroke(pleat-w,pleat+w,i%2==0 ? Umber : Wood);
                    }
                    Stroke(nose,tip,Steel,2);
                }
                WorkGrip(hand);
                for(int i=0;i<6;i++)
                {
                    float u=(t-(i<3 ? 1.77f : 2.86f)-.07f*(i%3))*1.27f;
                    if(u<0 || u>1) continue;
                    var p=Vector2.Lerp(tip,point+dir*(fan ? 5 : 13),u)+normal*((i%3-1)*(2+4*u)+Wave(1,12,i));
                    Stroke(p,p+dir*3,i%2==0 ? Silver : Foam);
                }
            }

            void BraceAt(Vector2 point)
            {
                float brace=S(.89f,1.92f)*S(4.5f,3.25f);
                if(gesture==ToolGesture.PlantBoots)
                {
                    float first=Bump(.9f,1.34f,1.82f),second=Bump(2.01f,2.42f,2.74f);
                    var palm=Present(Feet+new Vector2(8,8),brace,1,.59f+second*.3f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        int x=actorX+side*R(2+2*brace), y=actorY+R(3*(side<0?first:second));
                        front.Box(x-2,y,5,4,Iron);
                        front.Line(x-2,y,x+3,y,Silver);
                        front.Line(x-2,y+2,x+2,y+2,Steel);
                        Burst(x,actorY,side<0 ? 1.79f : 2.71f,Tan,4,6);
                    }
                    WorkGrip(palm);
                    return;
                }
                bool screen=gesture==ToolGesture.GroundCharge;
                var hand=Present(screen ? Feet+new Vector2(8,10) : point,brace,2,.6f);
                int px=R(hand.x),py=R(hand.y);
                if(screen)
                {
                    front.Box(px,py-5,7,11,Iron);
                    for(int i=0;i<=6;i+=2) front.Line(px+i,py-5,px+i,py+5,Tan);
                    for(int j=-5;j<=5;j+=2) front.Line(px,py+j,px+6,py+j,Gold);
                    SparkPath(hand+new Vector2(5,-4),point,S(1.91f,2.37f)*S(3.32f,2.89f));
                    Burst(R(point.x),R(point.y),2.32f,Gold,5,7);
                }
                else
                {
                    supportHand=hand+new Vector2(-2,3);
                    for(int i=-1;i<=1;i++) front.Line(px+i,py,px+i,py+3+(i==0 ? 1 : 0),Tan);
                    front.Line(px-2,py-1,px+2,py-1,Green,2);
                    Burst(px,py,1.9f,Tan,4,4);
                }
                WorkGrip(hand);
            }
        }
    }
}
