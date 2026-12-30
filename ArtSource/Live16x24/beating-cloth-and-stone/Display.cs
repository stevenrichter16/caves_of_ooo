using System;
using System.IO;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // First block for a flat, banded animal. The rear feet stay on
        // the launch side of the break. Compare jaw mass, reach and tail.
        static void SunTrials(string folder)
        {
            const int w=6*36,h=4*34;
            var study=new int[w*h];
            Array.Fill(study,0xe0ab7d);
            var f=new BeatingForms(32,32);
            void Sketch(int k,int hip,int seat,int snout,int jaw,int fan,int tailX,int tailY,int lift,
                int elbow,int gap,bool full)
            {
                const int dark=0x1a191b, warm=0xa26636, back=0xf6c146;
                int shoulder=snout-5;
                int neck=jaw+(seat-jaw)/3;
                f.Clear();
                int farX=k%2==1?hip-6:hip-3;
                int farY=seat+(k==0||k==4?2:-3);
                f.Line(hip,seat,farX,farY,dark);
                f.Line(hip,seat-1,farX,farY-1,dark);
                f.Line(farX,farY,tailX,tailY,dark);
                if(k==2||k==5)f.Line(tailX,tailY,tailX+4,tailY-1,dark);
                for(int side=-1; side<2;side+=2)
                {
                    int foot=hip+(side<0?2:-1),leg=seat+side*(k==5?3:5);
                    f.Line(hip+1,seat,foot,leg,dark);
                    f.Line(hip,seat,foot-1,leg,dark);
                    f.Line(foot,leg,foot-4,leg+side,dark);
                    f.Line(shoulder-1,neck,shoulder+elbow,neck+side*fan,dark);
                    f.Line(shoulder,neck,shoulder+elbow+1,neck+side*fan,dark);
                    f.Line(shoulder+elbow,neck+side*fan,shoulder+3,neck+side*fan-lift,dark);
                }
                f.Plane(dark,hip-2,seat,hip,seat-2,shoulder-2,neck-2,shoulder,neck-1,
                    snout-4,jaw-2,snout,jaw-1,snout,jaw,snout-4,jaw+1,
                    shoulder,neck+1,shoulder-3,neck+(k==3?4:2),hip-1,seat+1);
                f.Line(snout-4,jaw+1,snout-1,jaw+gap+1,dark);
                if(!full)return;
                f.Line(farX+1,farY,hip+1,seat,warm);
                f.Line(hip,seat,shoulder,neck,back);
                f.Line(hip+1,seat-1,shoulder,neck-1,warm);
                f.Line(hip+2,seat+1,shoulder-2,neck+1,warm);
                f.Line(hip+2,seat-1,hip+3,seat+1,dark);
                f.Line(shoulder-2,neck-1,shoulder-1,neck+1,dark);
                f.Row(snout-4,jaw-1,4,back);
                f.P(snout-4,jaw,0xffec87);
                if(gap>1)f.Line(snout-4,jaw+1,snout-2,jaw+gap,0xc05338);
            }
            // Six constructions. Long jaw, planted, hooked, deep flank,
            // gathered haunches, sidewinder.
            var keys=new (int hip,int seat,int snout,int jaw,int fan,int tx,int ty,int lift,int arm,int open)[][] {
                new[] {(11,16,25,14,4,4,22,2,-1,1),(13,17,22,12,7,4,9,-2,1,2),(11,19,24,13,5,3,21,2,-2,0),
                    (12,17,24,17,5,5,7,0,-3,3),(15,17,22,11,6,4,21,2,-4,2),(13,18,25,13,4,5,20,-1,-4,0)},
                // Standing neck snap. Body pushes once then pivots back.
                new[] {(13,17,19,11,4,7,22,2,-2,0),(12,17,19,13,5,9,24,0,-1,2),(12,16,24,13,5,6,22,1,-2,3),
                    (13,16,26,14,4,7,20,0,-2,0),(13,17,22,13,4,9,20,2,0,0),(13,17,19,11,4,7,22,2,-2,0)},
                // Feet spring, tail follows in a hook. Full extension.
                new[] {(13,17,19,11,4,7,22,2,-2,0),(12,19,18,14,5,7,22,1,-2,1),(14,17,25,10,3,5,21,-1,1,3),
                    (17,16,28,12,4,6,17,1,1,2),(16,16,25,15,6,5,11,1,-2,0),(13,17,19,11,4,7,22,2,-2,0)},
                // Coil sideways, flare the cheek, clamp, sweep the tail late.
                new[] {(13,17,19,11,4,7,22,2,-2,0),(12,18,19,16,6,7,24,1,-2,3),(14,15,27,14,6,4,21,1,-3,3),
                    (15,15,26,14,5,6,21,-1,-2,0),(14,19,21,15,6,5,13,-1,-3,0),(13,17,19,11,4,7,22,2,-2,0)}
            };
            for(int r=0;r<4;r++)
            for(int t=0;t<6;t++)
            {
                var p=keys[r][t];
                Sketch(r==0?t:r==1?1:r==2?2:4,p.hip,p.seat,p.snout,p.jaw,p.fan,p.tx,p.ty,p.lift,p.arm,p.open,r>0);
                if(r>0)for(int y=6;y<26;y++)Array.Fill(study,0xbd815c,(34*r+y)*w+t*36+27,7);
                f.Blit(study,w,t*36+18,r*34+1,0);
            }
            Write(Path.Combine(folder,"display.ppm"),study,w,h);
        }
    }
}
