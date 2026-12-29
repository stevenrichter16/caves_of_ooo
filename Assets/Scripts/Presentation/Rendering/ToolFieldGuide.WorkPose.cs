using UnityEngine;
using Arm = CavesOfOoo.Rendering.PeatWorksFigures.WorkBody.Arm;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            const float ArmBone = 5f, WorkingReach = 8.4f;
            internal bool detailed;
            Arm? leading, supporting;
            internal bool HasWorkPose => leading.HasValue || supporting.HasValue;
            internal float RestAngle => gesture == Core.ToolGesture.SleepOnRoll ? lean : 0;

            internal void BeginPose(bool peat)
            {
                detailed = peat;
                leading = supporting = null;
                supportHand = null;
                armDrawn = false;
                lean = 0;
            }

            internal Sprite WorkFrame(PeatWorksFigures.WorkBody body, int step = 0)
            {
                int drop = R(Mathf.Clamp01(crouch)*2);
                int chest = Mathf.Clamp(R((RestAngle-lean)*.2f),-2,2);
                return body.Paint(detailed,chest,drop,step,leading,supporting);
            }

            // Store both arms relative to the soles. Only the bedroll turns
            // the whole figure. All other leans are drawn into the coat.
            void SleeveAt(Vector2 root, Vector2 bend, Vector2 hand, bool near)
            {
                var foot = new Vector2(actorX,actorY);
                Vector2 Local(Vector2 point) => Rotate(point-foot,-RestAngle);
                var arm = new Arm(Local(root),Local(bend),Local(hand));
                if (near)
                {
                    leading = arm;
                    workWrist = hand;
                    workElbow = bend;
                    armDrawn = true;
                }
                else supporting = arm;
            }

            // Slide the socket within the coat when the grip comes close.
            // Keep the elbow on the same side as the wrist crosses chest
            // height. Both segments stay five pixels long at every angle.
            void RollShoulder(Vector2 hand)
            {
                if (RestAngle != 0) return;
                var span = hand-shoulder;
                float room = Mathf.Sqrt(Mathf.Max(0,WorkingReach*WorkingReach-span.y*span.y));
                shoulder.x -= Mathf.Clamp(Mathf.Min(5f,room)-span.x,0,2.5f);
            }

            static Vector2 WorkBend(Vector2 joint, Vector2 hand)
            {
                var span = hand-joint;
                var normal = span.sqrMagnitude < .0001f ? Vector2.down : new Vector2(span.y,-span.x).normalized;
                float bend = Mathf.Sqrt(Mathf.Max(0,ArmBone*ArmBone-span.sqrMagnitude*.25f));
                return joint+span*.5f+normal*bend;
            }

            // A short cuff, then the thumb and two fingers curling over the
            // handle. The rest of the palm stays behind it with the sleeve.
            void Fingers(Vector2 hand, bool near)
            {
                var arm = (near ? leading : supporting).Value;
                var axis = Rotate(arm.Hand-arm.Elbow,RestAngle).normalized;
                int x = R(hand.x), y = R(hand.y);
                int u = R(axis.x), v = R(axis.y);
                int dx = R(2*axis.x), dy = R(2*axis.y);
                void Dot(int i,int j,char symbol)
                {
                    var c = PeatWorksFigures.WorkBody.TravelerColor(detailed,symbol);
                    front.Dot(x+i,y+j,(c.r<<16)|(c.g<<8)|c.b);
                }
                if (detailed)
                {
                    Dot(1,0,'#'); Dot(-1,0,'#');
                    Dot(0,-1,'#'); Dot(0,1,'#');
                    Dot(u,v,'b');
                    Dot(u-v,u+v,'#');
                    Dot(-u-v,u-v,'#');
                }
                else Dot(u,v,'b');
                Dot(-dx,-dy,near ? 'g' : 'e');
                Dot(-u,-v,near ? 'y' : 'g');
                Dot(0,0,near ? (detailed ? 'e' : 'f') : 'b');
                Dot(-v,u,near ? 'f' : 'g');
            }

            void ArmTo(Vector2 elbow, Vector2 hand)
            {
                SleeveAt(shoulder,elbow,hand,true);
                Fingers(hand,true);
            }
        }
    }
}
