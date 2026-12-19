using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // The live station never flips. Convert its local offsets into
            // the actor's mirrored drawing plane before solving the reach.
            internal int fixtureFacing;
            internal const float SealRig = 3.13f;

            void WindRod(Vector2 bench)
            {
                float set = S(.76f,1.43f), lift = S(3.56f,4.61f);
                float press = Bump(1.57f,1.98f,2.34f) + Bump(2.86f,3.29f,3.65f);
                float work = set - lift;
                ReachFixture(bench, .42f*work + .45f*press, work);
                var hand = shoulder + new Vector2(5,-3);
                var shaft = Vector2.Lerp(hand,bench+Vector2.up*2,work);
                shaft.y += Mathf.Sin(work*Mathf.PI)*4;
                var axis = Rotate(Vector2.right, (1-work)*(20+lift*18));
                var start = shaft-axis*6;
                var tip = shaft+axis*6;
                Stroke(start,tip,Ink,4);
                Stroke(start,tip,Steel,2);
                Stroke(shaft+Vector2.up,tip+Vector2.up,White);
                float turns = S(1.38f,3.25f);
                for (int i=0; i<6 && i < R(turns*6); ++i)
                {
                    var binding = start+axis*(i+1);
                    var up = new Vector2(-axis.y,axis.x)*2;
                    Stroke(binding-up,binding+up,i%2==0 ? Tan : Straw);
                }
                if (t<3.29f)
                {
                    var wrap = start+axis*(1+6*turns);
                    var coil = wrap+new Vector2(-3,4+2*Mathf.Cos(turns*4*Mathf.PI)-press*3);
                    float take = S(1.1f,1.62f);
                    coil=Vector2.Lerp(hand,coil,take);
                    int w=R(4-2*turns);
                    front.Ring(R(coil.x),R(coil.y),w+1,w,Ink);
                    front.Ring(R(coil.x),R(coil.y),w,w,Straw);
                    Stroke(coil+Vector2.right*w,wrap,Tan);
                    Grip(Vector2.Lerp(start,coil+Vector2.left*w,take));
                }
                else
                {
                    front.Ring(R(tip.x),R(tip.y),3,3,Ink);
                    front.Ring(R(tip.x),R(tip.y),2,2,Gold);
                    front.Dot(R(tip.x)+1,R(tip.y)+2,White);
                    Grip(start+axis*2);
                    Shine(R(tip.x),R(tip.y),3.57f,Foam);
                }
                Burst(R(bench.x)-3,R(bench.y)+2,1.98f,Tan,4,5);
                Burst(R(bench.x),R(bench.y)+2,3.29f,Gold,6,8);
            }

            void PatchAt(Vector2 bed)
            {
                // The crack slopes between columns 10 and 8 of the existing
                // masonry bed. Tamp the base first, then smooth the surface.
                bool finish = t>=2.41f;
                var target = bed+new Vector2(finish ? 2*fixtureFacing : 0,finish ? 1 : 0);
                float hit = finish ? SealRig : 1.78f;
                float reach = Bump(hit-.85f,hit,hit+.64f);
                float settle = S(.8f,1.51f)*S(4.35f,3.54f);
                ReachFixture(target,.22f*settle+.68f*reach,settle);
                var palm = Vector2.Lerp(shoulder+new Vector2(4,-5),target,reach);
                palm.y += 3*Mathf.Sin(Mathf.PI*reach);
                if (t>=1.78f && t<SealRig)
                    front.Box(R(bed.x)-1,R(bed.y)-1,3,2,Wood);
                if(t<hit)
                {
                    int x=R(palm.x), y=R(palm.y);
                    front.Oval(x,y,3,2,Bark);
                    front.Oval(x,y,2,1,Wood);
                    front.Line(x-1,y+1,x+1,y+1,Tan);
                }
                else if (finish) palm.x += 4*S(SealRig,3.64f);
                Grip(palm+new Vector2(-3,1));
                Burst(R(bed.x),R(bed.y),1.78f,Tan,7,8);
                Burst(R(bed.x)+2*fixtureFacing,R(bed.y)+1,SealRig,Straw,7,9);
                if (finish) Shine(R(bed.x),R(bed.y),3.54f,Straw);
            }

            // Each bone is five sprite pixels. Move the stance to bring
            // the grip within a bent arm's reach, before solving the elbow.
            // The hand stays pinned to the glass and the glass to the outlet.
            const float ArmBone = 5f, WorkingReach = 8.4f;
            internal Vector2 stillWrist, stillElbow;
            void FitStillArm(Vector2 wrist)
            {
                var span = wrist-shoulder;
                if (span.sqrMagnitude > WorkingReach*WorkingReach)
                {
                    // Keep the soles down on a horizontal reach. Taller rows
                    // also need a step toward the station along the map depth.
                    float dy = Mathf.Clamp(span.y,-7,7);
                    float dx = Mathf.Sqrt(WorkingReach*WorkingReach-dy*dy);
                    var step = Vector2Int.RoundToInt(span-new Vector2(Mathf.Sign(span.x)*Mathf.Min(dx,Mathf.Abs(span.x)),dy));
                    actorX += step.x;
                    actorY += step.y;
                    shoulder += (Vector2)step;
                    span = wrist-shoulder;
                }
                var normal = new Vector2(span.y,-span.x).normalized;
                float bend = Mathf.Sqrt(Mathf.Max(0,ArmBone*ArmBone-span.sqrMagnitude*.25f));
                stillElbow = shoulder + span*.5f + normal*bend;
                stillWrist = wrist;
            }

            void DistillAt(Vector2 pot)
            {
                bool brew = tool == Tool.AlchemyStill;
                int feed = brew ? Tan : 0x98a447;
                int product = brew ? Gold : LiquidColor;
                var mouth = pot + Vector2.left*(2*fixtureFacing);
                var pipe = pot + Vector2.right*(5*fixtureFacing);
                float transfer = S(2.16f,3.06f);
                float work = S(.76f,1.53f)*S(4.72f,3.81f);
                float pour = work*(1-transfer);
                ReachFixture(pot,.38f*pour+.62f*work*transfer,work);
                var neck = Rotate(Vector2.up,-112*pour);
                var gripToLip = neck*4+new Vector2(3-2*pour,1+pour);
                var feedGrip = mouth+new Vector2(-2,2)-Rotate(Vector2.up,-112)*4;
                var receiveGrip = pipe+new Vector2(-3,-9);
                var wrist = Vector2.Lerp(shoulder+new Vector2(5,-3),
                    Vector2.Lerp(feedGrip,receiveGrip,transfer),work);
                wrist.y += 1.7f*Mathf.Sin(Mathf.PI*transfer);
                FitStillArm(wrist);
                var lip = wrist+gripToLip;
                float drain = S(1.52f,2.24f);
                if (brew && t<1.94f)
                {
                    // Feed the salt and moss from the hand into the same neck.
                    for(int i=0; i<2; i++)
                    {
                        float drop=S(.87f+i*.22f,1.62f+i*.32f);
                        if (drop>=1) continue;
                        var at = Vector2.Lerp(shoulder+new Vector2(6,4),mouth,drop);
                        at.y+=Mathf.Sin(Mathf.PI*drop)*(8+4*i);
                        int x=R(at.x), y=R(at.y);
                        front.Box(x-2,y-2,5,5,Ink);
                        front.Box(x-1,y-1,3,3,i==0 ? Red : Silver);
                        front.Dot(x,y+2,i==0 ? Fire : White);
                    }
                }
                if (t>=1.5f && t<2.34f)
                {
                    var end = Vector2.Lerp(lip,mouth,S(1.5f,1.71f));
                    Stroke(Vector2.Lerp(lip,mouth,S(2.1f,2.34f)),end,feed,2);
                }
                if(t>1.7f && t<4.12f)
                {
                    for(int i=0;i<5;++i)
                    {
                        float u=Mathf.Repeat((t-1.7f)*1.1f+i*.2f,1);
                        back.Oval(R(mouth.x)+Wave(3,4,i),R(mouth.y+u*12),2,2,White,
                            R(150*(1-u)*S(1.7f,2.25f)*S(4.12f,3.27f)));
                    }
                }
                // The same flask empties, slides under the outlet, and returns
                // with the new liquid. The condenser and cradle stay in the map.
                if(t>3.03f && t<3.81f)
                {
                    float fall=Mathf.Repeat((t-3.03f)*2.6f,1);
                    int x=R(pipe.x), y=R(pipe.y-fall*fall*4);
                    front.Box(x-1,y,2,2,product);
                    front.Dot(x,y+1,White);
                }
                Flask(lip,neck,1-drain+S(3.18f,3.81f),t<2.5f ? feed : product);
                ArmTo(stillElbow,wrist);
                Shine(R(lip.x),R(lip.y),3.93f,brew ? GoldLight : Foam);
            }

            void SteepAt(Vector2 rim)
            {
                int color=source switch { "cold"=>Foam, "electric"=>Purple, "acid"=>Leaf, _=>Red };
                float dip = S(1.13f,2.15f)*S(3.83f,2.8f);
                float reach = S(.74f,1.52f)*S(4.66f,3.7f);
                ReachFixture(rim,.33f*reach+.6f*dip,reach);
                int water = R(rim.y);
                int cx = R(rim.x);
                if(t>1.18f && t<4.28f)
                {
                    int w=R(6*S(1.18f,1.68f)*S(4.28f,3.46f));
                    front.Box(cx-w,water,w*2,2,color);
                    front.Dot(cx-3,water+1,GoldLight);
                }
                // Clip the coat to the inside of the trough. Its front boards
                // and bands remain in front of the submerged part of the cloth.
                var collar = Vector2.Lerp(shoulder+new Vector2(6,4),rim+Vector2.up*(12-10*dip),reach);
                int x=R(collar.x), y=R(collar.y);
                for(int row=0;row<=10;row++)
                {
                    if(y-row<=water && reach>.7f) continue;
                    int half = row<2 ? 4 : row<5 ? 6 : 4;
                    int dye = t>2.18f || y-row<=water+1 && reach>.8f ? color : Wood;
                    front.Box(x-half,y-row,2*half+1,1,Ink);
                    front.Box(x-half+1,y-row,2*half-1,1,row==10 ? Straw : dye);
                    front.Dot(x,y-row,row<2 ? Ink : Bark);
                    if(row%3==0) front.Dot(x+1,y-row,GoldLight);
                }
                front.Line(x-2,y,x+2,y,Ink,2);
                if(t>=3 && t<4)
                {
                    for(int i=-1;i<=1;i+=2)
                    {
                        int bottom=y-10;
                        int drop=R(Mathf.Lerp(bottom,water,Mathf.Repeat(3*t+i*.2f,1)));
                        if(drop>water && drop<bottom)front.Dot(x+i*3,drop,color);
                    }
                }
                Grip(collar+Vector2.left*4);
                Burst(cx,water+1,1.81f,color,8,9);
                Shine(x,y,3.81f,GoldLight);
            }
        }
    }
}
