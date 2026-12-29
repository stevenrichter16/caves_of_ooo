using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // Keep the lesson's two hammer beats. At impact solve the grip
            // backwards from the bottom of the hammer face on the actual blank.
            void DressPoint(Vector2 face)
            {
                bool peat = tool == Tool.PeatMallet;
                float work = S(.73f,1.32f)*S(4.58f,3.76f);
                float wind = Bump(.95f,1.61f,1.98f)+Bump(2.22f,2.9f,3.29f);
                float hit = Bump(peat?1.56f:1.68f,1.98f,2.39f)+Bump(peat?2.86f:2.99f,3.29f,3.83f);
                ReachFixture(face,.23f*work+.68f*hit,work);
                lean += wind*(peat?6:9);
                shoulder = new Vector2(actorX,actorY)+Rotate(new Vector2(2,12-2*crouch),lean);
                var carry = shoulder+new Vector2(5,-3);
                float set = S(.73f,1.35f);
                float lift = S(3.65f,4.58f);
                var blank = Vector2.Lerp(carry,face,set*(1-lift));
                blank.y += 4*Mathf.Sin(Mathf.PI*(set+lift));
                int x=R(blank.x), y=R(blank.y);
                if (t < 3.29f)
                {
                    bool drawn = t >= 1.98f;
                    int w = drawn ? 12 : 10;
                    front.Box(x-5,y,w,drawn ? 3 : 4,Ink);
                    front.Box(x-4,y+1,w-2,drawn ? 1 : 2,Steel);
                    front.Line(x-4,y+(drawn ? 1 : 2),x+1,y+(drawn ? 1 : 2),Silver);
                    if (drawn) front.Dot(x+6,y+1,White);
                }
                else
                {
                    front.Line(x-5,y+1,x+5,y+1,Ink,3);
                    front.Line(x-4,y+1,x+6,y+1,Silver);
                    front.Line(x-4,y-1,x-4,y+3,Ink,3);
                    front.Line(x-4,y-1,x-4,y+3,Steel);
                    front.Dot(x-4,y+3,White);
                    front.Dot(x+5,y+1,White);
                    Shine(x,y+3,3.64f,Foam);
                }
                var pinch = blank+new Vector2(-4,1);
                if (t < 1.33f || t > 3.86f) Grip(pinch);
                else
                {
                    float angle = Mathf.Lerp(55+(peat?39:54)*wind,20,hit);
                    var contact = face+Vector2.up*(t<1.98f?3:2);
                    var ready = shoulder+new Vector2(5-3*wind,1+5*wind);
                    var hand = Vector2.Lerp(ready,contact-Rotate(new Vector2(13,-5),angle),hit);
                    float liftHammer = S(1.33f,1.62f)*S(3.86f,3.56f);
                    hand = Vector2.Lerp(pinch,hand,liftHammer);
                    Swing(R(hand.x),R(hand.y),angle,true,world:true);
                }
                Burst(R(face.x),R(face.y)+3,1.98f,peat?Straw:Gold,7,10);
                Burst(R(face.x),R(face.y)+2,3.29f,peat?Gold:GoldLight,10,13);
            }

            // Steam rises from the submitted vent. The hood and outlet move
            // together, while condensed droplets fall into the selected receiver.
            void CondenseAt(Vector2 vent)
            {
                float seat=S(.8f,1.6f)*S(4.54f,3.66f);
                ReachFixture(vent,.63f*seat,seat);
                var carry = shoulder+new Vector2(4,-4);
                var hood = Vector2.Lerp(carry,vent+Vector2.up*9,seat);
                var spout = hood+new Vector2(10,-1);
                // A brass loop holds the flask underneath the spout during the lift.
                var bottle = spout + Vector2.down*8;
                var strap = spout + Vector2.left*4;
                Stroke(strap+Vector2.up*3,strap+Vector2.down*6,Ink,2);
                Stroke(strap+Vector2.up*3,strap+Vector2.down*6,Tan);
                Stroke(strap+Vector2.down*6,bottle+Vector2.up*2,Straw);
                int x=R(hood.x),y=R(hood.y);
                for(int i=0;i<6;i++)
                {
                    float u=Mathf.Repeat(t*1.28f+i/6f,1);
                    int px=R(vent.x+2*Mathf.Sin(u*5+i*2)),py=R(vent.y+u*(13-5*seat));
                    front.Oval(px,py,1+i%2,2,i%2==0?White:Silver,R(180*(1-u*.65f)*seat));
                }
                Stroke(hood+Vector2.up*2,spout+Vector2.up*3,Ink,4);
                Stroke(spout+Vector2.up*3,spout,Ink,4);
                Stroke(hood+Vector2.up*2,spout+Vector2.up*3,Tan,2);
                Stroke(spout+Vector2.up*3,spout,Straw,2);
                front.Oval(x,y,6,3,Ink);
                front.Oval(x,y+1,5,2,Tan);
                front.Box(x-6,y-1,13,2,Steel);
                front.Box(x-4,y+1,4,1,GoldLight);
                front.Box(x-1,y+3,3,2,Ink);
                var hand=hood+new Vector2(-4-3*seat,-2);
                Stroke(hood+Vector2.left*4,hand,Ink,3);
                Stroke(hood+Vector2.left*4,hand,Silver);
                Grip(hand);
                int bx=R(bottle.x),by=R(bottle.y);
                bool skin=source=="Waterskin";
                front.Oval(bx,by-1,4,4,Ink);
                front.Oval(bx,by-1,3,3,skin?Wood:Iron);
                front.Box(bx-2,by+1,5,3,Ink);
                front.Box(bx-2,by+3,5,1,skin?Tan:Silver);
                front.Line(bx-2,by-1,bx-2,by+1,skin?Straw:Silver);
                if (t>1.83f && t<3.41f)
                {
                    float fall=Mathf.Repeat((t-1.83f)*2,1);
                    int dy=R(Mathf.Lerp(spout.y-1,bottle.y+3,fall*fall));
                    front.Box(bx,dy,1,2,Foam);
                    front.Dot(bx,dy,White);
                }
                int fill=R(3*S(2.22f,3.35f));
                if(fill>0)
                {
                    front.Box(bx-2,by-3,5,fill,Water);
                    front.Line(bx-2,by-3+fill,bx+2,by-3+fill,Foam);
                }
                Shine(bx,by,3.52f,Foam);
            }

            // Shape the two clay pieces around the spike in the furnace mouth.
            // Leave the station's own animated coals visible between the jaws.
            void ShapeNozzle(Vector2 lip)
            {
                float feed=S(.84f,1.87f), pull=S(3.42f,4.48f);
                float reach=feed-pull;
                ReachFixture(lip,.8f*reach,reach);
                float turn=Bump(1.68f,2.12f,2.57f)+Bump(2.7f,3.13f,3.51f);
                var grip=shoulder+new Vector2(4,turn*2-2);
                var core=Vector2.Lerp(grip+new Vector2(4,1),lip+new Vector2(0,2+turn*2),reach);
                int x=R(core.x),y=R(core.y);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    var jaw = core + new Vector2(-2,sign*2);
                    var handle = grip + Vector2.down*(sign*2);
                    Stroke(handle,jaw,Ink,3);
                    Stroke(handle,jaw,Steel);
                }
                if(t<3.29f)
                {
                    front.Line(x-4,y,x+4,y,Ink,3);
                    front.Line(x-4,y,x+4,y,t<1.98f?Silver:GoldLight);
                    int gap=R(3-2*S(1.74f,3.09f));
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        front.Oval(x+sign,y+sign*gap,3,2,Ink);
                        front.Oval(x+sign,y+sign*gap,2,1,t<1.96f?Tan:Fire);
                    }
                }
                else
                {
                    for(int i=-4;i<=4;i++)
                    {
                        int h=1+(i+4)/3;
                        front.Box(x+i,y-h-1,1,2*h+3,Ink);
                        front.Box(x+i,y-h,1,2*h+1,t<3.7f?Fire:Wood);
                        front.Dot(x+i,y+h,Straw);
                    }
                    front.Oval(x+4,y,2,4,Steel);
                    front.Oval(x+4,y,1,3,Ink);
                    front.Dot(x+3,y+3,White);
                }
                Burst(R(lip.x),R(lip.y)+3,1.98f,Fire,6,10);
                Burst(R(lip.x),R(lip.y)+3,3.29f,Gold,9,13);
                Grip(grip);
            }
        }
    }
}
