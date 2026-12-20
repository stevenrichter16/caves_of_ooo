using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal int chopPose;
            private Vector2 chopEdge, chopHand, chopElbow;
            void PaintHandAxe(Vector2 hand, float angle)
            {
                Vector2 P(float x,float y=0)=>hand+Rotate(new Vector2(x,meleeNorth ? -y : y),angle);
                Stroke(P(-2.5f),P(7),Ink,3);
                Stroke(P(-2),P(6),Wood);
                Stroke(P(3),P(5),Tan);
                Stroke(P(6,1),P(7,1),Ink,4);
                Stroke(P(6,-1),P(8,-1),Ink,4);
                Stroke(P(4.5f,-3),P(9,-3),Ink,3);
                Stroke(P(6,1),P(7,1),Iron,2);
                Stroke(P(6,0),P(8,-1),Steel,2);
                Stroke(P(5,-2),P(9,-2),Steel);
                Stroke(P(4.5f,-3),P(9,-3),Silver);
                Stroke(P(8,-3),P(9,-3),White);
            }

        }
    }
}
