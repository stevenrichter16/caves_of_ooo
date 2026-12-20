using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal const float FlintContact = 2.10f, WickContact = 2.10f;
            internal bool heldIgniter;
            internal Vector2 fireWrist, fireElbow, fireContact;

            // Step into range first. The wrist then turns the unlit head into
            // the fire, waits for it to catch and raises it clear of the body.
            void FireWorkAt(Vector2 point)
            {
                if (tool == Tool.FlintStriker) SparkAt(point);
                else LightAt(point, tool == Tool.WickrushCandle);
            }

            void FireStance(Vector2 step, float weight, float bend, float tilt)
            {
                var pivot = Feet + step * weight;
                actorX = R(pivot.x);
                actorY = R(pivot.y);
                crouch = bend;
                lean = tilt;
                strike = weight > .74f;
                shoulder = new Vector2(actorX,actorY) + Rotate(new Vector2(2,12-2*bend),lean);
            }

            // Solve the forearm after the step is snapped onto the pixel grid.
            // The same wrist drives the shaft, its wrapping and the flame.
            Vector2 FireGrip(Vector2 desired, bool near)
            {
                var joint = near ? shoulder : shoulder + Rotate(new Vector2(-2,1),lean);
                var hand = joint + Vector2.ClampMagnitude(desired - joint, WorkingReach);
                var elbow = FireElbow(joint,hand);
                if (near) { fireWrist = hand; fireElbow = elbow; }
                DrawSleeve(near ? front : back,joint,elbow,hand,near);
                return hand;
            }

            static Vector2 FireElbow(Vector2 joint, Vector2 hand)
            {
                var span = hand - joint;
                var normal = new Vector2(span.y,-span.x).normalized;
                return joint + span*.5f + normal * Mathf.Sqrt(ArmBone*ArmBone-span.sqrMagnitude*.25f);
            }

            // LightAt's settled grip at t=4.98. Only the flame moves. Idle
            // frames leave the worker's clock, joints and back plane alone.
            internal void CarryWick(bool candle, int phase)
            {
                front.Clear();
                var joint = Feet + new Vector2(2,12);
                var hand = joint + new Vector2(6,-2);
                float angle = candle ? 77 : 69;
                DrawSleeve(front,joint,FireElbow(joint,hand),hand,true);
                var tip = DrawLight(hand,angle,candle ? 6 : 9,candle);
                Gauntlet(front,hand,angle,true,false);
                WickFlame(tip,candle ? 5 : 10,candle,phase);
                front.Flush();
            }

            void LightAt(Vector2 point, bool candle)
            {
                float approach = S(.74f,1.75f) * S(4.38f,2.9f);
                float reach = S(1.02f,1.9f) * S(candle ? 3.54f : 3.34f,2.52f);
                float lift = S(2.53f,3.53f);
                float settle = S(3.64f,4.73f);
                float catchFire = S(WickContact,2.47f);

                // A carried striker, moss or lit taper is presented by the
                // other hand. Ground flames keep the selected sprite contact.
                if (heldIgniter) point = Feet + new Vector2(10,16);
                float length = candle ? 6 : 9;
                var line = point - (Feet + new Vector2(2,11));
                float bearing = Mathf.Atan2(line.y,Mathf.Max(5,line.x))*Mathf.Rad2Deg;
                float pitch = heldIgniter ? (candle ? 54 : 72) :
                    Mathf.Clamp(bearing + (candle ? 23 : 5),-65,76);
                float tilt = (candle ? -6 : -9)*approach;
                float bend = approach * Mathf.Lerp(.69f,.12f,Mathf.InverseLerp(-9,7,line.y));
                var grip = point - Rotate(Vector2.right*length,pitch);
                var span = grip - Feet - Rotate(new Vector2(2,12-2*bend),tilt);
                var step = span - Vector2.ClampMagnitude(new Vector2(Mathf.Max(4,span.x),span.y),7.2f);
                FireStance(heldIgniter ? Vector2.zero : step,approach,bend,tilt);

                // The candle is cupped upright. The longer torch rolls through
                // the coals and clears the hood on a broader outside arc.
                float arc = Mathf.Sin(Mathf.PI*reach);
                float rise = Bump(2.68f,3.57f,4.62f);
                float rest = candle ? 80 : 54;
                float angle = Mathf.Lerp(rest + (candle ? 5 : 23)*lift - settle*8,pitch,reach);
                angle += (candle ? 3 : 12)*arc;
                var carry = shoulder + new Vector2(4.5f+lift*1.5f,-4+(candle ? 5 : 6)*rise+lift*2);
                var hand = Vector2.Lerp(carry,grip,reach) + new Vector2(1.5f,2.5f)*arc;
                if (heldIgniter) OfferFlame(point,approach);
                var wrist = FireGrip(hand,true);
                fireContact = DrawLight(wrist,angle,length,candle);
                Gauntlet(front,wrist,angle,true,false);
                if (catchFire > 0) WickFlame(fireContact,catchFire*(candle ? 5 : 10),candle);
            }

            Vector2 DrawLight(Vector2 wrist, float angle, float length, bool candle)
            {
                var axis = Rotate(Vector2.right,angle);
                var side = new Vector2(-axis.y,axis.x);
                var tip = wrist + axis*length;
                var baseEnd = wrist - axis*(candle ? 2 : 3);
                var top = tip - axis*(candle ? 2 : 1);
                Stroke(baseEnd,top,Ink,candle ? 5 : 4);
                Stroke(baseEnd,top,candle ? Straw : Wood,candle ? 3 : 2);
                Stroke(baseEnd+side,top+side,candle ? GoldLight : Tan);
                if (candle)
                {
                    Stroke(top,tip,Ink);
                    Stroke(top+side,top-side,White);
                    Stroke(top-side,top-side-axis*2,GoldLight);
                }
                else
                {
                    var wrap = tip-axis*4;
                    Stroke(wrap,top,Ink,6);
                    Stroke(wrap,top,Umber,4);
                    for (int i=0; i<2; ++i)
                    {
                        var p = wrap+axis*i*2;
                        Stroke(p-side*2,p+side+axis,i==0 ? Tan : Straw);
                    }
                    Stroke(top-side,top+side,Bark);
                }
                return tip;
            }

            void OfferFlame(Vector2 point, float approach)
            {
                bool flint = source == "FlintStriker";
                bool moss = source == "FireMoss";
                bool taper = source == "WickrushCandle";
                float length = flint || moss ? 3 : taper ? 6 : 9;
                float angle = flint ? 28-45*S(1.68f,WickContact) : 48;
                var axis = Rotate(Vector2.right,angle);
                var at = point - Vector2.up*(flint || moss ? 0 : 2);
                var hand = FireGrip(Vector2.Lerp(shoulder+new Vector2(-5,-5),at-axis*length,approach),false);
                var end = hand+axis*length;
                if (flint || moss)
                {
                    Stroke(hand,end,Ink,4);
                    Stroke(hand,end,moss ? Red : Steel,2);
                    Stroke(hand+Vector2.up,end+Vector2.up,moss ? Fire : White);
                    Burst(R(point.x),R(point.y),WickContact,Gold,4,5);
                }
                else WickFlame(DrawLight(hand,angle,length,taper),taper ? 4 : 7,taper);
                Gauntlet(front,hand,angle,false,false);
            }

            void SparkAt(Vector2 oil)
            {
                const float scrape = 1.82f;
                float brace = S(.76f,1.53f)*S(4.12f,2.62f);
                float draw = Bump(.87f,1.45f,scrape);
                float flick = Bump(scrape,2.07f,2.73f);
                float snap = Bump(1.36f,1.85f,2.62f);
                // Aim the shower from the steel to the actual oil patch. On
                // a tall row let the sparks carry the last part of the gap.
                var start = Feet + new Vector2(11,10);
                var step = oil - start - Vector2.ClampMagnitude(oil-start,12);
                FireStance(step,brace,.66f*brace+.24f*snap,4*draw-9*brace-3*snap);
                var stone = start+step;
                var socket = Vector2.Lerp(shoulder+new Vector2(1,-4),stone-new Vector2(3,1),brace);
                var left = FireGrip(socket,false);
                var lip = left + new Vector2(3,1);
                var edge = lip+new Vector2(-3*draw+1.8f*flick,4*draw-3*flick);
                float angle = -39+draw*27-flick*25;
                var axis = Rotate(Vector2.right,angle);
                var right = FireGrip(Vector2.Lerp(shoulder+new Vector2(4,-4),edge-axis*5,brace),true);
                fireContact = right+axis*5;

                // Stone under the thumb, bright bevel dragged across the lip.
                front.Ring(R(left.x)+1,R(left.y),3,2,Ink);
                Stroke(left,lip,Iron,3);
                Stroke(left+Vector2.up,lip,Silver);
                Gauntlet(front,left,0,false,false);
                Stroke(right-axis,fireContact,Ink,4);
                Stroke(right,fireContact,Steel,2);
                Stroke(right+Vector2.up,fireContact,White);
                Gauntlet(front,right,angle,true,false);

                for (int i=0; i<8; ++i)
                {
                    float u = (t-scrape-i*.016f)/(FlintContact-scrape+.025f*(i%3));
                    if (u<0 || u>=1) continue;
                    var target = oil + new Vector2(i==0 ? 0 : i%2==0 ? i*.82f : -i*.82f,i%3);
                    var p = Vector2.Lerp(lip,target,u);
                    p.y += (7+i)*u*(1-u);
                    var v = target-lip + Vector2.up*(7+i)*(1-2*u);
                    Stroke(p-v.normalized*2,p,Fire);
                    front.Dot(R(p.x),R(p.y),i%2==0 ? White : Gold);
                }
                Burst(R(oil.x),R(oil.y),FlintContact,Gold,6,7);
                // Leave the durable embers to the native tile renderer.
                for (int i=-1;i<=1;i++)
                {
                    float offset = Mathf.Abs(i)*.21f;
                    float flash = Bump(FlintContact+offset,2.59f+offset,4.02f+offset);
                    if (flash > 0) WickFlame(oil+new Vector2(4*i,0),flash*(i==0 ? 10 : 6),false);
                }
            }

            void WickFlame(Vector2 tip, float size, bool taper, int carriedPhase = -1)
            {
                int x = R(tip.x), y = R(tip.y);
                bool carried = carriedPhase >= 0;
                float phase = carried ? carriedPhase*Mathf.PI/3 : 0;
                float time = carried ? 4.98f : t;
                int height = Mathf.Max(1,R(size*(1+.11f*Mathf.Sin(time*12+x+phase))));
                if (!carried) back.Glow(x,y+height/3,R(size*1.95f),Fire,108+Wave(12,7));
                for (int j=0;j<height;j++)
                {
                    float f = j/(float)height;
                    int cx = x+R(f*(taper ? .9f : 2)*Mathf.Sin(time*10+j*.38f+phase));
                    int radius = R((.18f+.14f*Mathf.Sin(f*Mathf.PI*1.66f))*size*(1-f*.59f));
                    front.Line(cx-radius,y+j,cx+radius,y+j,f>.65f ? Red : Fire);
                    if (j<height*.71f)
                        front.Line(cx-radius/2,y+j,cx+radius/2,y+j,f<.36f ? White : Gold);
                }
                if (!carried && !taper && size>5)
                {
                    float u = Mathf.Repeat(t*1.53f,1);
                    front.Dot(x+Wave(3,4),y+height+R(u*5),Gold,R((1-u)*206));
                }
            }
        }
    }
}
