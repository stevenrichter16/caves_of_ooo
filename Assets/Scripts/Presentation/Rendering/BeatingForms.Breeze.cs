using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Cloth is slack before the wind takes it. It pulls from the
        // belly, then the free corner passes the peg and snaps back once.
        internal static readonly (int tip,int belly)[] Folds =
        {
            (0,0), (0,1), (-1,1), (1,-1), (2,-1), (4,-1), (4,-2),
            (2,-2), (1,-2), (0,-1), (-1,-1), (2,0), (1,0), (-1,0)
        };
        static readonly byte[] GustFrames =
            { 0,0,0,0,0,0,0,0,1,2,2,0,3,4,5,6,6,7,8,10,0,11,11,12,1,13,0,0,0,0,0,0 };
        internal static int FoldAt(int phase,float strength)
        {
            if(strength<.14f) return 0;
            int pose=GustFrames[phase&31];
            if(strength>.48f) return pose;
            return pose switch
            {
                2 or 10 or 13=>13, 11 or 3 or 4 or 12=>12,
                5 or 6 or 7=>11, 8 or 9=>9, _=>0
            };
        }
    }
}
