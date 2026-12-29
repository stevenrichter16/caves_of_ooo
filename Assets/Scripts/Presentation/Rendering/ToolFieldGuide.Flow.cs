using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal Vector2 intake, mount;
            internal const float FlowContact = 2.14f;
            int LiquidColor => source switch
            {
                "brine" => 0x76c2c7,
                "bog-mire" or "mire" => 0x98a447,
                "acid" => 0xb7dc39,
                "oil" => 0x8971ae,
                "blood" => Red,
                _ => Water
            };

            // Turn the flask around its lip. The shoulder, belly and fill
            // line stay in the local frame of the bottle while it rolls.
            void Flask(Vector2 mouth, Vector2 neck, float fill, int? contents = null)
            {
                bool small = tool == Tool.TonicFlask, clay = tool == Tool.ClayFlask;
                var side = new Vector2(neck.y, -neck.x);
                int rim = small ? Purple : clay ? Tan : Silver;
                bool atStill = tool is Tool.AlchemyStill or Tool.CampStill;
                int width = small || atStill ? 3 : 4, height = small || atStill ? 8 : 10;
                var basePoint = mouth - neck * height;
                Stroke(mouth, basePoint, Ink, 4);
                Stroke(mouth, basePoint, rim, 2);
                Stroke(mouth - side*2, mouth + side*2, Ink, 3);
                Stroke(mouth - side*2, mouth + side*2, rim);
                for (int i = 3; i <= height; i++)
                {
                    int w = i == 3 || i == height ? width - 1 : width;
                    var p = mouth - neck*i;
                    Stroke(p - side*w, p + side*w, Ink, 2);
                }
                int waterline = height - R(fill*(height-4));
                for (int i = 4; i < height; i++)
                {
                    var p = mouth - neck*i;
                    var edge = side*(width-1);
                    Stroke(p-edge, p+edge, rim, 2);
                    int color = i < waterline ? (clay ? Umber : Iron) : i == waterline ? White : (contents ?? LiquidColor);
                    Stroke(p-edge+side, p+edge-side, color, 2);
                }
                var shoulderPoint = mouth - neck*4;
                Stroke(shoulderPoint-side, shoulderPoint+side*(width-1), clay ? Straw : White);
                if (!atStill) Grip(mouth - neck*(height-3) + new Vector2(-width+1,-1));
            }

            // Water travels from the moving spout to the destination. The
            // leading edge and last drops have separate flight times.
            void Stream(Vector2 lip, Vector2 ground, float stop, float pulse)
            {
                const float flight = .32f;
                float first = Mathf.Clamp01((t - FlowContact + flight) / flight);
                float last = Mathf.Clamp01((t - stop) / flight);
                if (first <= last) return;
                var previous = lip;
                for (int i = 0; i <= 10; i++)
                {
                    float u = Mathf.Lerp(last, first, i*.1f);
                    var drop = new Vector2(Mathf.Lerp(lip.x,ground.x,u),
                        Mathf.Lerp(lip.y,ground.y,u*u) + 1.8f*u*(1-u));
                    if (i > 0) Stroke(previous,drop,LiquidColor,pulse > .6f ? 3 : 2);
                    if ((i + R(t*19)) % 4 == 0) front.Dot(R(drop.x),R(drop.y),White);
                    previous = drop;
                }
                if (t < FlowContact) return;
                float wave = Mathf.Repeat((t-FlowContact)*2.4f,1);
                Ripple(R(ground.x),R(ground.y),wave,5);
                for (int sign=-1;sign<=1;sign+=2)
                    front.Dot(R(ground.x+sign*5*wave),R(ground.y+9*wave*(1-wave)),Foam);
            }

            void PourAt(Vector2 ground)
            {
                float reach = S(.94f,1.81f)*S(4.32f,3.2f);
                float tip = S(1.31f,2.12f)*S(3.75f,3.05f);
                ReachFixture(ground,reach,S(.8f,1.75f)*S(4.38f,3.4f));
                var lip = Vector2.Lerp(shoulder+new Vector2(5,-1), ground+new Vector2(-1,10),reach);
                var neck = Rotate(Vector2.up,-110*tip);
                var axis = new Vector2(neck.y,-neck.x);
                var rim = lip-axis*4;
                var bowl = rim-neck*3;
                int x = R(bowl.x), y = R(bowl.y);
                front.Oval(x,y,5,4,Ink);
                front.Oval(x,y,4,3,Steel);
                Stroke(rim-axis*4,lip,Ink,4);
                Stroke(rim-axis*4,lip,Silver,2);
                Stroke(rim-axis*3,lip,t<3.1f ? LiquidColor : Iron);
                Grip(bowl+new Vector2(-3,-1));
                Stream(lip,ground,3.04f,.3f);
            }

            void Hose(Vector2 a,Vector2 b)
            {
                back.Line(R(a.x),R(a.y),R(b.x),R(b.y),Ink,4);
                back.Line(R(a.x),R(a.y),R(b.x),R(b.y),Steel,2);
            }

            void PumpAt(Vector2 outlet)
            {
                float set = S(.72f,1.33f)*S(4.65f,3.99f);
                float pulse = t < 1.34f || t >= 3.56f ? 0 : .5f-.5f*Mathf.Cos((t-1.34f)*Mathf.PI*2/.74f);
                bool installed = tool == Tool.CampPumpIntake;
                // Align the barrel with the socket before the first stroke.
                // On the bank the intake already supplies the bottom eight
                // pixels. Nest the pump in it without raising the player's feet.
                var site = installed ? mount-Vector2.up*FlatPixelFallbackCatalog.IntakeHeight
                                     : Feet+Vector2.right*11;
                var stand = Vector2.Lerp(Feet,site-Vector2.right*11,set);
                var foot = stand + new Vector2(11,2*(1-set));
                var socket = foot+Vector2.up*(installed ? set*FlatPixelFallbackCatalog.IntakeHeight : 0);
                crouch = set*(.36f+.60f*pulse);
                lean = -6*crouch;
                actorX = R(stand.x);
                actorY = R(stand.y);
                shoulder = new Vector2(actorX,actorY)+Rotate(new Vector2(2,12-2*crouch),lean);
                var bend = installed ? socket + Vector2.down*3 : foot + new Vector2(-7,2);
                var end = Vector2.Lerp(bend,intake,set);
                Hose(socket+Vector2.up*2,bend);
                Hose(bend,end);
                back.Oval(R(end.x),R(end.y),2,2,Ink);
                back.Oval(R(end.x),R(end.y),1,1,LiquidColor);
                if (set>.95f) Ripple(R(intake.x),R(intake.y),Mathf.Repeat(t*1.35f,1),4);

                int x=R(foot.x), y=R(foot.y), baseY=R(socket.y);
                front.Box(x-4,baseY,9,y+13-baseY,Ink);
                front.Box(x-3,baseY+1,7,y+11-baseY,Wood);
                for(int row=y+11; row>baseY; row-=5) front.Box(x-3,row,7,1,Tan);
                front.Line(x-2,baseY+1,x-2,y+9,Straw);
                // Carry the plunger down. Extend it once on the ground,
                // then compress the piston under the hand on each stroke.
                var handle = foot+Vector2.up*(12+5*set*(1-pulse));
                Stroke(foot+Vector2.up*12,handle,Ink,4);
                Stroke(foot+Vector2.up*12,handle,Silver,2);
                Stroke(handle-Vector2.right*5,handle+Vector2.right*4,Ink,4);
                Stroke(handle-Vector2.right*5,handle+Vector2.right*4,Tan,2);
                supportHand = foot+new Vector2(-4,installed ? 7+2*set : 7);
                Grip(handle-Vector2.right*4);
                var valve = foot + new Vector2(4,9);
                var spout = Vector2.Lerp(valve, outlet+Vector2.up*7, set);
                var elbow = spout+Vector2.up*3;
                if (installed && Mathf.Abs(outlet.x-foot.x)<6)
                {
                    // Route the line around the pump body for a north/south outlet.
                    var corner = new Vector2(foot.x+7,elbow.y);
                    Stroke(valve,corner,Ink,4);
                    Stroke(valve,corner,Steel,2);
                    valve = corner;
                }
                Stroke(valve,elbow,Ink,4);
                Stroke(elbow,spout,Ink,4);
                Stroke(valve,elbow,Steel,2);
                Stroke(elbow,spout,Silver,2);
                Stream(spout,outlet,3.54f,pulse);
            }
        }
    }
}
