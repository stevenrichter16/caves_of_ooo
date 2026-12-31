namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // The roll stays outside the single square that gives relief.
        // Ochre oilcloth, a pale turn at the head, uneven blanket seam.
        const int Oilcloth=0x733d40, Lining=0x9e5945, Binding=0x422939,
            Chamois=0xe7a967, Cotton=0xffdca0;

        internal void Bedding(int k)
        {
            Clear();
            int left=k==2?2:3;
            int right=k==0?13:12;
            int foot=k==1?21:20;
            // The long edges turn under. Only one end is stiff enough
            // to keep its shape when the roll is kicked open.
            Rect(left,7,right-left+1,foot-7,Binding);
            Rect(left+1,8,right-left-1,foot-9,Oilcloth);
            Rect(left+2,9,right-left-3,foot-10,Lining);
            if(k==0)
            {
                Row(5,foot,6,Binding);
                Row(5,foot-1,6,Oilcloth);
                Rect(4,10,2,5,0xc87550);
                Row(7,12,3,Oilcloth);
                Row(8,11,4,Chamois);
                Row(10,10,3,Cotton);
                Row(12,11,2,Binding);
                Rect(13,12,1,4,0);
            }
            else if(k==1)
            {
                for(int row=13;row<20;row++)
                {
                    int edge=(row-12)/3;
                    P(left-edge,row,Binding);
                    P(left-edge+1,row,Rebound);
                    P(left-edge+2,row,0xc2704b);
                    if(row>16)P(right,row,0);
                }
                Row(3,11,4,Chamois);
                Row(6,12,2,Cotton);
                Row(8,13,2,Oilcloth);
                Row(2,20,9,Binding);
                P(12,20,0);
            }
            else
            {
                // The turned-back corner interrupts one side.
                Rect(11,9,2,6,0);
                Row(9,10,3,Oilcloth);
                Row(7,11,4,Chamois);Row(7,12,2,Cotton);
                Row(8,13,4,Binding);
                Row(10,14,2,Binding);
                P(12,15,Binding);
                Rect(3,12,2,5,0xb86848);
                Row(6,19,6,Oilcloth);Row(6,20,6,Binding);
            }
            Row(left+1,16,right-left-1,Warp);
            Row(left+1,17,right-left-1,Fold);
            Row(left+2,16,2,Slate); P(right-2,16,Knot);
            Row(left+3,18,3,Rebound);
            int x=k==0?2:1, y=k==1?5:4;
            Rect(x+1,y,10,6,Binding);
            Rect(x,y+1,12,4,Binding);
            Rect(x+1,y+1,10,3,Hemp);
            Row(x+2,y+1,8,Cotton);
            Row(x+3,y+2,6,Chamois);
            Row(x+3,y+3,5,Lining);
            Row(x+2,y+4,8,Oilcloth);
            P(x+1,y+2,Binding); P(x+2,y+2,Cotton);
            P(x+1,y+3,Chamois);P(x+2,y+3,Lining);
            int tie=x+(k==1?4:8);
            Rect(tie,y+1,1,4,Fold);
            P(tie,y+1,Slate);P(tie+1,y+4,Binding);
            P(tie,y+5,Hemp);
        }

        // A worn spot out of the noon glare. Broad at the sheltered end,
        // eroded by feet and loose grit toward the opening. Keep the local
        // surface legible through it. There is no cloth object overhead.
        internal void WallRest(int surface,bool shortEdge)
        {
            Clear();
            int sand=surface switch
            {
                1=>0xda9768,2=>0xc37e62,3=>0xb97661,4=>0xe8ccae,_=>0xd69368
            };
            int wash=surface==4?0xcaadb1:0xab7974;
            int turn=surface==4?0xab929b:0x896572;
            int shadow=surface==4?0x797192:0x665369;
            int fall=surface==4?0x625374:0x483d57;
            Rect(0,0,16,24,sand);
            for(int y=0;y<23;y++)
            {
                int lo=(y+1)/7,hi=16-y/11;
                if(shortEdge)
                {
                    lo=y/6;
                    if(y>10)hi--;
                    if(y>16)hi-=2;
                }
                int left=lo+(y>=18?(y-17)/2:0),right=hi-(y>19?y-19:0);
                Row(lo,y,hi-lo,wash);
                Row(left,y,right-left,y>=20?wash:turn);
                if(y<17)
                {
                    int inlay=1+y/6;
                    Row(left+1,y,right-left-inlay,y>=14?turn:shadow);
                }
                if(y<6)Row(left,y,right-left-y/2,fall);
            }
            if(shortEdge)
            {
                Row(0,5,5,shadow);Row(1,6,3,turn);
                Row(10,10,5,turn);Row(12,11,4,wash);
                Row(4,17,6,shadow);Row(1,21,4,wash);
                Row(8,22,8,sand);
            }
            else
            {
                Row(10,6,5,fall);Row(12,7,4,turn);
                Row(2,11,4,turn);Row(2,12,2,wash);
                Row(12,16,4,turn);Row(13,17,2,wash);
                Row(0,22,7,sand);
            }
            WearThrough(surface,false);
            // Limestone chips at the foot of the break, with the centre
            // left open for the gold hood and the working hand.
            Row(2,2,3,0x926b72);P(3,1,0xc18a6e);
            P(12,4,0x8b626e);P(11,3,0xbd8073);
            int shift=shortEdge?2:0;
            Row(5+shift,17,5,0xa0757a);Row(6+shift,18,3,0x745767);
            Row(3,20,3,wash);Row(10,19,4,wash);
            Row(1+shift,21,2,sand);
            P(14-shift,16,0xd99468);
            P(10,21,sand);
        }
    }
}
