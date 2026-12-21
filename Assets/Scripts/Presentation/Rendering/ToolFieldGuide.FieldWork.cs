using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal ToolGesture gesture;
            internal Vector2 guard;
            internal const float LatchTime = 2.18f;
            internal Vector2 workElbow, workWrist;
            internal bool armDrawn;
            Vector2? supportHand;

            // Start at the grip. Move the stance under it instead of scaling
            // either bone. Keep the wrist outside the shoulder on a vertical
            // reach, where changing the bend sign would flip the elbow.
            void WorkGrip(Vector2 hand)
            {
                var span = hand - shoulder;
                float y = Mathf.Clamp(span.y,-6.5f,6.5f);
                float x = Mathf.Clamp(span.x,2.5f,Mathf.Sqrt(WorkingReach*WorkingReach-y*y));
                var step = Vector2Int.RoundToInt(span-new Vector2(x,y));
                actorX += step.x;
                actorY += step.y;
                shoulder += (Vector2)step;
                workWrist = hand;
                workElbow = FireElbow(shoulder,hand);
                armDrawn = true;
                if (supportHand.HasValue)
                {
                    var other = shoulder + Rotate(new Vector2(-2,1),lean);
                    var reach = supportHand.Value-other;
                    reach.x = Mathf.Max(1.5f,reach.x);
                    var palm = other+Vector2.ClampMagnitude(reach,WorkingReach);
                    DrawSleeve(back,other,FireElbow(other,palm),palm,false);
                    Gauntlet(front,palm,0,false,false);
                }
                ArmTo(workElbow,hand);
            }

            // A trajectory through the selected world point. Whole-pixel
            // foot placement and the continuous wrist path share one phase.
            Vector2 Present(Vector2 end, float u, float arc=2, float dip=.5f)
            {
                var rest = Feet+new Vector2(7,9);
                float curve = 4*u*(1-u);
                lean = -7*u;
                crouch = dip*u;
                strike = u>.72f;
                var local = Rotate(new Vector2(2,12-2*crouch),lean);
                var hand = Vector2.Lerp(rest,end,u)+Vector2.up*(arc*curve);
                var span = end-Feet-local;
                float y = Mathf.Clamp(span.y,-5,4);
                var step = span - new Vector2(Mathf.Clamp(span.x,3,6),y);
                actorX = R(Feet.x+u*step.x);
                actorY = R(Feet.y+u*step.y);
                shoulder = new Vector2(actorX,actorY)+local;
                return hand;
            }

            void FieldAction(Vector2 point)
            {
                switch (gesture)
                {
                    case ToolGesture.SetCampFixture: case ToolGesture.LayHush: case ToolGesture.LayTrap:
                        SetFieldKit(point); break;
                    case ToolGesture.CookMeal: Roast(point); break;
                    case ToolGesture.SaltMeat: SaltMeat(); break;
                    case ToolGesture.DirectHeat: case ToolGesture.Discharge: AimAt(point); break;
                    case ToolGesture.PlaceLantern: case ToolGesture.CrackQuartz: SetLight(point); break;
                    case ToolGesture.SleepOnRoll: SettleOnMat(); break;
                    case ToolGesture.StoreInBox: case ToolGesture.StoreInChest: case ToolGesture.AssignGuard:
                        StoreAt(point); break;
                    case ToolGesture.SwingDoor: case ToolGesture.SpikeDoor: case ToolGesture.WedgeDoor:
                        DoorAt(point); break;
                    case ToolGesture.FitSled: Runners(point); break;
                    case ToolGesture.SoundFloor: case ToolGesture.MarkTrail: SurveyAt(point); break;
                    case ToolGesture.PushCloud: case ToolGesture.FanCloud: WindAt(point); break;
                    case ToolGesture.LoadTrap: case ToolGesture.ChargeRod: LoadMechanism(); break;
                    case ToolGesture.GroundCharge: case ToolGesture.BraceWall: case ToolGesture.PlantBoots:
                        BraceAt(point); break;
                }
            }

            // One hand supports the board. The other scatters pale crystals
            // across the strips, then presses them in before lowering the board.
            void SaltMeat()
            {
                float lift = S(.6f, 1.4f) * S(4.6f, 3.8f);
                float sprinkle = S(1.4f, 2.6f), press = S(2.6f, 3.1f);
                var board = Feet + new Vector2(6 + 3 * lift, 4 + 3 * lift);
                var pinch = board + new Vector2(-3 + 6 * (sprinkle - S(3.1f, 3.8f)), 10 - 7 * press);
                var hand = Present(pinch, lift, 1, .45f);
                supportHand = board + new Vector2(-2, -1);
                int x = R(board.x), y = R(board.y);
                front.Box(x - 6, y - 1, 13, 3, Ink);
                front.Box(x - 5, y, 11, 1, Tan);
                front.Box(x - 4, y + 1, 9, 3, Bark);
                front.Box(x - 3, y + 2, 7, 1, t < 3 ? Red : Wood);
                for (int i = 0; i < 7; i++)
                {
                    float age = t - (1.4f + i * .17f);
                    if (age < 0) continue;
                    float fall = Mathf.Clamp01(age / .38f);
                    int h = R(5 * (1 - fall * fall));
                    front.Dot(x - 3 + i, y + 3 + h - i % 2, i % 2 == 0 ? White : Silver);
                }
                WorkGrip(hand);
            }

            void SetFieldKit(Vector2 site)
            {
                float lower = S(.76f,FixtureContact);
                bool low = tool is Tool.HushStrip or Tool.SpringTrap or Tool.CampBedroll;
                bool tall = tool is Tool.HingedTimberDoor or Tool.TimberWallPanel or Tool.CampAwning or Tool.CampGuard;
                float hold = S(4.45f,low ? 3.22f : 2.78f);
                var rim = Vector2.Lerp(FixtureCarry,site,lower);
                rim.y += (tall ? 5 : 3)*4*lower*(1-lower);
                // Move the submitted fixture itself. The fingers stay on its
                // leading rail until the weight has settled on the ground.
                fixtureOffset = rim-site;
                var grip = rim + new Vector2(-3,tall ? -1 : 1);
                float fasten = Bump(2.44f,2.75f,3.1f);
                if (tool == Tool.HushStrip) grip.x += S(2.42f,3.16f)*6;
                if (tool == Tool.SpringTrap) grip.y += 3*fasten;
                var hand = Present(grip,hold,1,low ? .94f : .42f);
                if (lower < 1) supportHand = hand+new Vector2(3,-2);
                if (tool == Tool.SpringTrap)
                {
                    Stroke(hand,hand+Vector2.right*4,Steel,2);
                    front.Dot(R(hand.x)+4,R(hand.y),GoldLight);
                }
                if (tall && t>2.4f)
                {
                    var peg = site+new Vector2(-3,-3);
                    Stroke(peg,peg+Vector2.up*3,Bark,2);
                    Stroke(peg+Vector2.up*3,peg+Vector2.up*3+Vector2.right*2,Tan);
                    hand.y += 2*fasten;
                }
                WorkGrip(hand);
                Burst(R(site.x),R(site.y)-(tall?9:2),FixtureContact,low ? Straw : Tan,5,6);
            }

            void Roast(Vector2 fire)
            {
                float cook = S(.85f,1.88f)*S(4.63f,3.3f);
                var hand = Present(fire+new Vector2(-8,4),cook,3,.35f);
                var axis = Rotate(Vector2.right,Mathf.Lerp(28,0,cook));
                var food = hand+axis*8;
                var end = hand+axis*15;
                Stroke(hand,end,Bark,3);
                Stroke(hand,end,Straw);
                int x=R(food.x),y=R(food.y)+Wave(1,8);
                if (source != null && (source.Contains("Perch") || source.Contains("Fish")))
                    Fish(front,x,y,t>=2.59f);
                else
                {
                    front.Oval(x,y,5,3,Ink);
                    front.Oval(x,y,4,2,t<2.59f ? Red : Wood);
                    front.Line(x-2,y+1,x+2,y+1,t<2.59f ? Tan : Gold);
                }
                WorkGrip(hand);
                if (t>1.85f && t<3.5f)
                    for (int i=0;i<4;i++)
                    {
                        float f=Mathf.Repeat((t-1.85f)*1.5f+i*.23f,1);
                        front.Box(x+i*2-4+Wave(1,9,i),y+3+R(f*9),2,2,Silver,R(170*(1-f)));
                    }
            }

            void SetLight(Vector2 at)
            {
                bool crack = tool==Tool.GlowQuartz;
                float set = S(.96f,FixtureContact);
                float hold = S(4.3f,2.68f);
                var tip = Vector2.Lerp(FixtureCarry,at,set);
                tip.y += (crack ? 6 : 2)*4*set*(1-set);
                fixtureOffset = tip-at;
                var hand = Present(tip+new Vector2(-2,crack ? 2 : 4),hold,1,.92f);
                if (!crack && t<FixtureContact)
                {
                    int x=R(tip.x), y=R(tip.y);
                    front.Oval(x,y,6,5,Light,65);
                    front.Box(x-3,y-2,7,6,Bark);
                    front.Box(x-2,y,5,3,Leaf);
                    front.Line(x-3,y+3,x+3,y+3,GoldLight);
                    front.Dot(x,y+2,White);
                }
                WorkGrip(hand);
                if (crack) Burst(R(at.x),R(at.y),FixtureContact,Foam,7,10);
                else Ripple(R(at.x),R(at.y),(t-FixtureContact)*1.6f,9);
            }

            void SettleOnMat()
            {
                float sink = S(.8f,1.56f)*S(4.79f,4.03f);
                float roll = S(1.16f,2.14f)*S(4.39f,3.36f);
                // The floor occupant hides the mat. Unroll it beneath the
                // original body and slide the feet back as the head lowers.
                int edge=R(10*sink);
                if (edge>0)
                {
                    back.Box(76-edge,44,edge*2,5,Bark);
                    back.Box(77-edge,45,edge*2-2,3,Wood);
                    back.Line(76-edge,47,75+edge,47,Straw);
                    back.Oval(75+edge,47,2,3,Tan);
                }
                Stand(76-R(8*roll),44+R(6*roll),sink);
                lean = -12*sink-74*roll;
                shoulder = new Vector2(actorX,actorY)+Rotate(new Vector2(2,12-2*sink),lean);
                var palm = shoulder+new Vector2(5-roll,-4+2*sink);
                WorkGrip(palm);
                for (int i=0;i<2;i++)
                {
                    float u = t-1.92f-.64f*i;
                    if (u<0 || u>1) continue;
                    int x=84+R(4*u),y=55+R(6*u);
                    front.Line(x,y,x+3,y,Foam);
                    front.Line(x+3,y,x,y-3,Foam);
                    front.Line(x,y-3,x+3,y-3,Foam);
                }
            }
        }
    }
}
