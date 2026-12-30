using System;
using static System.Math;

namespace CavesOfOoo.Core
{
    public sealed partial class GrovelandsCompositionPlan
    {
        // The longer side has room for a second clearing or a return path.
        // Keep the entrance to the spring on the east, even when this flips.
        internal int LongSide => FocalX < Zone.Width/2 ? 1 : -1;
        internal int Facing => mirror ? -1 : 1;
        bool Split => Site.Layout == GroveLayout.Archipelago || Site.Layout == GroveLayout.Crescent;
        internal int FlankX => FocalX + LongSide * (Split && Formation == Formation.Grove
            ? RadiusX+14 : 22+copseShift);
        internal int Emphasis => (int)Site.Prominence;

        // Access is guaranteed at all four landings. Repeated use is a
        // separate property of the shared boundary. Neither the neighbor
        // nor its saved layout has to be loaded to agree on the tread.
        internal enum Traffic { None, Trace, Foot, Lane, Cart }

        internal readonly struct Landing
        {
            internal readonly int X, Y, BendX, BendY, Join;
            internal readonly Traffic Use;

            internal Landing(int x,int y,int bendX,int bendY,int join,Traffic use)
            {
                X=x; Y=y; BendX=bendX; BendY=bendY; Join=join; Use=use;
            }
        }

        Traffic Wear(int x, int y, bool across)
        {
            if (across ? x<=0 || x>=WorldMap.Width : y<=0 || y>=WorldMap.Height)
                return Traffic.None;
            int use = Hash(x,y,across ? 487 : 488) % 100;
            return use < 10 ? Traffic.Trace : use < 21 ? Traffic.Foot :
                use < 27 ? Traffic.Lane : use < 32 ? Traffic.Cart : Traffic.None;
        }

        internal Landing West { get; private set; }
        internal Landing East { get; private set; }
        internal Landing North { get; private set; }
        internal Landing South { get; private set; }
        byte[] spine;
        internal int SpineY(int x) => spine[x];
        internal bool HasReturn => Split && Formation != Formation.CompostingField;
        internal int ReturnWidth => Formation == Formation.Grove ? 7 : 10;
        internal int ReturnY => Clamp(SpineY(FlankX)+(SpineY(FlankX)<12 ? 9 : -9),4,20);

