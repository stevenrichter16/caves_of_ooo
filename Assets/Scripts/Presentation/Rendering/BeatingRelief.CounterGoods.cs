namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // One brass finial above a white rectangle. Two paler sheets under
        // its lower edge, then the red of the seal on the current notice.
        void Notice()
        {
            Foot();
            Box(6,2,4,20,0x291525);
            Box(7,4,2,17,0x9a4e2e);Box(7,14,1,6,Honey);
            Box(4,19,8,3,Ink);Bar(5,19,6,0xb26d34);Bar(6,19,3,Straw);
            Box(5,16,6,2,Ink);Bar(6,16,4,Honey);Dot(6,16,Chalk);
            Box(5,1,6,4,Ink);Bar(6,0,4,Ink);Box(6,1,4,3,0xb25b1f);
            Box(6,1,3,2,0xf5b32e);Dot(6,1,0xfff7ba);Dot(8,3,Honey);
            Box(1,4,14,12,0x29152a);Box(0,4,16,3,0x301927);
            Bar(1,5,14,0xd18c46);Bar(1,5,5,Straw);
            Box(2,7,12,8,0x86412b);Box(3,7,10,8,0xc28248);
            Box(4,7,8,8,0x905445);
            Box(4,7,8,7,0xeebc75);Box(4,7,8,6,0xffecc1);
            Bar(5,8,6,0x965946);Bar(5,10,4,0xb87852);
            Box(8,11,3,3,0x8f1d21);Bar(7,12,4,0xd42718);Dot(8,11,0xff7232);
            Dot(9,14,0xc0251b);Dot(10,14,0x922325);
            Dot(2,7,Honey);Dot(13,14,0x44202a);
        }

        void Curb(bool dry)
        {
            Foot();
            Box(2,6,12,15,Ink);Box(0,9,16,9,Ink);Box(4,5,8,17,Ink);
            Box(1,11,14,6,0x664040);Box(2,12,12,7,0x93594a);Box(4,13,8,7,0xae734e);
            Bar(2,16,12,0x774338);Bar(4,17,7,0xd3a268);
            Box(3,14,1,3,Umber);Box(9,14,1,3,Umber);Box(6,17,1,3,Umber);
            Box(2,8,12,5,0xf1c788);Box(4,6,8,9,0xdd9a5e);
            Bar(4,6,8,Chalk);Bar(2,7,3,Straw);Bar(12,8,2,Honey);
            Box(1,9,14,4,Straw);Box(3,8,10,5,0x272033);Box(5,7,6,7,0x23192d);
            Box(2,9,12,3,Ink);Bar(4,8,8,0x684237);
            if(!dry)
            {
                Box(4,10,8,3,0x184656);Bar(3,11,10,0x287184);Bar(4,11,4,0xa2ddbc);
                Bar(8,12,3,0x51929d);
            }
            Bar(2,13,2,Chalk);Bar(4,14,8,Straw);Bar(4,14,4,0xffe7af);
            Bar(12,13,2,Honey);Dot(7,6,Umber);Dot(9,14,0x794438);Dot(3,16,0xebac62);
        }

        void Bale(int k)
        {
            Foot();
            bool ink=k==1 || k==3;
            int lid=ink?0x68628a:0xd89140;
            int fold=ink?0x44374f:0x934726;
            Box(0,7,16,14,Ink);
            Box(1,6,14,14,Ink);Box(2,5,12,13,Ink);
            Box(1,10,14,9,fold);Box(2,6,12,5,lid);
            Bar(1,9,14,lid);Bar(2,6,12,ink?0xaea1ae:Straw);
            Bar(1,10,14,0x613133);Bar(1,11,14,ink?0x9082a4:0xd68a48);
            Bar(1,15,14,ink?0x392d4a:0x78341c);Bar(2,16,11,lid);
            for(int x=3;x<14;x+=9)
            {
                Box(x-1,6,3,14,Ink);Box(x,7,1,12,0xd69a49);Box(x,13,1,4,0x985334);
                Dot(x,6,0xffe5a0);Dot(x,10,0xffefb9);Bar(x-1,12,3,0x7e4928);
                Dot(x,12,Straw);Dot(x,18,0xf6bc60);
            }
            if(k==2)
            {
                Box(6,9,4,7,0x592e29);Box(6,9,3,5,Chalk);
                Box(7,12,3,2,0xa92c1b);Dot(8,14,0xd54122);
            }
            if(k==1)Thread(5,6,10,9,0xbba478);
            if(k==0)Bar(6,14,3,Straw);
        }

        void PostCot(int i)
        {
            Foot();
            Box(1,3,14,19,0x331f2b);Box(2,2,12,20,Ink);
            Box(2,4,12,15,0x98553a);
            Box(3,5,10,13,0xffce79);
            Box(4,4,8,4,0xefa666);Bar(5,3,6,Chalk);Bar(4,4,7,Chalk);Bar(4,6,7,0xc58245);
            Box(2,8,12,9,i==0?0xbd813d:0x344f53);
            Box(3,9,9,7,i==0?0xe4b366:0x597477);
            Bar(2,8,12,0xf5c87c);Bar(2,15,12,0x823f2b);
            Bar(3,16,10,Straw);Bar(3,18,10,0x5a2923);Bar(2,19,12,0xb77746);
            for(int x=2;x<14;x+=11)
            {
                Bar(x-1,2,2,Straw);Dot(x,5,0xd38043);Dot(x,20,0x8a452a);
                Box(x,18,1,4,0x7d422b);Dot(x,18,Straw);
            }
            for(int x=4;x<12;x+=3)Dot(x,11,x==7?Honey:0xecc189);
        }

        void BottleRack()
        {
            Foot();Box(0,3,16,19,Ink);Box(1,4,14,17,0x955037);
            for(int i=0;i<2;i++)
            {
                int y=5+8*i;
                Box(2,y,12,6,0x3d1f2b);
                for(int x=3;x<13;x+=4)
                {
                    int dye=x==7?0xe18234:i==0?0x497775:0x88575b;
                    Box(x,y+2,3,3,dye);Dot(x,y+2,Straw);
                    Dot(x+1,y+1,dye);Dot(x+1,y,Honey);
                }
                Bar(1,y+6,14,Honey);Bar(1,y+6,3,Straw);
            }
            Bar(2,3,12,Straw);
        }

        // A lean-to, a low table, two candle stubs and the existing bowl
        // for offerings. The shrine has no exhausted or collected state.
        void LedgerStone()
        {
            const int soot=0x251527;
            Foot();
            Box(1,7,14,12,soot);
            Box(2,6,12,4,Umber);Box(3,8,10,9,0x472638);
            for(int x=1;x<15;x+=12)
            {
                Box(x,6,2,14,0x843d2c);Box(x,7,1,12,0xb9703f);
                Dot(x,8,Straw);Dot(x,17,0xf2be76);
            }
            for(int y=0;y<=6;y++)
            {
                int side=System.Math.Max(0,6-y);
                Bar(side,y+1,16-2*side,soot);
                if(y>0)Bar(side+1,y+1,14-2*side,y==5?0x9a4341:0x70233a);
                if(y<6)
                {
                    Dot(side+1,y+1,0xefad55);Dot(14-side,y+1,0xbb783e);
                }
            }
            Bar(1,6,14,Straw);Bar(1,7,14,0x67313a);Bar(5,6,5,Chalk);
            Bar(6,4,4,Honey);Dot(7,3,Straw);
            Box(0,15,16,6,Ink);Box(2,20,12,2,Ink);
            Box(1,16,14,3,0x8b6b61);Bar(1,16,14,0xf3c991);
            Bar(3,19,10,0x4b3542);Bar(3,20,10,0xc2956c);
            for(int x=3;x<=12;x+=9)
            {
                int y=x==3?10:11;
                Box(x,y,1,6,0xe0a46d);Dot(x,y-1,0xf59630);Dot(x,y,Chalk);Dot(x,y+1,Chalk);
            }
            Box(4,12,8,4,soot);Box(5,15,6,3,soot);
            Bar(5,12,6,0xc78e4c);Bar(5,13,6,0x714145);
            Bar(6,12,2,0xffed7f);Dot(9,13,0xffce39);
            Bar(4,14,8,0xe7bc79);Bar(5,15,6,0xc58439);Bar(6,16,4,0x9c5029);
        }
    }
}
