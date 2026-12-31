using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    // Rejected constructions stay here rather than in the runtime.
    internal sealed partial class BeatingForms
    {
        const int S=0x30243a;

        void Tent(int i)
        {
            void Stay(int top,int baseX,int bottom,int lash)
            {
                Rect(baseX-1,top,3,bottom-top+1,S);
                Row(baseX-2,top+1,5,S);
                Line(baseX,top+6,lash,bottom-2,S);
                Rect(lash-1,bottom-4,3,4,S);
            }
            switch (i)
            {
                case 0: // two-post hanging curve
                    Stay(15,8,51,2); Stay(15,39,51,45);
                    Plane(S,8,18,18,21,28,21,39,18,39,32,32,35,19,36,8,33);
                    Rect(11,31,2,8,S); Rect(35,31,2,8,S);
                    break;
                case 1: // ridge pole with side entrance
                    Stay(9,18,50,1); Rect(40,25,2,26,S);
                    Plane(S,3,29,18,13,43,27,40,31,37,30,41,44,36,42,24,29,15,30,11,47,3,44,7,31);
                    break;
                case 2: // repaired sheet caught by one corner
                    Stay(16,7,52,1); Stay(10,37,49,43);
                    Plane(S,7,20,15,22,26,21,37,14,42,16,47,13,43,20,46,21,41,23,41,25,37,23,35,29,26,36,16,37,7,33);
                    Rect(10,31,1,10,S); Rect(13,34,2,4,S); Rect(29,29,1,9,S);
                    break;
                case 3: // one long slope
                    Stay(9,10,52,1);
                    Plane(S,10,14,25,27,46,41,42,47,31,39,23,36,10,32);
                    Rect(42,34,3,17,S);
                    break;
                case 4: // side walls folded up on spreaders
                    Stay(16,7,52,1);Stay(16,40,52,46);
                    Plane(S,6,18,39,18,44,30,36,33,40,45,34,42,31,32,15,32,11,45,6,48,9,31,2,29);
                    Rect(20,31,1,4,S); Rect(25,31,2,4,S);
                    break;
                default: // a small v cut high into the split
                    Stay(11,12,51,1); Stay(20,41,51,46);
                    Plane(S,12,15,41,22,41,39,30,36,25,26,18,36,10,32,5,36,7,28,1,25,7,22);
                    break;
            }
        }

        void Shards(int i)
        {
            switch(i)
            {
                case 0: Plane(S,3,21,3,7,8,2,12,5,12,21); break;
                case 1: Plane(S,2,21,0,9,3,7,6,12,7,4,11,1,12,16,15,11,15,18,10,22); break;
                case 2: Plane(S,0,20,3,14,9,13,12,9,15,9,15,18,9,21); break;
                case 3: Plane(S,0,18,6,11,8,5,14,4,10,11,7,13,7,18,12,15,15,16,13,21,2,21); break;
                case 4: Plane(S,0,20,0,11,2,8,4,14,5,4,8,1,9,3,9,16,11,7,13,5,14,6,15,21); break;
                default: Plane(S,1,20,0,16,6,13,4,11,3,8,4,5,10,4,13,8,10,15,15,20,10,22); break;
            }
        }

        void Bluffs(int i)
        {
            switch(i)
            {
                case 0: Plane(S,0,17,3,10,8,6,12,7,15,14,15,19,9,22,2,21); break;
                case 1: Plane(S,0,20,1,14,9,8,15,5,13,13,10,15,14,18,12,21,3,21); break;
                case 2: Plane(S,0,20,0,15,5,7,6,14,10,4,14,2,14,13,11,20,4,22); break;
                case 3: Plane(S,0,16,3,13,6,6,14,6,15,9,10,14,11,19,14,20,4,22,1,21); break;
                case 4: Plane(S,0,19,3,17,2,14,0,14,4,9,15,8,13,12,8,15,11,18,14,18,15,21,4,22); break;
                default: Plane(S,0,15,4,13,6,8,8,6,8,14,15,9,15,17,12,21,1,21); break;
            }
        }

        void Fronds(int i)
        {
            void Leaf(int x,int y,int k)
            {
                Plane(S,6,21,x+k,y+1,x,y,x-1,y+4,8,21);
                Line(8,21,x,y-2,S);
            }
            Row(4,21,7,S);
            switch(i)
            {
                case 0: Leaf(1,10,1);Leaf(7,6,1);Leaf(13,9,1);break;
                case 1: Leaf(7,11,1);Leaf(13,13,2);Leaf(4,7,3);Leaf(1,12,2);Leaf(0,17,2);break;
                case 2: Leaf(1,13,2);Leaf(6,14,1);Leaf(12,14,2);Leaf(15,17,1); break;
                case 3: Leaf(0,8,4);Leaf(9,5,2);Leaf(13,8,2);Leaf(4,6,1);Leaf(9,15,1);break;
                case 4: Leaf(0,15,3);Leaf(0,11,1);Leaf(3,17,1);Leaf(10,14,1);Leaf(14,19,2);break;
                default:
                    Line(6,21,5,6,S);Line(6,16,11,10,S);Line(5,11,2,8,S);
                    Rect(1,5,4,5,S);Rect(9,6,5,5,S);Leaf(1,14,1);Leaf(9,17,1);break;
            }
        }

        void Ruins(int i)
        {
            Row(1,21,14,S); Rect(2,18,12,3,S);
            switch(i)
            {
                case 0: Rect(4,7,8,13,S);Rect(2,4,12,4,S);break;
                case 1: Plane(S,3,19,4,4,9,10,11,6,11,18);break;
                case 2: Plane(S,4,18,5,9,3,6,2,1,9,6,13,4,12,9,10,12,11,18);break;
                case 3: Plane(S,2,19,1,11,6,12,10,5,15,2,14,12,10,18);break;
                case 4: Rect(3,9,3,11,S);Rect(9,8,3,11,S);Rect(1,6,6,4,S);Rect(9,4,5,4,S);break;
                default: Rect(3,14,9,6,S);Rect(0,11,15,3,S);Rect(4,8,7,3,S);break;
            }
        }

        void Sketch(int row,int i)
        {
            switch(row)
            {
                case 0: Tent(i);break;
                case 1: Shards(i);break;
                case 2: Bluffs(i);break;
                case 3: Fronds(i);break;
                case 4: Ruins(i);break;
            }
        }

        internal static void Write(string path,int[] rgb,int w,int h)
        {
            using var output=File.Create(path);
            output.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n"));
            foreach(var p in rgb)
            {
                output.WriteByte((byte)(p>>16));output.WriteByte((byte)(p>>8));output.WriteByte((byte)p);
            }
        }

        static partial void More(string folder);
        static void Main(string[] args)
        {
            Directory.CreateDirectory(args[0]);
            int w=6*57+6,h=218;
            var rgb=new int[w*h];Array.Fill(rgb,0xe6bb95);
            for(int r=0;r<5;r++)
            for(int i=0;i<6;i++)
            {
                var f=r==0 ? new BeatingForms(48,72) : new BeatingForms();
                f.Sketch(r,i);
                int x=7+i*57+(48-f.width)/2,y=r==0?1:70+(r-1)*36;
                for(int j=0;j<f.height;j++)
                for(int k=0;k<f.width;k++)
                {
                    int c=f.Pixels[j*f.width+k];
                    if (c!=0) rgb[(y+j)*w+x+k]=c;
                }
            }
            Write(Path.Combine(args[0],"shapes.ppm"),rgb,w,h);
            More(args[0]);
            Motion(args[0]);
            StudyCairns(args[0]);
            StudyWatch(args[0]);
            StudyBlades(args[0]);
            StudyVenom(args[0]);
            StudyJaws(args[0]);
            StudyCourts(args[0]);
            StudyColumns(args[0]);
            StudyOrders(args[0]);
            StudyWalls(args[0]);
            StudyGuest(args[0]);
            StudySigns(args[0]);
            WayStudy(args[0]);
            StudyStop(args[0]);
            StudyPalms(args[0]);
            StudyCrests(args[0]);
            StudySteps(args[0]);
            StudyImpression(args[0]);
            Splits(args[0]);
            Kindling(args[0]);
            OxideTrials(args[0]);
            SunTrials(args[0]);
            WaysideRest(args[0]);
        }
    }
}