        void LayOutWood()
        {
            var main = spine = new byte[Zone.Width];
            Arm(-1, WestY);
            Arm(1, EastY);
            West = new Landing(0, WestY, 2, WestY, 2, Wear(WorldX, WorldY, true));
            East = new Landing(Zone.Width-1, EastY, Zone.Width-3, EastY, Zone.Width-3,
                Wear(WorldX+1, WorldY, true));
            North = Branch(NorthX, 0, 1, Wear(WorldX, WorldY, false));
            South = Branch(SouthX, Zone.Height-1, -1, Wear(WorldX, WorldY+1, false));
            // Keep the center arrival connected to the passing lane even
            // when the long arm curls back on itself behind a shelf.
            if (Formation == Formation.FruitingWall || Formation == Formation.CompostingField)
                Route(Zone.Width/2,Zone.Height/2,Zone.Width/2,main[Zone.Width/2]);
            GroupCanopy(main);

            // Multiple paths around a solid mass. Keep the returns outside
            // the sanctuary and the worked plots, never double the whole road.
            int flank = FlankX, middle = main[flank];
            if (HasReturn)
            {
                int back = ReturnY, width = ReturnWidth;
                Route(flank-width,main[flank-width],flank-4,back);
                Route(flank-4,back,flank+4,back);
                Route(flank+4,back,flank+width,main[flank+width]);
            }

            switch (Site.Layout)
            {
                case GroveLayout.Cathedral:
                case GroveLayout.Procession:
                    Ellipse(FocalX,FocalY,17,4);
                    Ellipse(flank,middle,6,3);
                    break;
                case GroveLayout.Basin:
                case GroveLayout.Crescent:
                    Ellipse(FocalX,FocalY,12 + Emphasis,6);
                    Ellipse(flank,middle,8,3);
                    break;
                case GroveLayout.Monument:
                case GroveLayout.Threshold:
                    Ellipse(FocalX,FocalY,8,4);
                    Ellipse(flank,middle,12,6);
                    break;
                case GroveLayout.Corridor:
                case GroveLayout.Divide:
                    Ellipse(FocalX,FocalY,6,3);
                    Ellipse(flank,middle,9,4);
                    break;
                default:
                    Ellipse(FocalX,FocalY,8,4);
                    Ellipse(flank-LongSide*9,main[flank-LongSide*9],5,3);
                    Ellipse(flank+LongSide*10,main[flank+LongSide*10],6,4);
                    break;
            }

            // Route profiles are measured from the existing formation, in
            // tiles. The middle turn lies on the shoulder of the first mass.
            void Arm(int side, int edgeY)
            {
                int end = side == 1 ? Zone.Width-1 : 0;
                int a = FocalX + side*8;
                int b = side == LongSide ? FlankX : FocalX + side*16;
                int c = end - side*7;
                int sign = side*LongSide;
                (int inner, int bend, int exit) = Site.Layout switch
                {
                    GroveLayout.Cathedral  => (0, 0, sign*4),
                    GroveLayout.Corridor   => (sign, sign*2, sign*2),
                    GroveLayout.Basin      => (1, 5, 0),
                    GroveLayout.Archipelago=> (-2*sign, -4*sign, 3*sign),
                    GroveLayout.Crescent   => (2, 5, -3),
                    GroveLayout.Divide     => (3*sign, 4*sign, -sign),
                    GroveLayout.Overgrowth => (-2*sign, 4*sign, -5*sign),
                    GroveLayout.Monument   => (sign, sign*3, sign*2),
                    GroveLayout.Threshold  => (0, sign==1 ? -5 : 1, sign*3),
                    GroveLayout.Rupture    => (-3*sign, -5*sign, -4*sign),
                    GroveLayout.Procession => (-1, -3, -4),
                    _                      => (sign, sign*5, -2)
                };
                // A field's middle strip carries the barrow. A spring has a
                // clear view between the red patch and the grown sign.
                if (Formation == Formation.CompostingField) { inner = 0; bend /= 2; }
                if (Formation == Formation.Grove) inner = Clamp(inner,-1,1);
                if (Formation == Formation.FruitingWall && Site.Layout == GroveLayout.Archipelago)
                {
                    inner = sign;
                    bend = sign*2;
                }
                int ia = FocalY + Facing*inner;
                int ib = Clamp(FocalY + Facing*bend, 5, 19);
                int ic = Clamp((edgeY + FocalY + Facing*exit*2)/2, 5, 19);
                if (Formation == Formation.CompostingField && CompostingFieldPlan.HasYard(this))
                    ia = ib = Clamp(FocalY,10,14);
                // Stay on the neck between the basins. Approach the wider
                // western fork level so it can carry a real plank crossing.
                if (Formation == Formation.TendrilFen)
                {
                    ia = Clamp(ia,11,14);
                    ib = Clamp(ib,11,14);
                    if (side < 0 && Site.Layout == GroveLayout.Threshold)
                        ia = ib = ic = Clamp(edgeY,11,14);
                }
                Route(FocalX,FocalY,a,ia,main);
                Route(a,ia,b,ib,main);
                Route(b,ib,c,ic,main);
                Route(c,ic,end-side*2,edgeY,main);
                Route(end-side*2,edgeY,end,edgeY,main);
            }

            // Each end of the vertical crossing joins the nearest length
            // of track independently. Leave the last cells square to the
            // shared boundary so both neighboring zones meet at full width.
            Landing Branch(int x, int edge, int direction, Traffic use)
            {
                int bias = direction * Facing;
                int reach = Site.Layout switch
                {
                    GroveLayout.Cathedral => 2,
                    GroveLayout.Corridor or GroveLayout.Procession => 5,
                    GroveLayout.Rupture or GroveLayout.Overgrowth => 12,
                    _ => 7
                };
                int join = Clamp(x + bias*reach,9,70);
                if (Formation == Formation.CompostingField && Abs(x-FocalX) < 14) join = FocalX;
                if (Formation == Formation.Grove && Abs(join-(FocalX-RadiusX-4))<5)
                    join=FocalX-RadiusX-10;
                int elbow = Clamp(x + bias*3,6,73);
                int row = edge + direction*Min(5, Abs(main[join]-edge)/2 + 1);
                Route(x,edge,x,edge+direction*2);
                Route(x,edge+direction*2,elbow,row);
                Route(elbow,row,join,main[join]);
                return new Landing(x,edge,elbow,row,join,use);
            }
        }
    }
}
