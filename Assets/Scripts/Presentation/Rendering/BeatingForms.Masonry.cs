using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        const int Joint=0x412639, CourseShadow=0x743744, Fired=0x9c4843, Baked=0xc86b4f,
            Ochre=0xe89b60, Cream=0xffd68c, Fleck=0xffe6ae, GlassBed=0x24545e,
            GlazeEdge=0x73b4ac, Celadon=0xa7d1b8;

        // The closed, load-bearing shaft always has a complete abacus.
        // A splayed calyx under the slab echoes the inlay in the floors.
        internal void Capital()
        {
            Clear();
            Rect(3,6,10,12,Joint);
            Rect(4,8,8,9,Fired);
            Rect(5,8,5,9,Ochre);
            Rect(6,9,1,8,Cream);
            Rect(7,8,1,9,Baked);
            Rect(9,8,1,9,CourseShadow);
            Rect(10,8,1,9,Baked);
            Plane(Joint,0,1,14,1,15,3,14,5,12,8,11,9,4,9,1,6);
            Rect(1,2,13,3,Baked);
            Row(1,2,11,Cream);Row(2,3,7,Ochre);
            P(10,2,Joint);P(11,3,Fired);
            Row(2,5,11,GlassBed);Row(4,6,8,GlassBed);
            Line(2,4,5,7,GlazeEdge);Line(12,5,10,7,GlazeEdge);
            Row(7,5,2,Celadon);P(7,6,GlazeEdge);
            Row(4,8,8,Ochre);Row(5,8,5,Cream);
            Row(4,15,8,Joint);Row(4,16,7,Ochre);
            Rect(2,17,12,3,Joint);Rect(1,19,14,3,Joint);
            Row(3,18,10,Fired);Row(3,18,5,Baked);
            Row(2,19,10,Ochre);Row(2,19,4,Cream);
            Row(2,20,11,CourseShadow);P(10,19,Joint);
        }

        // Cut off on a slant with a separate broken wedge. Nothing retains
        // head height or the horizontal beam which signals the solid cell.
        void Shaft(int v)
        {
            int cx=v==3?7:8;
            int y=v==0?9:v==3?11:8;
            int l=cx-4,r=cx+3;
            Plane(Joint,l,y+3,l+4,y,r,y+4,r,17,l,17);
            Rect(l+1,y+4,6,17-y-4,Fired);
            Rect(l+1,y+4,4,17-y-4,Baked);
            Rect(l+2,y+4,1,17-y-4,Ochre);
            Rect(r-1,y+4,1,17-y-4,CourseShadow);
            if(v==2)
            {
                Plane(Joint,l,y,l+2,y,r-1,y+6,l,y+6);
                Plane(Ochre,l+1,y+1,l+3,y+3,r-1,y+6,l+1,y+4);
                Line(l+1,y+1,l+4,y+4,Fleck);
                Line(l+2,y+4,r-1,y+6,Cream);
                P(l+1,y+3,Cream);
            }
            else
            {
                Plane(Ochre,l+1,y+3,cx,y+1,r-1,y+3,l+3,y+4);
                Line(l+1,y+3,cx,y+1,Cream);
                Row(l+2,y+4,4,CourseShadow);
                P(cx+1,y+2,Fleck);P(l+1,y+4,Ochre);
            }
            if(v==0)
            {
                Line(r-1,12,cx-1,15,Joint);
                Row(l+1,15,3,GlassBed);P(cx-2,15,GlazeEdge);
            }
            Rect(cx-5,16,10,4,Joint);
            Row(cx-4,17,8,Fired);Row(cx-4,17,4,Ochre);
            Rect(cx-6,19,12,3,Joint);
            Row(cx-5,19,10,Ochre);Row(cx-5,20,10,CourseShadow);
            Row(cx-5,19,4,Cream);P(cx+2,19,Joint);
            if(v==2)Chip(1,20,4,0);
            if(v==0)Chip(10,19,5,1);
            if(v==3)
            {
                Chip(10,17,5,1);
                Chip(11,21,4,0);
            }
        }

        void Toppled(bool west)
        {
            Plane(Joint,1,14,3,10,5,10,14,16,14,18,12,21,9,21,1,16);
            Plane(Fired,2,15,4,11,13,17,11,20,9,20);
            Line(4,11,12,16,Ochre);Line(5,12,11,16,Cream);
            Line(2,14,10,19,CourseShadow);
            Line(3,13,10,17,Baked);
            Line(3,13,5,14,Ochre);
            Line(10,14,7,19,Joint);Line(11,15,8,19,GlassBed);
            Line(11,15,10,17,GlazeEdge);
            Row(10,18,3,Baked);Row(9,19,2,Ochre);
            P(3,12,Fleck);
            Chip(1,21,6,1);
            if(west)TurnStone();
        }

        void TurnStone()
        {
            for(int y=0;y<height;y++)Array.Reverse(Pixels,y*width,width);
        }

        // An abacus half-buried in its own fragments.
        void Cornice(bool east)
        {
            Plane(Joint,1,16,3,12,8,15,10,11,12,12,13,17,12,19,8,20,2,18);
            Plane(Fired,2,16,4,13,8,16,10,12,12,16,10,19,4,17);
            Line(4,13,8,16,Cream);
            Line(2,16,7,19,Baked);
            Line(3,15,7,17,Ochre);
            Line(8,17,10,12,Ochre);
            Row(9,15,4,GlassBed);Row(10,15,2,GlazeEdge);
            Line(8,17,13,17,Joint);Row(9,18,3,Baked);
            Row(5,18,3,GlassBed);
            P(2,15,Fleck);P(8,19,CourseShadow);
            Row(4,20,6,CourseShadow);Row(6,21,4,Fired);
            Row(6,20,4,Baked);Row(3,19,4,Baked);
            Chip(10,21,5,0);
            P(1,20,Ochre);P(1,21,CourseShadow);
            if(east)TurnStone();
        }

        internal void Fragment(int v)
        {
            Clear();
            switch(v)
            {
                case 0: case 2: Shaft(v);break;
                case 4: Shaft(3);break;
                case 1: case 5: Toppled(v==5);break;
                case 3: case 7: Cornice(v==3);break;
                default:
                    Shaft(2);TurnStone();
                    Chip(1,17,6,0);break;
            }
        }

        // The exposed break is the lightest pixel, the bottom edge the
        // darkest. Never stack these like a cairn or light them like salt.
        void Chip(int x,int y,int w,int side)
        {
            Row(x+1,y,w-1,CourseShadow);
            Row(x,y-1,w,Joint);
            Row(x+1,y-2,w-2,Fired);
            if(w<5)
            {
                Row(x+1,y-2,w-2,Ochre);P(x+1,y-1,Baked);
                return;
            }
            Row(x+1,y-1,w-3,Baked);
            Row(x+1,y-2,w-3,Ochre);
            int k=side==0?x+1:x+w-4;
            Row(k,y-3,3,Baked);
            Row(k,y-3,2,Cream);
            P(k+2,y-2,CourseShadow);
        }

        internal void Spalls(int v)
        {
            Clear();
            switch(v)
            {
                case 0:
                    Chip(9,17,5,0);Chip(3,20,7,0);
                    Chip(0,21,4,0);Chip(11,21,4,1);
                    P(2,15,Ochre);P(2,16,Fired);
                    break;
                case 1:
                    Chip(1,18,6,1);Chip(12,18,4,0);
                    Chip(6,21,7,1);
                    P(8,14,Ochre);P(8,15,Baked);
                    Row(2,21,2,Fired);break;
                case 2:
                    Chip(1,21,5,0);Chip(8,19,7,1);
                    Chip(6,21,4,0);
                    P(4,14,Ochre);Row(3,15,2,CourseShadow);break;
                default:
                    Chip(3,18,7,0);Chip(0,20,4,0);
                    Chip(7,21,6,0);Chip(12,16,4,1);
                    P(2,13,Fired);P(2,12,Ochre);break;
            }
        }
    }
}
