using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Six existing cactus slots. Keep the distinctive barrel and fork
        // shapes, with air between arms, a waxy west rib and a few paired
        // spines. The wool at the crown is dry. None carries ripe fruit.
        internal void SpineField(int shape)
        {
            Clear();
            const int ink=0x28312e, fold=0x30533f, stem=0x607d3e,
                wax=0x9eb957, wool=0xedd288, thorn=0xffe3a1;
            void Finger(int x,int y,int bottom,int radius)
            {
                Rect(x-radius,y+1,radius*2+1,bottom-y,ink);
                Row(x-radius+1,y,radius*2-1,ink);
                int inside=radius*2-1;
                Rect(x-radius+1,y+1,inside,bottom-y-1,fold);
                Rect(x-radius+1,y+2,Math.Max(1,inside-1),bottom-y-3,stem);
                Rect(x-radius+1,y+2,1,Math.Max(1,bottom-y-4),wax);
                Row(x-radius+1,y+1,Math.Max(1,inside-1),wax);
                P(x,y,wool);P(x-radius,y+3,wool);
                if(radius>1)
                {
                    P(x,y+2,wool);
                    for(int j=y+5;j<bottom-2;j+=5)
                    {
                        P(x-1,j,fold);P(x+1,j-1,wax);
                        P(x-radius,j-1,thorn);P(x+radius,j+1,0xc79e62);
                    }
                }
            }
            void Arm(int start,int side,int tip,int y)
            {
                int x=start+side*5,l=Math.Min(x,start);
                Rect(l,y-2,6,4,ink);
                Finger(x,tip,y,1);
                Row(l,y-1,6,stem);Row(l+1,y,4,fold);
                Row(l+1,y-2,4,wax);P(x,y-1,wax);
                P(x+side,tip+1,wool);
            }
            void Barrel(int x,int y,int r)
            {
                int wide=r*2+1;
                Rect(x-r,y+3,wide,17-y,ink);
                Rect(x-r+1,y+1,wide-2,20-y,ink);
                Row(x-r+3,y,wide-6,ink);
                for(int k=-r+1;k<r;k++)
                {
                    int top=y+1+k*k/r;
                    int bend=k<0?-1:1;
                    int c=k%2==0 ? k<0 ? wax : stem : k<1 ? stem : fold;
                    Rect(x+k,top+1,1,18-top,c);
                    if(k%2!=0)continue;
                    P(x+k,top,k<=0 ? wool : wax);
                    if(k!=0)P(x+k+bend,top+3,thorn);
                    P(x+k,17,k>0 ? 0x979a4d : wool);
                }
                Row(x-2,y+1,4,0xb8874c);Row(x-1,y,2,wool);
            }
            switch(shape)
            {
                case 0:
                    Arm(6,1,6,14); Finger(6,2,20,2);break;
                case 1:
                    Arm(9,-1,8,16); Finger(9,4,20,3);
                    Row(9,6,1,fold);Row(7,15,2,0xe0a961);break;
                case 2:
                    Barrel(7,9,6);break;
                case 3:
                    Finger(5,6,20,2); Finger(10,12,21,2);
                    P(8,17,thorn);break;
                case 4:
                    Barrel(9,8,5);Barrel(4,13,4);break;
                default:
                    Arm(8,-1,5,13);Arm(8,1,10,16);Finger(8,1,20,2);
                    break;
            }
            Row(5,20,5,ink);P(4,21,0xcf8c55);Row(9,21,3,0x855037);
            P(11,20,wool);
        }

        // Germination, a bent two-leaf sprout, then a fruiting silhouette.
        // Species-specific yield appears only at harvestable maturity.
        internal void FieldCrop(int frame)
        {
            Clear();
            const int soil=0x492936, shade=0x294138, leaf=0x6b953e, tip=0xd3d75c;
            Row(5,19,6,soil);Row(6,18,4,shade);
            if (frame==0)
            {
                Row(5,17,4,soil);Row(6,17,2,tip);P(8,18,leaf);
                Row(8,16,2,shade);P(9,15,shade);P(8,16,leaf);
                return;
            }
            int top=frame==1 ? 13 : 7;
            Line(8,18,7,top,shade);Line(7,18,6,top,leaf);
            Row(2,13,4,shade);Row(3,14,4,shade);Row(4,15,3,shade);
            Row(2,12,3,tip);Row(3,13,3,leaf);Row(5,14,2,leaf);
            for(int i=0;i<4;i++)
            {
                Row(8+i,top-i,3,shade);Row(8+i,top-i-1,3,leaf);P(10+i,top-i-2,tip);
            }
            if(frame==1)return;
            Row(3,7,5,shade);Row(2,6,5,leaf);Row(2,5,3,tip);P(5,5,leaf);
            Row(8,9,4,shade);Row(9,8,4,leaf);P(12,8,tip);
            switch(frame)
            {
                case 2: // two hanging cinderpea pods
                    Rect(2,7,4,5,soil);Rect(3,8,2,3,0xd44027);P(3,8,0xffbb60);
                    Rect(10,10,4,6,soil);Rect(11,11,2,4,0xc23122);
                    P(11,11,0xffdb85);P(11,13,0xff8140);P(12,16,soil);
                    break;
                case 3:
                    for(int i=0;i<3;i++)
                    {
                        int x=i==0 ? 2 : 8+i, y=i==0 ? 8 : 7+i*3;
                        Row(x,y,4,soil);Row(x-1,y+1,5,soil);Row(x,y+2,3,soil);
                        Row(x,y+1,3,0x9d7780);Row(x+1,y,2,0xf3cb8c);
                    }
                    break;
                case 4:
                    for(int i=0;i<3;i++)
                    {
                        int x=2+i*5,y=i==1 ? 2 : i==0 ? 5 : 7;
                        Line(8,18,x,y+3,shade);Rect(x-1,y,3,6,soil);
                        Rect(x,y,1,5,0xffd686);P(x-1,y+1,0xe29250);P(x+1,y+3,0xf2a957);
                    }
                    break;
                case 5:
                    Rect(8,10,6,7,shade);Rect(7,11,8,5,shade);
                    Rect(8,11,6,4,0x338782);Rect(9,15,4,1,0x295460);
                    Rect(9,10,4,3,0x6fceae);Row(9,11,2,0xfff1cd);
                    break;
                case 6:
                    for(int i=-6;i<=6;i++)
                    {
                        int h=4+Math.Abs(i)/2+Math.Abs(i%2);
                        Line(7,15,7+i,h,shade);
                        Line(7,14,7+i,h+1,i%2==0 ? 0x72953d : 0xbabb4d);
                        P(7+i,h,0xffdc78);
                    }
                    break;
            }
        }

    }
}
