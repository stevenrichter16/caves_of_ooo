using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            void StoreAt(Vector2 rim)
            {
                bool assign=gesture==ToolGesture.AssignGuard;
                float lift=S(.8f,1.85f), release=S(2.06f,2.65f);
                float reach=lift*S(4.32f,2.85f);
                var hand=Present(rim+new Vector2(-3,assign ? 1 : 4-3*release),reach,4);
                if (assign)
                {
                    var seal=rim+Vector2.up*2;
                    var pin=Vector2.Lerp(hand+Vector2.right*2,seal,release);
                    front.Ring(R(pin.x),R(pin.y),2,2,Gold);
                    front.Dot(R(pin.x),R(pin.y),GoldLight);
                    if (guard!=Vector2.zero && release>0)
                    {
                        int n=Mathf.Clamp(R(Vector2.Distance(guard,seal)/3),1,65);
                        for(int i=0;i<=n;i++)
                        {
                            float f=(float)i/n;
                            if(f>S(2.14f,3.44f)||f<S(3.56f,4.38f)) continue;
                            var p=Vector2.Lerp(seal,guard,f)+Vector2.up*(16*f*(1-f));
                            front.Dot(R(p.x),R(p.y),GoldLight);
                        }
                        Shine(R(guard.x),R(guard.y),3.29f);
                    }
                }
                else if (t<2.65f)
                {
                    // The payload slips behind the live container lip.
                    var p=hand+new Vector2(3,-3*release);
                    int x=R(p.x),y=R(p.y);
                    if(source=="IronSpikeComponent")
                    {
                        var dir=Rotate(Vector2.right,15-101*lift);
                        Stroke(p-3*dir,p+3*dir,Steel,2);
                        Stroke(p-3*dir,p+2*dir,White);
                        Stroke(p-3*dir-Vector2.right,p-3*dir+Vector2.right,Silver);
                    }
                    else if (source=="Cord" || source=="KnotflaxCord")
                    {
                        front.Ring(x,y,3,2,Bark);
                        front.Ring(x,y,2,2,Straw);
                        front.Line(x,y-1,x+4,y-2,Tan);
                    }
                    else
                    {
                        front.Box(x-3,y-2,6,5,Bark);
                        front.Box(x-2,y-1,4,3,Tan);
                        front.Line(x,y-2,x,y+2,Straw);
                    }
                }
                WorkGrip(hand);
            }

            void DoorAt(Vector2 latch)
            {
                bool turn=gesture==ToolGesture.SwingDoor;
                bool spike=gesture==ToolGesture.SpikeDoor;
                float reach=S(.8f,1.91f)*S(4.32f,3.05f);
                float push=S(1.89f,LatchTime);
                float seat=turn ? push : S(1.93f,2.55f);
                var socket=latch+new Vector2(turn ? -3 : -1,turn ? 0 : -4);
                var grip=socket+new Vector2(turn ? 3*push*(source=="close"?-1:1) : -5+3*seat,
                    turn ? -Bump(1.9f,2.14f,2.75f)*2 : 1);
                var hand=Present(grip,reach,2,turn ? .35f : .76f);
                if(turn)
                {
                    var knob=Vector2.Lerp(socket,grip,push);
                    front.Oval(R(knob.x),R(knob.y),1,1,Gold);
                }
                else
                {
                    var axis=Rotate(Vector2.right,Mathf.Lerp(58,spike ? -13 : -29,reach));
                    var pin=Vector2.Lerp(hand+axis*3,socket+axis,seat);
                    var tail=pin-axis*(spike ? 6 : 10);
                    Stroke(tail,pin,Ink,3);
                    Stroke(tail,pin,spike ? Steel : Wood,2);
                    Stroke(tail+Vector2.up,pin+Vector2.up,spike ? White : Straw);
                    if(spike) Stroke(tail-2*Vector2.up,tail+2*Vector2.up,Silver);
                    Burst(R(socket.x),R(socket.y),2.5f,spike ? Silver : Tan,4,5);
                }
                WorkGrip(hand);
            }

            void Runners(Vector2 basePoint)
            {
                float slide=S(1.41f,2.58f), pull=Bump(2.8f,3.28f,3.77f);
                var cross=Vector2.Lerp(Feet+new Vector2(4,7),basePoint+Vector2.left*6,slide);
                var hand=Present(cross+new Vector2(-3*pull,1+2*pull),S(4.55f,3.47f),2,.97f);
                for(int i=0;i<2;i++)
                {
                    var left=cross+Vector2.up*(4*i-2);
                    var right=left+Vector2.right*12;
                    var layer=i==0 ? front : back;
                    layer.Line(R(left.x)-2,R(left.y)+1,R(right.x),R(right.y),Bark,3);
                    layer.Line(R(left.x)-2,R(left.y)+1,R(right.x),R(right.y),Tan);
                    layer.Line(R(right.x),R(right.y),R(right.x)+2,R(right.y)+3,Wood,2);
                    if(t<3.88f) Stroke(left,hand,Straw);
                }
                WorkGrip(hand);
                Burst(R(cross.x),R(cross.y),2.53f,Tan,5,6);
            }

            void SurveyAt(Vector2 ground)
            {
                if (gesture==ToolGesture.SoundFloor)
                {
                    float lift=Bump(.88f,1.68f,2.08f);
                    var point=ground+new Vector2(5,7*lift);
                    var axis=Rotate(Vector2.up,18*lift-14*S(3.4f,4.3f));
                    var hand=Present(point+axis*7,S(.7f,1.24f)*S(4.67f,3.58f));
                    var foot=hand-axis*7;
                    Stroke(foot,hand+axis*7,Ink,3);
                    Stroke(foot,hand+axis*7,Steel);
                    Stroke(hand+axis*4,hand+axis*7,Gold);
                    WorkGrip(hand);
                    Burst(R(foot.x),R(foot.y),2.06f,Silver,4,5);
                    for(int i=0;i<3;i++) Ripple(R(ground.x)+5,R(ground.y),(t-2.07f-.38f*i)*.65f,23);
                    return;
                }
                var dir=source switch
                {
                    "east"=>Vector2.right*fixtureFacing, "west"=>Vector2.left*fixtureFacing,
                    "north"=>Vector2.up, "south"=>Vector2.down, _=>Vector2.zero
                };
                Vector2 Trace(float f)
                {
                    if(dir==Vector2.zero) return ground+Rotate(Vector2.right,360*f)*3;
                    var cross=new Vector2(-dir.y,dir.x);
                    if(f<.55f) return ground+dir*Mathf.Lerp(-4,4,f/.55f);
                    float v=(f-.55f)/.45f;
                    return ground+dir*(4-3*Mathf.Abs(2*v-1))+cross*(6*v-3);
                }
                float pour=S(1.53f,3.28f);
                var wrist=Present(Trace(pour)+new Vector2(-1,4),S(.83f,1.55f)*S(4.39f,3.4f),2,.95f);
                if(t>1.53f && t<3.53f)
                {
                    for(int i=0;i<=R(24*pour);i++)
                    {
                        var p=Trace(i/24f);
                        front.Dot(R(p.x),R(p.y),i%2==0 ? Silver : White);
                    }
                    Stroke(wrist+Vector2.right,Trace(pour),Silver);
                }
                WorkGrip(wrist);
            }
        }
    }
}
