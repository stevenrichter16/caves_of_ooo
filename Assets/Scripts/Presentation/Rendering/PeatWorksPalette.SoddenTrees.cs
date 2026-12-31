using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Keep the old raised, settlement and forest pages intact.
        internal const int MossSnag=ReedGroundEnd;
        internal const int MossBack=MossSnag+TreeCount*TreeSlices;
        internal const int MossWet=MossBack+TreeCount*3;
        const int MossEnd=MossWet+TreeCount*3;

        private sealed partial class Painter
        {
            // Branches standing alone on the working cuts carry only
            // the moss that clung to them when the wood went under.
            void FenFringe(int x,int y,int width,int slope,int length)
            {
                int tip=dusk ? 0x6ea18d : 0xbfc189;
                int back=dusk ? 0x0e212d : 0x122a2a;
                int mid=dusk ? 0x194044 : 0x385846;
                int light=dusk ? 0x3b6b66 : 0x73916a;
                // A wet ridge on the upper side of the wood. The longest
                // beard gathers where two lobes touch.
                int shoulder=N(width/2)+width/4;
                int beard=0;
                for (int u=0;u<width;u++)
                {
                    int i=x+u,j=y+u*slope/width;
                    int w=Math.Max(0,4-Math.Abs(shoulder-u)/2);
                    int r=N(2)+1+w/2;
                    if (beard>0) beard/=2;
                    else if (N(3)!=0) beard=length/2+N(length/2);
                    int hem=1+N(3)+w+beard;
                    for (int v=-r;v<hem;v++)
                    {
                        int tone=v>3 && beard==0 ? back : v<-1 ? light : mid;
                        if (v>1 && u%3==2 || v>3 && N(4)==0) tone=back;
                        if (v==hem-1 && beard>4 || v==1 && u%4==1) tone=light;
                        Dot(i,j+v,tone);
                    }
                    if (N(3)!=0) Dot(i,j-r,tip);
                }
            }

            void FenTree(int shape)
            {
                int top=shape switch { 0=>22,1=>23,2=>29,3=>20,4=>24,_=>27 };
                int bend=shape switch { 0=>26,1=>18,2=>23,3=>30,4=>22,_=>22 };
                void Arm(int x,int y,int a,int b,int c,int d,int e,int f,bool back=false)
                {
                    Bough(x,y,a,b,4,2.6f,back);
                    Bough(a,b,c,d,2.6f,1.6f,back);
                    Bough(c,d,e,f,1.6f,.7f,back);
                }
                switch (shape)
                {
                    // Axe-cut post. One low peg catches the moss.
                    case 0:
                        Bough(22,34,21,22,6,5);
                        Snapped(21,26,-1);
                        Bough(24,37,34,34,4,2);
                        Bough(33,34,39,25,2,1);
                        Bough(20,32,9,29,3,1,true);
                        Beard(36,31,9); Beard(13,30,13);
                        break;
                    case 1:
                        Arm(22,30,30,20,42,15,45,10,true);
                        Bough(34,19,32,12,2,1,true);
                        Bough(23,34,18,20,6,4);
                        Snapped(18,20,-1);
                        Arm(19,26,9,24,5,14,7,5);
                        Bough(6,16,1,12,2,1);
                        Beard(10,23,22); Beard(42,16,8);
                        break;
                    // An abandoned leader leans over the channel.
                    case 2:
                        Arm(29,34,13,25,4,25,2,18,true);
                        Bough(29,34,34,14,6,4);
                        Snapped(34,15,1);
                        Bough(30,26,43,18,3,1);
                        Bough(42,19,45,9,1.6f,.7f);
                        Bough(16,26,9,19,1.6f,1);
                        Beard(9,24,18); Beard(17,27,11);
                        break;
                    // The thicker limb has torn along the grain.
                    case 3:
                        Bough(18,35,9,27,4,2,true);
                        Bough(10,27,6,18,2,1,true);
                        Bough(19,35,11,13,6,4);
                        Snapped(11,15,-1);
                        Bough(20,33,34,33,5,3);
                        Bough(35,33,45,29,3,1.6f);
                        Bough(38,31,36,25,2,1);
                        Beard(35,33,12); Beard(44,29,9);
                        break;
                    case 4:
                        Arm(23,32,35,25,43,25,46,21,true);
                        Bough(24,35,14,16,6,4);
                        Snapped(14,17,1);
                        Arm(18,21,8,20,5,13,1,10);
                        Bough(24,31,32,16,4,2);
                        Beard(8,20,11); Beard(39,24,17);
                        break;
                    default:
                        Arm(27,33,16,24,3,22,2,17,true);
                        Bough(10,24,12,13,3,1);
                        Bough(12,14,8,9,1.6f,1);
                        Bough(27,34,28,25,6,4);
                        Snapped(28,26,-1);
                        Arm(26,32,37,14,36,5,39,2);
                        Bough(36,17,44,12,2,1);
                        Beard(6,23,19); Beard(42,14,7);
                        break;
                }
                Bough(23,60,10,60,4,1.2f,true);
                Bough(27,61,40,57,4,1.1f,true);
                Bole(top,bend);
                SeparateBack(MossBack+shape*3);
                int side=shape%2==0 ? -1 : 1;
                if (shape is 1 or 4 or 5)
                {
                    Bough(top,32,top+side*10,34,3,2);
                    Bough(top+side*10,34,top+side*15,31,2,.8f);
                }
                else if (shape==0) Bough(22,34,9,30,3,1);
                else Bough(19,31,26,34,3,2);
                if (shape==0) FenFringe(7,29,15,4,11);
                if (shape==1) FenFringe(5,22,10,2,13);
                if (shape==2) FenFringe(6,25,14,3,11);
                if (shape==3) FenFringe(23,33,19,-2,10);
                if (shape==4) FenFringe(31,26,12,-1,16);
                if (shape==5) FenFringe(5,21,12,3,13);
                if (shape==1 || shape==5) FenFringe(21,32,10,2,6);
                if (shape==2) FenFringe(14,26,10,3,7);
                if (shape==4) FenFringe(17,32,10,-5,6);
                if (shape==1 || shape==4 || shape==0)
                    Brackets(bend-side*5,44+shape,-side);
                if (shape==2) Brackets(top+2,19,1);
                Bough(22,shape==3 ? 53 : 57,15,64,4.5f,3);
                Bough(15,64,3+shape,66+shape%3,3,1);
                if (shape==1 || shape==4) Bough(15,64,7,58,2,1);
                Bough(25,58,32,64,4,3);
                Bough(32,64,37+shape,69-shape%4,3,1);
                Bough(22,62,18,70,3.5f,1);
                Bough(25,60,27,69,3,1);
                if (shape%2==0) Bough(27,68,33,70,1.5f,.8f);
                else Bough(18,69,13,70,1.6f,1);
                if (shape==3)
                {
                    Bough(25,59,35,59,3,2);
                    Bough(35,59,43,65,2,1);
                }
                for (int k=0;k<11;k++)
                {
                    int x=(k<6 ? 6 : 30)+N(12), y=66+N(5);
                    int tip=x+N(5)-2, h=2+N(5);
                    Stroke(x,y,tip,y-h,Lichen[1],2);
                    Stroke(x,y-1,tip,y-h,Lichen[3+k%3]);
                }
            }
        }
    }
}
