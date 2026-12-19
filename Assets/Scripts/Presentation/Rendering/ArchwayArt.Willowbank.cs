namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        readonly partial struct Painter
        {
            // Wet slate, a carved wave and the tokens left at the base.
            void OfferingStone()
            {
                Fill(0,1,16,4,0x182710,131);
                Fill(1,3,14,6,0x23312e);
                Fill(3,7,10,11,0x23312e);
                Fill(5,17,6,3,0x23312e);
                Fill(4,8,8,9,0x577778);
                Fill(5,10,6,6,0x324644);
                Fill(4,16,7,2,0x9fa67e);
                Fill(6,18,4,1,0xd1c390);
                Fill(4,10,1,5,0x748e81);
                Fill(6,12,2,1,0x7ec9bb);
                Fill(8,13,2,1,0x7ec9bb);
                Dot(9,14,0xade3c7);
                Fill(2,4,12,3,0x516668);
                Fill(3,7,10,1,0x929d84);
                Fill(3,4,8,1,0x6e8880);
                Fill(9,5,4,1,0x30453a);
                Fill(5,7,3,2,0xc3892f);
                Fill(5,8,2,1,0xffdb72);
                Fill(9,7,2,1,0xf3c35a);
                Fill(1,2,4,2,0x506926);
                Dot(2,4,0x9ab44d);
            }

            void RiverRushes()
            {
                for(int i=0;i<4;i++)
                {
                    int x=1+i*4,y=10+(5*i)%7;
                    Fill(x,1,2,y,0x364e22);
                    Fill(x+1,3,1,y,0x98b247);
                    Fill(x-1,5,1,4,0x718f36);
                    Fill(x,y,2,5,0x744222);
                    Fill(x,y+1,1,4,0xbd7735);
                    Dot(x,y+4,0xf5cb64);
                }
            }

            void RiverChest(int frame)
            {
                bool empty=frame==10;
                Fill(0,1,16,3,0x1d210f,140);
                Fill(0,3,16,10,0x1d2523);
                Fill(1,4,14,7,0x5a6c6c);
                Fill(2,5,12,4,0x364647);
                Fill(1,10,14,empty ? 5 : 3,0x1d2523);
                Fill(2,11,12,empty ? 4 : 2,0x788683);
                Fill(2,empty ? 14 : 12,12,1,0xbdc3a1);
                if(empty) Fill(2,9,12,3,0x24201c);
                for(int i=2;i<=12;i+=10)
                {
                    Fill(i,4,2,7,0x88928b);
                    Dot(i,5,0xe9daa0);
                    Dot(i,10,0xd8d2ab);
                }
                if(frame==8)
                {
                    Fill(6,7,4,5,0x322616);
                    Fill(6,7,4,3,0xd09435);
                    Fill(7,9,2,1,0xfce281);
                    Dot(8,7,0x48311c);
                }
                else Fill(7,7,2,2,0xbec0a2);
            }
        }
    }
}
