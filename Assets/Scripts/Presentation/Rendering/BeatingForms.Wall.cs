namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        const int Adobe=0xd7845c, Render=0xdd9565, Bleach=0xf9d39a, DryFace=0xb3614c,
            DustFace=0x934440, Pressed=0x753643, JointLight=0xf2b77d,
            CutFace=0xae6151, EdgeShade=0x5a2f41;

        // Original wall footprint, with the top running into the next
        // disclosed member. The broad return is an exposed bed of stone,
        // never a run of fronts (which reads as stairs from the south).
        internal void Ashlar(int mask,int v,bool grey)
        {
            Clear();
            bool north=(mask&1)!=0, east=(mask&2)!=0, south=(mask&4)!=0, west=(mask&8)!=0;
            int top=north?0:2,end=south?24:10;
            int l=west?0:1,r=east?16:15;
            Rect(0,top,16,end-top,Render);

            // A light coat remains on the sunward side. Pairs of scored
            // lines go across a full return, never following every tile.
            if(south || north)
            {
                Rect(1,top,2,end-top,JointLight);
                Rect(11,top,4,end-top,Adobe);
                if(south)
                {
                    int seam=6+v*4;
                    Row(l,seam,r-l,CutFace);
                    Row(l,seam+1,r-l-1,JointLight);
                    Row(l+1,seam+1,3,Bleach);
                    if(v==2)
                    {
                        Line(12,seam,8,seam-3,CutFace);
                        Line(12,seam-1,9,seam-3,JointLight);
                        Row(4,5,3,Adobe);Row(5,6,2,JointLight);
                        P(12,seam-2,CutFace);
                    }
                    if(v==0 || v==3)
                    {
                        int y=v==0?14:2;
                        Rect(4,y,1,6,Adobe);Rect(5,y+1,1,4,JointLight);
                        Row(8,y+1,3,JointLight);P(9,y+2,Adobe);
                    }
                }
                else
                {
                    Row(12,3,3,CutFace);
                    Row(11,4,3,JointLight);
                }
            }
            if(!north)
            {
                Row(0,2,16,Joint);
                Row(l,3,r-l,Bleach);
                if(v!=3)
                {
                    int a=4+v*3;
                    P(a,3,CutFace);P(a+1,3,Adobe);
                    Row(a,4,2,JointLight);
                }
            }

            if(!south)
            {
                // A rebate on the underside, the first large dressed
                // course, staggered smaller blocks below and a dark foot.
                Row(0,8,16,JointLight);Row(0,9,16,Adobe);
                Row(0,10,16,EdgeShade);Row(0,11,16,Pressed);
                Rect(0,12,16,4,DryFace);
                Row(0,16,16,EdgeShade);
                Row(0,17,16,Baked);Rect(0,18,16,3,DustFace);
                Row(0,21,16,Pressed);Row(0,22,16,Joint);
                Row(0,23,16,Joint);
                int joint=3+3*v;
                Row(joint-2,9,4,CutFace);
                if(!north || v==1)
                {
                    int j=joint+(v==3?-1:1);
                    Line(j,4,j,8,CutFace);
                    Line(j+1,5,j+1,8,JointLight);
                    P(j,9,Pressed);
                }
                Rect(joint,12,1,4,EdgeShade);
                Row(joint+1,12,3,Adobe);P(joint+1,13,Baked);
                if(v==1)
                {
                    Row(2,13,3,Adobe);Row(3,14,2,Baked);
                    Row(10,8,4,Bleach);P(10,9,JointLight);
                }
                if(v==2)
                {
                    // Save the last trace of glaze for a broken end.
                    // Isolated cistern posts keep the color of bare stone.
                    if(west!=east && !north)
                    {
                        int a=west ? 10:2;
                        Row(a,13,4,0x78464a);
                        Row(a+1,13,2,0x60716c);P(a,14,0xa88f6a);
                    }
                    else
                    {
                        Row(1,13,5,Baked);P(6,14,CutFace);
                    }
                    Row(4,7,3,Adobe);Row(6,6,2,CutFace);
                }
                int heel=v switch { 0=>12,1=>10,2=>5,_=>7 };
                Rect(heel,17,1,4,EdgeShade);P(heel+1,17,Render);
                if(v==3)
                {
                    P(13,15,EdgeShade);P(12,15,Baked);
                    Rect(heel+1,20,4,2,Pressed);Row(heel+2,18,2,DryFace);
                    Row(4,17,2,Render);
                }
                if(v!=0)Row(2+v*2,22,4,EdgeShade);
            }

            if(!west)
            {
                Rect(0,top,1,24-top,Joint);
                Rect(1,top+1,1,end-top-1,Bleach);
                if(!south)
                {
                    Rect(1,10,1,11,EdgeShade);Row(1,12,2,Baked);
                    Row(1,17,2,Adobe);
                }
            }
            if(!east)
            {
                Rect(15,top,1,24-top,Joint);
                Rect(14,top+1,1,end-top-1,Pressed);
                if(!south)Rect(14,10,1,12,EdgeShade);
                if(south && v!=0)Row(12,10+v*2,2,CutFace);
            }
            if(!north && !east && v==2) { P(13,3,CutFace);P(14,3,Joint); }
            if(!north && !west && v==3) { P(1,3,Joint);P(2,3,CutFace);P(3,4,Bleach); }

            if(!grey)return;
            for(int i=0;i<Pixels.Length;i++)
                Pixels[i]=Pixels[i] switch
                {
                    0 => 0, Joint=>0x2c2535, EdgeShade=>0x463643, Pressed=>0x554250,
                    DustFace=>0x625357, DryFace=>0x7b6761, CutFace=>0x766269,
                    Baked=>0x93796d, Adobe=>0x9b8677, Render=>0xada18a,
                    JointLight=>0xc7b89c, Bleach=>0xe9d3ae,
                    0xa88f6a=>0xbbad8c, _=>0x635361
                };
        }
    }
}
