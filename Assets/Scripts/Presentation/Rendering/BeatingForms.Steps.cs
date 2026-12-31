using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Low to high in 16 pixels. Wind-packed sand, cut salt and ironstone
        // use the same three decisions about rise, wear and contact. A step
        // in the cheek is 6 px. Its visible horizontal surface is 12 px deep.
        static readonly int[,] Riser =
        {
            { 0x45243b,0x6d3142,0x94424a,0xb85846,0xd87851,0xe69561,0xf9b578,0xffdb98,0xffebae,0xfff5cf },
            { 0x422e4c,0x644261,0x86576a,0xa26c79,0xba8182,0xd99e91,0xebbca7,0xffe0bf,0xffefcf,0xfffae5 },
            { 0x391b30,0x562432,0x802a3c,0xa63737,0xc7593c,0xe67e4b,0xf69256,0xffbe7a,0xffdb93,0xffebbd }
        };

        internal static int StepInk(int ore,int index) => Riser[ore,index];

        internal static int CutStone(int x,int y,int ore)
        {
            int step=Math.Min(2,x/5), u=x-5*step;
            int top=6+step*6;
            int v=y-top;
            int clasp=step==0 ? 4 : step==1 ? 1 : 3;
            int foot=step switch { 0=>1,1=>2,_=>3 };
            if(y<foot || v>13)return 0;
            int c;
            if(v<0)
            {
                c=v switch { -1=>0,-2=>4,-3=>3,-4=>3,-5=>2,-6=>1,_=>2 };
                if(u==0)c=1;
                if(v<-6)c=y<6 ? 1 : y==6 ? 0 : (u>1 ? 3 : 2);
                if(y==foot)c=0;
                if(u==3 && v==-3)c=5;
                if(u==clasp && v==-2)c=6;
            }
            else
            {
                // Unbroken nose, recessed riser, a pale inset from long use.
                // One rear corner is always caught by the next cut.
                c=v switch { 0=>9,1=>9,2=>8,11=>7,12=>8,13=>0,_=>6 };
                if(v is >=1 and <=11)
                {
                    if(u==0)c=v==1 ? 8 : 9;
                    if(u==1 && v>=6)c=7;
                    if(u==4 && step!=2)c=v>=5 ? 1 : 3;
                    if(u==3 && v==clasp+5)c=6;
                }
                if(u==clasp && v==12)c=6;
            }
            // At a side cut the upper bank hides the back of the stairs.
            // Separate all three runs inside the *lower* 24 pixels. The
            // vertical joints continue through the shaded part of each riser.
            if((u==4 && step<2) || x==15) c=0;
            else if(y==23 && step>0) c=1;
            else if(y==22 && step>0) c=7;
            else if(u==0 && v>=1 && v<=10) c=8;
            return Riser[ore,c];
        }
    }
}
