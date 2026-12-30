namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // A disclosed village door. Align the threshold with the saved
        // aperture, including when only one wall is still standing.
        internal void Shutter(bool across,bool shut)
        {
            Clear();
            if(across)
            {
                // Foot traffic runs west to east. The ground continues
                // through the centre. Fold the leaf back to the north.
                Rect(5,0,6,3,Joint);Row(6,1,4,Ochre);
                if(shut)
                {
                    Rect(5,21,6,3,Joint);Row(6,22,4,Cream);
                    Rect(5,3,6,18,Joint);
                    Rect(6,3,4,18,Fired);
                    Rect(6,3,2,18,Ochre);Rect(8,4,1,17,CourseShadow);
                    Row(6,7,4,CourseShadow);Row(6,15,4,CourseShadow);
                    Rect(5,4,6,2,GlassBed);Row(6,4,3,GlazeEdge);
                    Rect(5,17,6,2,GlassBed);Row(6,17,2,GlazeEdge);
                    Rect(8,10,4,4,Joint);Row(9,11,2,Cream);P(9,12,Baked);
                }
                else
                {
                    // Project the end of the door into the upper corner.
                    // A separate bright peg at the foot looks collectible.
                    Plane(Joint,1,5,7,1,12,2,11,7,3,11,1,10);
                    Plane(CourseShadow,2,6,8,2,10,3,10,6,3,10);
                    Line(2,6,8,2,Ochre);Line(2,7,9,3,Baked);
                    Line(3,9,10,5,Fired);
                    Rect(8,2,2,5,GlassBed);P(8,2,GlazeEdge);P(9,3,GlazeEdge);
                    P(3,7,Cream);P(3,8,Ochre);
                    Row(5,23,6,CutFace);Row(6,22,2,Adobe);
                }
                return;
            }
            // Broad front view. Never draw a headpiece across a clear
            // aperture. Keep the sill low enough for a whole moving foot.
            Row(0,21,16,CutFace);Row(0,22,16,JointLight);
            Rect(0,3,2,19,Joint);Rect(14,3,2,19,Joint);
            Rect(1,4,1,16,Ochre);Rect(14,4,1,16,Baked);
            if(shut)
            {
                Rect(2,2,12,20,Joint);Rect(3,3,10,18,Fired);
                for(int i=3;i<13;i+=3)
                {
                    Rect(i,3,1,18,CourseShadow);
                    Rect(i+1,3,1,17,Baked);
                    P(i,3,Ochre);
                }
                for(int y=5;y<=16;y+=11)
                {
                    Rect(2,y,12,3,Joint);Row(3,y,10,GlassBed);
                    Row(4,y+1,6,GlazeEdge);P(12,y+1,Ochre);
                }
                Rect(10,9,4,5,Joint);Row(11,10,2,Cream);
                P(12,11,Ochre);Row(11,12,2,Baked);
            }
            else
            {
                Rect(1,3,4,18,Joint);Rect(2,4,2,16,Baked);
                Rect(2,4,1,13,Ochre);
                Row(1,5,4,GlassBed);Row(2,6,2,GlazeEdge);
                Row(1,16,4,GlassBed);Row(2,17,2,GlazeEdge);
                P(4,12,Cream);P(13,12,CutFace);
            }
        }
    }
}
