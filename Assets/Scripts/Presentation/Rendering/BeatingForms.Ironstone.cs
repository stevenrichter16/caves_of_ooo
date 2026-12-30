using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // A single connected 24-cell face. Crop in place, including at
        // stairs. The strip turns over in a quiet stretch of thin bedding.
        static class Varnish
        {
            internal const int Width=384;
            internal static readonly int[] Face=Paint();
            static int[] Paint()
            {
                var f=new BeatingForms(Width,18);
                f.RockVarnish();
                return f.Pixels;
            }
        }

        internal static int IronFace(int x,int j,int edge)
        {
            if(edge==0) return j==0 ? 0x45283c : j<8 ? 0x63303c : 0x8a413f;
            return Varnish.Face[(17-j)*Varnish.Width+x%Varnish.Width];
        }

        void RockVarnish()
        {
            const int coal=0x49283c, skin=0x613042, plum=0x783442,
                brick=0x99403f,cap=0xb9573e,fired=0xd36e42,iron=0xeb8b50,honey=0xfda966;
            Rect(0,0,width,18,plum);
            Rect(0,0,width,9,brick);
            Rect(0,0,width,5,cap);
            Rect(0,0,width,2,fired);
            Rect(0,14,width,4,skin);

            // Flakes peeling away from the surface, fine red bands
            // pinched together over the dark varnish at the toe.
            Plane(cap,9,3,26,4,47,4,69,0,81,2,64,6,24,7,14,5);
            Plane(fired,12,1,39,1,54,0,50,2,31,3,22,2);
            Line(6,3,25,3,iron); Line(22,6,53,5,fired);
            Plane(plum,7,11,38,8,59,7,64,9,38,12);
            Line(0,11,31,11,brick); Line(24,11,42,10,brick);
            Line(37,13,55,12,brick);
            Plane(skin,29,16,40,14,63,10,68,7,78,4,75,11,72,15);
            Plane(coal,42,16,56,14,72,13,62,16);
            Plane(brick,69,10,77,4,81,4,80,6,87,6,79,10);
            Row(67,5,10,fired);Row(71,4,8,iron);Row(74,4,3,honey);
            Row(83,10,12,brick); P(91,8,cap);

            // One broad wash of black manganese over a brighter lens.
            Plane(fired,90,0,119,0,108,3,98,4,92,2);
            Plane(cap,99,4,147,2,169,2,157,5,144,4,139,6,112,8,106,7);
            Plane(plum,95,10,107,5,114,6,129,11,148,10,162,6,171,8,183,15,95,13);
            Plane(skin,102,12,114,8,122,10,125,7,131,6,143,11,151,12,157,10,159,4,166,5,165,11,179,13,183,15,100,15);
            Plane(coal,119,16,129,14,137,14,148,15,160,15,179,13,189,16);
            Line(92,13,108,11,brick); Row(109,11,5,plum);
            Row(119,8,7,brick); Row(132,9,3,plum); Row(152,14,9,plum);
            Plane(fired,115,4,128,3,141,1,149,2,143,3,128,5);
            Row(124,4,5,iron); P(155,5,cap); Row(160,3,6,iron);
            Row(175,7,10,cap); Row(169,9,9,brick); P(173,11,brick);

            // A long eroded pocket, then a sliver of fresh orange rock.
            Plane(brick,184,8,193,5,220,2,257,5,259,8,244,12,231,12,219,9,197,13,185,11);
            Plane(cap,183,5,214,1,248,2,274,0,266,5,249,9,230,8,229,5,197,4);
            Plane(plum,189,10,220,6,233,10,255,11,215,13,199,14);
            Plane(skin,182,16,187,12,199,11,216,9,205,12,193,15);
            // Keep the darkest values close to the base. An upward
            // wedge in the center of a short face looked like a tunnel.
            Plane(skin,180,15,194,13,218,13,232,14,242,13,252,16);
            Plane(coal,188,16,201,15,224,15,233,16);
            Line(195,7,220,4,fired); Row(226,4,5,fired);
            Plane(plum,188,12,205,9,218,10,231,10,229,12,194,12);
            Line(194,10,210,10,brick); Row(214,10,12,brick);
            Line(225,10,246,9,brick); Row(208,12,17,brick);
            Row(200,14,7,plum); Row(238,13,12,plum);
            Row(193,9,5,cap);
            Plane(fired,234,6,253,6,261,4,260,7,251,8,240,8);
            Row(249,6,7,iron); Row(255,5,5,honey); P(259,4,honey);
            Line(245,10,258,9,cap); Row(237,9,4,brick);
            Plane(skin,259,12,263,6,269,4,266,9,277,9,281,13,265,15,242,14);
            Row(266,5,3,brick); Row(268,6,5,fired); Row(262,14,12,plum);

            // The dark skin creeps back over the protected end of the cut.
            Plane(fired,280,0,317,0,335,2,323,4,303,3,301,6,287,3);
            Plane(cap,278,5,292,4,309,7,322,5,351,2,366,5,337,5,318,9,283,7);
            Plane(plum,274,9,282,5,292,7,313,10,331,8,345,5,356,6,364,10,348,12,293,12);
            Plane(skin,277,15,297,10,315,12,330,9,340,10,347,6,351,5,350,11,366,14,370,16);
            Plane(coal,284,16,302,13,320,13,320,15,343,14,335,16);
            Row(299,12,9,plum); Line(309,9,330,7,brick);
            Line(322,5,345,3,fired); Row(341,4,6,iron);
            Row(353,5,10,brick); Row(357,10,12,brick); Row(349,13,9,plum);
            Row(373,11,11,brick);
            Row(0,17,width,coal);
        }
    }
}
