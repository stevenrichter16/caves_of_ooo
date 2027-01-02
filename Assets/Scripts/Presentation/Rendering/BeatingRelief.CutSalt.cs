using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // Cold salt in full sun. Leave the actual gap legible on a single
        // exposed return. A brass slip sits within the wall, never in a cell
        // next to it. The face occupies the lower thirteen pixels.
        void SaltCourse(int mask,int v)
        {
            const int shadow=0x292c34,grey=0x52585b,sky=0x8e9890,ivory=0xe8d6b9;
            bool left=(mask&8)==0,right=(mask&2)==0,back=(mask&1)==0,edge=(mask&4)==0;
            int length=edge?10:H;
            int start=left?1:0,wide=W-start-(right?1:0);
            Box(0,0,W,H,shadow);
            Box(start,0,wide,length,ivory);
            for(int y=0;y<length;y++)
            {
                if(left){Dot(1,y,0xffefcd);Dot(2,y,0xc6ac8c);}
                if(right){Dot(13,y,0xc8b79c);Dot(14,y,0x8e826e);}
            }
            // Long joints carry across the top of each north-south return.
            int seam=5+v*2;
            if(left && right)
            {
                Bar(2,15,12,0xb49c81);Bar(2,16,11,0xffefca);
                if(!edge)
                {
                    Bar(1,1,13,0x95836d);Bar(1,2,12,Chalk);
                    if(v!=3)
                    {
                        Box(5,8,6,4,0x675040);Box(6,8,4,3,0xb67b44);
                        Bar(6,8,4,0xffdc90);Dot(7,10,0x684839);Dot(9,10,0x783e34);
                    }
                }
            }
            else if(!left && !right)
            {
                Box(seam,1,1,length-2,0xb3a18a);
                Box(seam+1,2,1,length-4,0xffedc8);
            }
            for(int j=0;j<4;j++)
            {
                int x=3+N(8),y=3+N(length-5);
                Bar(x,y,1+N(3),j%2==0?0xd7c4ab:0xffedcd);
                if(j==1)Dot(x-1,y+1,0xfff6dc);
            }
            if(back)
            {
                Bar(0,0,W,shadow);Bar(start,1,wide,0xfff7d7);
                Bar(start,2,wide,0xf4e0bf);Bar(3+v,1,2,0xdac4a0);
            }
            if(!edge)return;
            Bar(start,8,wide,0xffeec8);
            Bar(start,9,wide,0xb9a284);
            Bar(start,10,wide,0x4b403d);
            for(int row=0;row<2;row++)
            {
                int y=row*5+12,j=row==0?3+v:11-v;
                int side=row==0?0x707873:0x525d60;
                Box(start,y,wide,4,side);Bar(start,y,wide,row==0?sky:0x697575);
                Box(j,y,1,4,shadow);Box(j+1,y+1,1,3,grey);
                Bar(j+1,y,3,row==0?0xb4bbae:0x808c8a);
                if(right)Box(14,y,1,4,0x43454b);
            }
            Bar(start,21,wide,0x384249);
            if(left || right)
            {
                int x=left?2:10;
                Box(x,11,4,6,0x342e32);Box(x+1,11,2,4,0xa36639);
                Bar(x,11,4,0xf3c575);Bar(x+1,12,2,0xffe4ac);Dot(x+1,15,0xd28c44);
            }
        }

        void ArchivePavement(int mask,int v)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Margin(mask,x,y),j=(y<12?5:13)+v-2;
                int stone=y%12==0 || j==x?0xaf9f8b:y%12==1?0xf3dfb6:
                    j==x+1?0xe2d2b2:0xd9c8a6;
                if(d<4)stone=d==0?0x947766:d==1?0xf9e1b9:d==2?0x938d78:0xe5d3b1;
                Dot(x,y,Tone(stone,N(7)-3));
            }
            Bar(4+v,9,4,0xcfba99);Bar(4+v,10,2,0xe6d5b0);
            if(mask is 1 or 2 or 4 or 8)
            {
                // Sand gathers on the exposed end of a single narrow run.
                // Keep the sandstone footprint but lose the perfect crossbar.
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int end=mask==1?H-1-y:mask==4?y:mask==8?W-1-x:x;
                    if(end+N(5)<4+(x+y)%3)Dot(x,y,Tone(0xc99660,N(12)-6));
                    else if(end<8 && N(7)==1)Dot(x,y,0xe9bd81);
                }
            }
            if(mask==5 && v%2==1)
            {
                Bar(5,12,6,0x746555);
                Box(7,10,2,5,0xad7445);Bar(6,12,4,0xe1af70);
            }
        }

        void SaltFile(bool sealedDrawer)
        {
            Foot();Box(1,3,14,18,0x211d27);
            Box(2,3,12,17,0x442f2e);
            Bar(0,2,16,Ink);Bar(1,2,14,0x8a5a36);Bar(2,1,12,0xf1c784);
            Box(2,4,1,15,0x855c40);Box(13,4,1,15,0x734330);
            for(int j=4;j<17;j+=5)
            for(int i=3;i<13;i+=5)
            {
                Box(i,j,5,5,0x201d25);Box(i,j,4,4,0x513934);
                Bar(i,j,4,0x775035);Bar(i+1,j+1,2,0xe4b66b);
                Bar(i+1,j+2,2,0x301d20);
            }
            Bar(2,19,12,0xbe8a52);Bar(4,18,8,0x34212a);
            if(sealedDrawer)
            {
                Box(7,2,2,17,0x7b2323);
                Box(6,8,4,5,0x400f20);Box(5,9,6,3,0x641327);
                Box(6,9,4,3,0xdd3928);Bar(7,8,2,0xfc5830);Bar(6,9,2,0xff9961);
            }
            else
            {
                Box(3,9,10,6,0x1b1b27);Bar(4,9,8,0x0b1420);Bar(3,13,10,0xaf7744);
                Bar(6,14,4,0xeeb866);Bar(4,12,8,0x6b4832);Bar(6,13,4,0xffda8f);
            }
        }

        void SaltLift(bool empty)
        {
            const int bronze=0x34232b;
            Foot();
            Box(1,10,14,10,bronze);Box(3,11,10,10,bronze);Box(0,12,16,6,bronze);
            Box(2,12,12,7,0x74736b);Box(4,15,8,5,0xa69778);
            Box(4,16,3,3,0xc9b692);Box(8,16,3,3,0x93816b);
            Bar(1,14,14,0xc2a984);Bar(2,14,11,0xf5dfb0);Bar(4,15,8,0xf9e9ce);
            Box(1,11,14,3,0xf2dcbb);Bar(3,9,10,bronze);Bar(2,10,12,0xe1c9a5);
            Box(2,11,12,3,0x17232e);Bar(4,10,8,bronze);Bar(4,14,8,0x68504a);
            if(!empty)
            {
                Bar(3,13,10,0x126468);Bar(4,14,8,0x338a83);Bar(5,13,4,Aqua);Dot(10,13,Chalk);
            }
            for(int x=1;x<=12;x+=11)
            {
                Box(x,2,2,11,bronze);Box(x,1,2,3,bronze);
                Dot(x,2,Straw);Box(x,5,1,6,0x815834);Bar(x,7,2,0xc29359);
            }
            Box(0,3,16,2,bronze);Box(4,1,7,6,bronze);
            for(int x=5;x<11;x+=2){Box(x,2,1,4,0xbc8646);Dot(x,2,Straw);}
            Box(15,4,1,4,bronze);Box(7,6,1,6,0x9e733d);
        }

        void ArchivalBed()
        {
            Foot();Box(1,2,14,20,Ink);Box(2,3,12,17,0x85513a);
            Box(3,4,10,16,0x44636a);Bar(2,3,12,Straw);
            Box(4,5,8,4,0xd6c3a6);Box(5,5,6,3,0xffefd3);
            Box(4,10,7,9,0x458184);Bar(3,10,10,Chalk);Bar(3,11,10,0xc8b191);
            Bar(3,17,10,0xffcc76);Bar(2,19,12,0x8e603b);
            Box(1,17,2,5,Ink);Box(13,17,2,5,Ink);Dot(1,17,Honey);Dot(13,17,Honey);
        }

        void GlovedOffering()
        {
            Foot();Box(1,16,14,5,Ink);Box(2,17,12,2,0xa7a58d);Bar(2,16,12,Chalk);
            Box(4,11,8,6,Ink);Box(5,12,6,4,0x417c7c);Bar(3,10,10,Ink);Bar(4,11,8,Straw);
            Box(6,5,4,6,Ink);Box(5,6,6,3,Ink);Box(7,4,2,2,Ink);
            Box(6,6,4,2,0x4388c7);Box(7,5,2,4,0x8dcdec);Dot(7,6,0xfaf6de);
        }
    }
}
