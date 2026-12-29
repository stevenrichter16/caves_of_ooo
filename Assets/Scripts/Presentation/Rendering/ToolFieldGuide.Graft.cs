using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            static (int Face, int Edge, int Guard, int Bud) GraftInk(MeleeWeaponVisual v) => v.Mycelium switch
            {
                MyceliumKind.Sporefan   => (0x24ac79, 0xc3ffe1, 0x528c44, 0xe1f46a),
                MyceliumKind.Bloodroot  => (0xe42552, 0xffbea2, 0x983456, 0xff7893),
                MyceliumKind.ChoirCrown => (0xd69e58, 0xfff9d9, 0xd1a1ee, 0xffd448),
                MyceliumKind.FairyRing  => (0x9d65da, 0x9ff8ff, 0xe4acfe, 0x4edfff),
                _ => (v.PrimaryColor, v.HighlightColor, v.GuardColor, v.HighlightColor)
            };

            // Ten divisions along the steel, heights in sprite pixels. Grow
            // from the guard, comb the branches flat as the stroke accelerates,
            // then let the regular stamp cover the roots and draw the edge.
            static void GraftWindup(Sheet sheet, MeleeWeaponVisual v, Vector2 guard, Vector2 tip,
                Vector2 normal, float wind)
            {
                float grow=Smooth(.02f,.54f,wind);
                float sweep=Smooth(.66f,1,wind);
                float height=grow*(1-sweep);
                if (height<.06f) return;
                var ink=GraftInk(v);
                bool reduced=SpellFxSettings.Mode==SpellFxMode.Reduced;
                if (reduced) height*=.72f;
                int alpha=R(255*height);
                Vector2 At(float s,float h) => guard+(tip-guard)*((s+sweep*Mathf.Abs(h)*.38f)*.1f)
                    + normal*(h*height);
                void Vein(Vector2 a, Vector2 b, int color)
                {
                    sheet.Line(R(a.x),R(a.y)-1,R(b.x),R(b.y)-1,Ink,1,alpha*2/3);
                    sheet.Line(R(a.x),R(a.y),R(b.x),R(b.y),color,1,alpha);
                }
                void Bud(Vector2 p) => sheet.Dot(R(p.x),R(p.y),ink.Bud,alpha);

                switch (v.Mycelium)
                {
                    case MyceliumKind.Sporefan:
                        // Fronds fork away from one arched midrib.
                        var rib=At(4,4);
                        Vein(guard,rib,ink.Face);
                        Vein(rib,At(9,5),ink.Edge);
                        for (int i=0;i<3;i++)
                        {
                            var leaf=At(3+i*2,7-i*.5f);
                            Vein(At(3+i*2,4),leaf,ink.Face);
                            Vein(leaf,At(4+i*2,8-i),ink.Edge);
                            Bud(leaf);
                        }
                        break;
                    case MyceliumKind.Bloodroot:
                        // Two roots curl backwards, dragging beads of sap.
                        for (int sign=-1; sign<=1; sign+=2)
                        {
                            var elbow=At(4,sign*4);
                            var hook=At(sign>0 ? -1 : 1,sign*6);
                            Vein(At(7,0),elbow,ink.Face);
                            Vein(elbow,hook,ink.Face);
                            Vein(elbow,At(5,sign*6),ink.Bud);
                            Bud(hook);
                            if (!reduced) Bud(hook-Vector2.up*(1+2*sweep));
                        }
                        break;
                    case MyceliumKind.ChoirCrown:
                        // Paired filigree loops each hold one amber fruit.
                        for (int sign=-1; sign<=1; sign+=2)
                        {
                            var peak=At(2,sign*7);
                            Vein(guard,At(0,sign*5),ink.Guard);
                            Vein(At(0,sign*5),peak,ink.Edge);
                            Vein(peak,At(6,sign*3),ink.Edge);
                            Vein(At(6,sign*3),At(7,0),ink.Guard);
                            Bud(At(2,sign*4));
                            Bud(peak);
                        }
                        break;
                    case MyceliumKind.FairyRing:
                        // Small luminous caps on staggered violet stalks.
                        for (int i=0;i<3;i++)
                        {
                            float stem=2+3*i, h=i==1 ? -5 : 6-i;
                            var cap=At(stem,h);
                            Vein(At(stem-1,0),cap,ink.Guard);
                            Vein(At(stem-1.5f,h),At(stem+1.5f,h),ink.Face);
                            Vein(cap,At(stem,h+Mathf.Sign(h)),ink.Edge);
                            Bud(At(stem-1,h));
                        }
                        break;
                }
            }
        }
    }
}
