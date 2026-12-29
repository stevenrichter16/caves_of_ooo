using System;
using UnityEngine;
using MeleeAbility = CavesOfOoo.Core.MeleeAbility;
using Motion = CavesOfOoo.Rendering.ToolFieldGuide.MeleeMotion;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksFigures
    {
        // The feet, hood and swinging pack have separate keys. Arm drawing reads
        // its two attachment points from the very same pose as the coat.
        internal sealed class MeleeBodies : IDisposable
        {
            private const int Width = 28, Height = 26, Columns = 17;

            // Pixel coordinates from the bottom centre of the standing traveler,
            // facing right. The trailing toe stays planted at -1 throughout.
            private readonly struct Pose
            {
                public readonly int Toe, Lift, Heel, Hip, Belt;
                public readonly int Near, Far, ShoulderY, Head, Rise, Pack;

                public Pose(int toe, int lift, int heel, int hip, int belt,
                    int near, int far, int shoulderY, int head, int rise, int pack)
                {
                    Toe = toe;
                    Lift = lift;
                    Heel = heel;
                    Hip = hip;
                    Belt = belt;
                    Near = near;
                    Far = far;
                    ShoulderY = shoulderY;
                    Head = head;
                    Rise = rise;
                    Pack = pack;
                }
            }

            private static readonly Pose Ready = new(5,0,0, 0,7, -2,2,12, 0,0,0);

            // Each row goes from ready through settle, load, wind, plant,
            // contact, follow, retract, catch and back to a narrow stance.
            // Overhead cuts add keys 10–16 for coil, lift, high plant, drive,
            // brace, pull with the hips, and release. Both boots stay down
            // through the last three keys while the shoulders retreat.
            //        lead foot       belt      shoulders       hood and pack
            //        x up heel       x y       near far y      x rise lag
            private static readonly Pose[][] Rows =
            {
                // Dagger. Slip low in a short advancing step, then rise inside
                // the guard. The head withdraws before the forward foot does.
                new Pose[] {
                    Ready,
                    new(5,0,0,           0,6,       -2, 2,11,       0,-1, 0),
                    new(5,0,0,          -1,5,       -3, 1,10,       0,-2, 0),
                    new(6,1,0,           0,5,       -3, 1, 9,       1,-3,-1),
                    new(8,0,1,           2,5,        0, 3, 9,       3,-3, 0),
                    new(8,0,2,           3,6,        3, 5,11,       5,-2, 2),
                    new(8,0,2,           3,7,        3, 5,12,       5,-1, 3),
                    new(8,0,1,           2,6,        0, 3,11,       2,-1, 3),
                    new(7,1,0,           0,6,       -2, 2,10,       1,-2, 1),
                    new(5,0,0,           0,6,       -2, 2,11,       0,-1, 0)
                },
                // Sword. Throw the hip into the cut, then let the pack
                // overtake the shoulders. Key 9 checks the level cut at
                // the belt. Keys 10–13 reverse the drive for
                // the short rising stroke. 14–16 catch the falling blade.
                new Pose[] {
                    Ready,
                    new(5,0,0,           0,6,       -2, 2,11,       0,-1, 0),
                    new(5,0,0,          -2,6,       -5, 0,12,      -2, 0,-1),
                    new(6,2,0,          -2,7,       -5,-1,13,      -3, 1,-2),
                    new(9,0,1,           1,7,       -1, 3,14,       0, 1,-2),
                    new(9,0,2,           3,6,        2, 4,11,       3,-1, 0),
                    new(9,0,2,           3,5,        3, 4,10,       5,-2, 2),
                    new(9,0,1,           2,6,        1, 3,11,       2,-1, 3),
                    new(7,1,0,           0,6,       -1, 2,11,       1,-1, 2),
                    new(9,0,1,           2,6,       -3, 4,11,       2,-1, 1),
                    new(6,1,0,          -2,5,       -5, 0, 9,      -2,-3,-1),
                    new(9,0,1,           1,5,       -2, 2, 9,       1,-3,-2),
                    new(9,0,2,           3,7,        3, 5,13,       4, 0, 1),
                    new(9,0,2,           2,8,        2, 5,14,       2, 2, 3),
                    new(9,0,2,           3,5,        3, 4, 9,       5,-3, 3),
                    new(9,0,1,           3,5,        2, 4, 9,       4,-3, 4),
                    new(9,0,0,           2,5,        0, 3,10,       3,-2, 4)
                },
                // Greatsword. A long lead step precedes the heavy edge.
                // Collect the weight on a deeply bent leg before standing.
                new Pose[] {
                    Ready,
                    new(5,0,0,          -1,6,       -3, 1,11,      -1,-1, 0),
                    new(6,1,0,          -2,6,       -5,-1,12,      -2,-1,-1),
                    new(8,1,0,          -1,7,       -4, 0,13,      -2, 1,-2),
                    new(9,0,1,           1,7,       -2, 2,13,       0, 0,-2),
                    new(9,0,2,           2,6,        1, 4,13,       3,-1, 0),
                    new(9,0,2,           3,5,        3, 5,12,       5,-2, 2),
                    new(9,0,0,           0,6,       -1, 3,12,       1, 0, 0),
                    new(7,1,0,           0,6,       -2, 2,11,       1,-2, 2),
                    new(5,0,0,           0,6,       -2, 2,11,       0,-1, 0),
                    new(5,0,0,          -2,5,       -5, 0,10,      -2,-2,-1),
                    new(7,1,0,          -2,6,       -5,-1,13,      -3, 0,-2),
                    new(9,0,0,           0,8,       -3, 1,14,      -1, 2,-2),
                    new(9,0,2,           2,7,        0, 3,14,       2, 1,-1),
                    new(9,0,1,           2,5,        2, 5,12,       4,-3, 4),
                    new(9,0,0,           0,6,        0, 3,12,       2,-1, 3),
                    new(9,0,0,          -1,7,       -2, 2,13,       0, 1, 1)
                },
                // Spear. Brace the back heel and plant the lead foot before
                // contact. Drive the knee over it, then draw the shoulders
                // back against both planted soles before recovering the step.
                new Pose[] {
                    Ready,
                    new(5,0,0,          -1,6,       -3, 1,11,       0,-1, 0),
                    new(5,0,0,          -2,6,       -5, 0,11,      -1,-1,-1),
                    new(7,1,0,          -2,5,       -6,-1,10,      -2,-2,-2),
                    new(9,0,0,           0,7,       -5, 0,11,       0,-1,-2),
                    new(9,0,0,           1,6,       -4, 1,12,       2,-1,-1),
                    new(9,0,0,           2,5,       -3, 2,11,       3,-2, 0),
                    new(9,0,0,           0,5,       -5, 0,11,       0,-2, 0),
                    new(7,1,0,          -1,6,       -5, 1,11,      -1,-1, 0),
                    new(5,0,0,           0,7,       -3, 2,12,       0, 0,-1)
                },
                // Glaive. Set the width early. Both feet stay down while
                // the hips reverse and the shoulders carry the low sweep.
                new Pose[] {
                    Ready,
                    new(7,1,0,           0,6,       -3, 2,11,       0,-1, 0),
                    new(8,0,0,          -1,5,       -4, 0,10,      -1,-2,-1),
                    new(8,0,0,          -2,5,       -5,-1,10,      -2,-2,-2),
                    new(8,0,1,           1,5,       -3, 1,10,       0,-2,-2),
                    new(8,0,2,           2,5,        1, 4,10,       3,-2, 0),
                    new(8,0,2,           2,5,        3, 2,10,       3,-2, 3),
                    new(8,0,1,           1,6,        2, 2,11,       2,-1, 3),
                    new(7,1,0,           0,6,       -1, 3,11,       1,-1, 1),
                    new(5,0,0,           0,6,       -2, 2,11,       0,-1, 0)
                },
                // Mace. Load the rear thigh, drive the hook upward and
                // allow the head of the weapon to carry the shoulder high.
                new Pose[] {
                    Ready,
                    new(6,0,0,           0,6,       -2, 2,11,       0,-1, 0),
                    new(6,0,0,          -1,5,       -4, 1,10,      -1,-2,-1),
                    new(6,0,0,          -1,5,       -4, 0, 9,      -1,-3,-2),
                    new(6,0,1,           1,6,       -1, 2,10,       1,-2,-1),
                    new(6,0,2,           2,7,        2, 4,12,       3, 0, 1),
                    new(6,0,2,           1,8,        2, 2,13,       2, 1, 2),
                    new(6,0,1,           0,7,        0, 2,13,       0, 0, 2),
                    new(6,0,0,          -1,6,       -3, 1,11,      -1,-1, 0),
                    Ready
                },
                // Hammer. Stand tall under the handle, then sink straight
                // into both knees. The pelvis rises first on the heavy lift.
                new Pose[] {
                    Ready,
                    new(6,1,0,          -1,6,       -3, 1,11,      -1,-1, 0),
                    new(7,0,0,          -1,7,       -3, 1,13,      -1, 0,-1),
                    new(7,0,1,           0,8,       -3, 1,14,      -1, 2,-1),
                    new(7,0,1,           1,8,       -1, 3,13,       1, 1,-1),
                    new(7,0,1,           1,6,        1, 4,13,       3,-1, 0),
                    new(7,0,0,           2,5,        2, 4,12,       4,-2, 1),
                    new(7,0,0,           0,7,       -2, 3,12,       1, 0, 0),
                    new(7,0,0,           0,6,       -1, 2,10,       1,-2, 1),
                    new(6,1,0,           0,7,       -2, 2,11,       0,-1, 0),
                    new(7,0,0,          -1,5,       -4, 1,10,      -1,-3,-1),
                    new(7,0,0,          -1,8,       -3, 2,14,      -1, 1,-1),
                    new(7,0,2,           1,8,       -2, 3,15,       0, 2,-1),
                    new(7,0,2,           1,7,        0, 3,14,       2, 0, 0),
                    new(7,0,0,           1,5,        1, 4,12,       3,-3, 3),
                    new(7,0,0,           0,6,       -1, 3,12,       2,-2, 2),
                    new(7,0,0,          -1,8,       -2, 2,13,       0, 1, 2)
                },
                // Rear cross. Slip behind the guard, turn the hip through
                // the blow, then bring the chin back over the rear heel.
                new Pose[] {
                    Ready,
                    new(6,1,0,          -1,6,       -3, 2,12,       0,-1, 0),
                    new(7,0,0,          -2,6,       -4, 1,11,      -1,-1,-1),
                    new(7,0,0,          -2,5,       -5, 0,10,      -2,-3,-2),
                    new(9,0,1,           0,5,       -2, 3,10,       0,-2,-1),
                    new(9,0,2,           3,7,        4, 3,12,       4,-1, 1),
                    new(9,0,2,           3,7,        5, 3,13,       5, 0, 3),
                    new(9,0,1,           2,6,        1, 3,11,       2,-1, 3),
                    new(7,1,0,           0,5,       -2, 2,10,       0,-2, 1),
                    new(6,1,0,          -1,6,       -3, 1,12,      -1,-1, 0)
                },
                // Close dagger hit. Keep the knife arm under the chin and the
                // shoulder behind the fist. Brace, drive, then strip it free.
                new Pose[] {
                    Ready,
                    new(5,0,0,           0,6,       -2, 2,11,       0,-1, 0),
                    new(5,0,0,          -1,5,       -3, 1,10,      -1,-2, 0),
                    new(6,1,0,           0,5,       -3, 1,10,       0,-2,-1),
                    new(8,0,1,           1,5,       -2, 3,10,       2,-2, 0),
                    new(8,0,1,           2,6,        0, 4,11,       3,-1, 1),
                    new(8,0,2,           3,6,        2, 5,12,       4,-2, 2),
                    new(8,0,1,           1,5,       -1, 3,11,       2,-2, 3),
                    new(7,1,0,           0,6,       -3, 2,11,       1,-1, 1),
                    new(5,0,0,           0,7,       -2, 2,12,       0, 0, 0)
                },
                // Battleaxe and cleaver. Wind across the back hip on a
                // shorter step. The pack follows the twist a beat later.
                new Pose[] {
                    Ready,
                    new(5,0,0,          -1,6,       -3, 1,11,       0,-1, 0),
                    new(6,1,0,          -1,6,       -4, 0,12,      -2,-1,-1),
                    new(8,0,0,          -1,7,       -5, 0,13,      -2, 1,-1),
                    new(8,0,1,           1,7,       -2, 2,14,       1, 1,-2),
                    new(8,0,2,           2,6,        1, 4,13,       3, 0, 0),
                    new(8,0,2,           2,6,        3, 5,12,       5,-1, 1),
                    new(8,0,0,          -1,6,       -3, 2,12,      -1, 0, 0),
                    new(7,1,0,           0,6,       -2, 2,11,       0,-2,-1),
                    new(5,0,0,           0,6,       -2, 2,11,       0,-1, 0),
                    new(5,0,0,          -2,5,       -5, 0,10,      -2,-2, 0),
                    new(7,1,0,          -2,7,       -5,-1,13,      -2, 0,-2),
                    new(8,0,0,           0,8,       -4, 1,14,       0, 2,-2),
                    new(8,0,1,           2,7,        0, 3,14,       2, 1,-1),
                    new(8,0,1,           2,5,        2, 5,12,       4,-2, 3),
                    new(8,0,0,           0,5,        0, 3,12,       2,-1, 3),
                    new(8,0,0,          -1,7,       -2, 2,13,       0, 1, 1)
                },
                // Shank. Drop the hips behind the back heel, step under the
                // guard, then stand through the point before twisting free.
                new Pose[] {
                    Ready,
                    new(5,0,0,          -1,6,       -3, 1,11,       0,-1, 0),
                    new(6,0,0,          -2,5,       -4, 0, 9,      -1,-3,-1),
                    new(7,1,0,          -2,4,       -5, 0, 8,      -2,-4,-2),
                    new(9,1,0,           0,4,       -2, 2, 8,       0,-4,-2),
                    new(9,0,1,           2,5,        1, 4, 9,       3,-3, 0),
                    new(9,0,2,           3,6,        3, 5,10,       4,-2, 1),
                    new(9,0,2,           4,7,        4, 5,12,       5,-1, 3),
                    new(9,0,2,           4,8,        5, 4,13,       5, 0, 4),
                    new(9,0,1,           3,6,        2, 4,11,       3,-1, 4),
                    new(8,0,0,           0,5,       -2, 2,10,       1,-3, 1),
                    new(7,1,0,          -1,6,       -4, 1,10,      -1,-2,-1),
                    new(6,0,0,           0,7,       -3, 2,11,       0,-1,-1)
                },
                // Flurry. Keep the forward boot down between thrusts.
                // Catch high over the first withdrawal and low on the next.
                new Pose[] {
                    Ready,
                    new(6,1,0,          -1,6,       -3, 1,11,       0,-1, 0),
                    new(7,0,0,          -1,5,       -4, 1,10,      -1,-2,-1),
                    new(8,0,1,           1,5,        0, 3,10,       2,-2, 0),
                    new(8,0,1,           3,6,        3, 5,11,       4,-1, 2),
                    new(8,0,1,           2,7,        1, 4,12,       3, 0, 2),
                    new(8,0,0,           1,7,       -2, 3,13,       1, 1, 1),
                    new(8,0,1,           2,7,        1, 4,13,       3, 0, 0),
                    new(8,0,2,           3,6,        4, 4,12,       4,-1, 2),
                    new(8,0,1,           2,5,        1, 4,11,       3,-2, 2),
                    new(8,0,0,           0,5,       -3, 2, 9,       0,-3, 0),
                    new(9,0,1,           1,5,        0, 3,10,       2,-2,-1),
                    new(9,0,2,           4,6,        4, 5,11,       5,-2, 2),
                    new(9,0,2,           4,7,        5, 5,12,       5,-1, 4),
                    new(8,0,1,           2,6,        1, 4,11,       3,-2, 3),
                    new(7,1,0,           0,5,       -2, 2,10,       1,-2, 1),
                    new(6,0,0,           0,6,       -3, 2,11,       0,-1, 0)
                },
                // Backstab. Hide the knife at the hip, lift the elbow beside
                // the hood and put the weight of the chest over the fist.
                new Pose[] {
                    Ready,
                    new(5,0,0,   -1,6,  -3, 1,11,  -1,-1, 0),
                    new(6,1,0,   -2,5,  -4, 1,10,  -1,-2,-1),
                    new(6,1,0,   -1,6,  -4, 1,12,   0,-1,-2),
                    new(7,2,0,    0,7,  -3, 2,14,   0, 1,-2),
                    new(8,1,1,    1,7,  -1, 3,14,   1, 1,-1),
                    new(9,0,1,    2,7,   1, 4,13,   2, 0,-1),
                    new(9,0,2,    3,6,   3, 4,12,   4,-1, 1),
                    new(9,0,2,    3,5,   4, 3,11,   5,-2, 3),
                    new(9,0,2,    3,5,   3, 4,11,   4,-2, 4),
                    new(9,0,2,    4,4,   5, 3, 9,   5,-4, 4),
                    new(9,0,2,    3,5,   4, 3,10,   4,-3, 4),
                    new(9,0,1,    2,6,   1, 4,12,   2,-1, 3),
                    new(8,0,0,    0,7,  -2, 2,13,   0, 0, 2),
                    new(7,1,0,   -1,7,  -4, 1,13,  -1, 1,-1),
                    new(6,0,0,    0,6,  -3, 2,11,   0,-1,-1)
                },
                // Lunge. Compress the rear leg, throw the point ahead of the
                // pack, then catch the body on a long, low front knee.
                new Pose[] {
                    Ready,
                    new(5,0,0,   -1,7,  -3, 1,12,  -1, 0, 0),
                    new(5,0,0,   -2,6,  -4, 0,11,  -2,-1,-1),
                    new(5,1,0,   -2,5,  -5, 0,10,  -2,-2,-2),
                    new(6,2,0,   -1,5,  -3, 1,10,   0,-2,-2),
                    new(8,2,1,    1,5,   0, 3,10,   2,-2,-1),
                    new(10,1,2,   3,5,   3, 4,10,   4,-2, 0),
                    new(10,0,2,   4,5,   4, 3,10,   5,-3, 1),
                    new(10,0,2,   4,4,   5, 3, 9,   5,-4, 3),
                    new(10,0,2,   4,5,   4, 3,10,   5,-3, 4),
                    new(10,0,2,   3,5,   3, 4,10,   4,-3, 3),
                    new(10,0,1,   2,5,   1, 4,11,   3,-2, 2),
                    new(9,0,1,    1,6,  -1, 3,12,   1,-1, 2),
                    new(8,1,0,    0,7,  -3, 2,13,   0, 0, 1),
                    new(6,1,0,   -1,7,  -3, 1,12,  -1, 0,-1),
                    new(5,0,0,    0,6,  -2, 2,11,   0,-1, 0)
                },
                // Skill poses use the same sockets as the coat and hood. Rows
                // go from a load through contact, recoil, catch and settle.
                // Disengage. Sink onto the trailing heel, spring back, skid.
                new Pose[] {
                    Ready, new(5,0,0, 1,6,-1,3,11, 1,-1,0), new(7,0,1, 2,4,1,5,9, 3,-4,1),
                    new(8,0,2, 1,4,0,4,9, 2,-4,2), new(9,2,1, 0,6,-2,2,11, 1,-2,3),
                    new(9,3,1,-1,7,-3,1,12,-1,0,2), new(7,2,0,-2,7,-4,0,12,-2,0,0),
                    new(6,1,0,-1,6,-4,0,11,-2,-1,-1), new(9,0,0, 0,4,-2,2,9,1,-4,-2),
                    new(8,0,0, 1,5,0,4,10,2,-3,0), new(6,1,0, 0,6,-1,3,11,1,-1,1), Ready
                },
                // En Garde. Tip salute, lead toe forward, low fencing guard.
                new Pose[] {
                    Ready, new(5,0,0, 0,7,-2,2,13,0,1,0), new(5,0,0,-1,7,-3,1,13,-1,1,0),
                    new(6,1,0,-1,7,-3,1,13,-1,1,-1), new(8,2,0,0,7,-2,2,13,0,0,-1),
                    new(9,0,0,1,6,-1,3,11,1,-1,0), new(9,0,0,1,5,0,4,10,2,-2,1),
                    new(9,0,1,1,6,0,4,11,2,-1,1), new(8,0,0,1,6,-1,3,11,1,-1,1),
                    new(7,1,0,0,6,-2,2,12,0,0,1), new(6,0,0,0,7,-2,2,12,0,0,0), Ready
                },
                // Follow Through. The coat catches the hips after the cut.
                new Pose[] {
                    Ready, new(5,0,0,-1,6,-3,1,11,-1,-1,0), new(6,1,0,-2,6,-5,0,12,-2,0,-1),
                    new(7,2,0,-1,7,-4,0,13,-1,1,-2), new(9,1,1,1,7,-1,3,13,1,0,-2),
                    new(9,0,2,3,6,2,5,11,4,-1,1), new(10,0,2,4,5,3,6,10,5,-3,2),
                    new(10,0,2,4,5,3,6,10,5,-3,3), new(8,1,2,3,6,2,5,11,4,-2,4),
                    new(6,2,1,2,7,0,4,12,2,0,3), new(6,0,0,1,6,-1,3,11,1,-1,1), Ready
                },
                // Berserk. Fold to the belt, drive the whole chest upward.
                new Pose[] {
                    Ready, new(6,1,0,0,6,-2,2,11,1,-1,0), new(8,0,0,1,5,0,4,9,2,-3,1),
                    new(9,0,0,2,4,1,5,8,4,-5,2), new(9,0,0,1,6,-1,3,11,2,-2,2),
                    new(9,0,2,0,8,-3,1,14,-2,1,1), new(9,0,1,0,8,-4,0,14,-3,1,-1),
                    new(9,0,0,0,7,-3,1,13,-2,1,-2), new(8,0,0,1,6,0,4,11,2,-1,0),
                    new(8,0,0,2,5,1,5,10,3,-3,2), new(6,1,0,0,6,-1,3,11,1,-1,1), Ready
                },
                // Hook and Drag. Stretch out, hook under, sit back hard.
                new Pose[] {
                    Ready, new(6,0,0,0,6,-2,2,11,0,-1,0), new(7,1,0,-2,5,-4,0,10,-1,-2,-1),
                    new(8,1,0,-1,6,-4,0,12,-1,-1,-2), new(9,0,1,1,6,0,4,11,2,-1,-1),
                    new(10,0,2,3,5,3,6,10,4,-2,2), new(10,0,2,3,5,3,6,10,5,-3,3),
                    new(10,0,0,1,5,0,4,10,2,-2,3), new(9,0,0,-2,5,-4,0,11,-2,-1,0),
                    new(8,0,0,-2,6,-5,0,12,-3,0,-2), new(6,1,0,-1,7,-3,1,12,-1,0,-2), Ready
                },
                // Rend Armor. Reach high, pin the edge, prise the haft up.
                new Pose[] {
                    Ready, new(5,0,0,-1,5,-3,1,10,-1,-2,0), new(6,1,0,-1,7,-4,0,13,-2,0,-1),
                    new(7,1,0,0,8,-3,1,14,-1,1,-2), new(9,0,1,2,7,1,4,13,2,0,-1),
                    new(9,0,2,3,5,2,5,10,4,-2,1), new(10,0,1,3,4,3,5,9,5,-4,2),
                    new(10,0,1,2,5,1,4,10,3,-3,3), new(9,0,0,0,7,-2,2,13,0,0,2),
                    new(8,0,0,-1,7,-4,0,14,-2,1,-1), new(6,1,0,0,6,-2,2,11,0,-1,-1), Ready
                },
                // Whirlwind. Wind opposite the turn and pivot on one foot.
                new Pose[] {
                    Ready, new(6,0,0,-1,6,-3,1,11,-1,-1,0), new(7,1,0,-2,5,-4,0,10,-2,-2,-1),
                    new(7,0,1,0,6,-2,2,12,0,0,-2), new(6,1,2,1,7,0,3,13,1,0,-1),
                    new(8,0,2,2,6,1,4,11,3,-1,0), new(6,2,2,1,6,-1,3,11,1,-2,2),
                    new(5,1,1,0,5,-1,2,10,0,-3,1), new(9,0,2,2,5,1,5,10,3,-3,0),
                    new(8,0,1,2,5,1,4,10,3,-2,2), new(6,1,0,0,6,-1,3,11,1,-1,1), Ready
                },
                // Conk. Sharp lift, tiny hop and short, decisive downbeat.
                new Pose[] {
                    Ready, new(5,0,0,0,6,-2,2,11,0,-1,0), new(6,1,0,-1,7,-4,0,13,-1,0,0),
                    new(7,2,1,-1,8,-3,1,14,-1,1,-1), new(8,1,2,1,8,0,4,14,2,1,-1),
                    new(8,0,1,2,6,1,5,11,3,-1,0), new(8,0,0,3,5,2,5,10,4,-3,2),
                    new(8,0,0,2,6,1,4,11,3,-2,3), new(8,0,0,1,7,-1,3,13,1,0,1),
                    new(7,0,0,0,7,-2,2,12,0,0,0), new(6,1,0,0,6,-2,2,11,0,-1,0), Ready
                },
                // Disarm. Scoop up from a crouch. Check the wrist high.
                new Pose[] {
                    Ready, new(5,0,0,-1,6,-3,1,11,-1,-1,0), new(6,1,0,-1,5,-4,0,10,-1,-2,-1),
                    new(8,0,0,0,4,-2,2,8,1,-5,-1), new(8,0,1,2,5,0,4,9,2,-3,0),
                    new(9,0,2,3,6,2,5,11,4,-1,1), new(9,0,2,2,7,1,5,13,3,0,2),
                    new(9,0,1,1,8,-1,3,14,1,1,2), new(8,0,0,0,7,-2,2,13,0,1,1),
                    new(7,0,0,0,6,-2,2,11,0,-1,0), new(6,1,0,0,7,-2,2,12,0,0,0), Ready
                },
                // Charging Strike. Two strides, then a shoulder-led blow.
                new Pose[] {
                    Ready, new(6,0,1,1,5,0,4,10,3,-3,0), new(9,2,2,2,6,2,5,10,4,-3,1),
                    new(6,1,2,2,5,1,4,9,4,-4,2), new(10,2,2,3,6,2,5,11,4,-2,0),
                    new(10,0,2,4,5,3,6,10,5,-3,1), new(10,0,2,4,4,3,6,9,5,-4,3),
                    new(10,0,2,3,5,2,5,11,4,-2,4), new(9,0,1,2,6,0,4,12,2,-1,3),
                    new(7,1,0,0,6,-2,2,11,1,-1,2), new(6,0,0,0,6,-2,2,11,0,-1,0), Ready
                },
                // Slam. Counter-turn the hood and pack, plant wide, drive
                // the hip through the shoulder and let the club carry up.
                new Pose[] {
                    Ready, new(6,1,0,-1,6,-3,1,11,-1,-1,1), new(7,2,0,-2,5,-4,0,10,-3,-2,2),
                    new(8,2,0,-2,4,-5,0,9,-3,-3,2), new(10,0,1,1,5,-1,3,10,1,-2,0),
                    new(11,0,2,3,5,2,6,10,4,-2,2), new(11,0,3,4,6,3,7,11,5,-1,3),
                    new(11,0,3,4,7,2,6,13,4,0,3), new(10,0,2,3,7,1,5,13,3,0,2),
                    new(9,0,1,2,5,0,4,10,2,-2,2), new(7,1,0,0,6,-2,2,11,0,-1,1), Ready
                },
                // Ground Pound. Crouch, heave the head overhead, hit on bent
                // knees and stay down under the weight before levering it up.
                new Pose[] {
                    Ready, new(6,0,0,1,5,-1,3,10,2,-2,0), new(7,1,0,0,7,-2,2,12,0,0,-1),
                    new(8,1,1,-1,8,-3,1,14,-2,1,-2), new(9,0,1,0,7,-1,3,13,0,0,1),
                    new(10,0,1,2,4,1,5,8,4,-5,3), new(10,0,0,3,4,2,6,7,5,-6,3),
                    new(10,0,0,2,4,1,5,8,4,-5,1), new(9,0,0,1,4,0,4,9,3,-4,-1),
                    new(8,0,0,0,6,-2,2,11,1,-1,-2), new(6,1,0,-1,7,-3,1,12,0,0,-1), Ready
                }
            };

            private const int StabRow = 8;
            private static int SkillRow(MeleeAbility ability) => ability switch
            {
                MeleeAbility.Shank => 10,
                MeleeAbility.Flurry => 11,
                MeleeAbility.Backstab => 12,
                MeleeAbility.Lunge => 13,
                MeleeAbility.Disengage => 14,
                MeleeAbility.EnGarde => 15,
                MeleeAbility.FollowThrough => 16,
                MeleeAbility.Berserk => 17,
                MeleeAbility.HookAndDrag => 18,
                MeleeAbility.RendArmor => 19,
                MeleeAbility.Whirlwind => 20,
                MeleeAbility.Conk => 21,
                MeleeAbility.Disarm => 22,
                MeleeAbility.ChargingStrike => 23,
                MeleeAbility.Slam => 24,
                MeleeAbility.GroundPound => 25,
                _ => throw new ArgumentOutOfRangeException(nameof(ability))
            };
            internal Sprite Blade(MeleeAbility ability, int phase) => Frame(SkillRow(ability), phase);

            internal static Vector2 BladeShoulder(MeleeAbility ability, int phase, bool far, bool north)
            {
                var p = Rows[SkillRow(ability)][phase];
                return north ? NorthShoulder(p, far) : new Vector2(far ? p.Far : p.Near, p.ShoulderY);
            }
            internal Sprite Dagger(int phase) => Frame(StabRow, phase);

            internal static Vector2 DaggerShoulder(int phase, bool far, bool north)
            {
                Pose p = Rows[StabRow][phase];
                return north ? NorthShoulder(p, far) : new Vector2(far ? p.Far : p.Near, p.ShoulderY);
            }

            private static int RowIndex(Motion style) => style switch
            {
                Motion.QuickJab => 0,
                Motion.BladeArc => 1,
                Motion.HeavyCleave => 2,
                Motion.AxeChop => 9,
                Motion.SpearThrust => 3,
                Motion.PolearmSweep => 4,
                Motion.BluntSwing => 5,
                Motion.HammerSmash => 6,
                Motion.UnarmedStrike => 7,
                _ => throw new ArgumentOutOfRangeException(nameof(style))
            };

            internal static Vector2 Shoulder(Motion style, int phase, bool far)
            {
                Pose p = Rows[RowIndex(style)][phase];
                return new Vector2(far ? p.Far : p.Near, p.ShoulderY);
            }

            // Viewed from behind, the advancing shoulder rolls inward and up.
            // The hips turn beneath the pack while the planted boot stays put.
            private static int Turn(int travel) => travel < 0 ? 1 : travel >= 2 ? -1 : 0;

            internal static Vector2 NorthShoulder(Motion style, int phase, bool far)
                => style == Motion.SpearThrust && far ? new Vector2(-1, 12)
                    : NorthShoulder(Rows[RowIndex(style)][phase], far);

            private static Vector2 NorthShoulder(Pose p, bool far)
                => NorthShoulder(p.Head, p.ShoulderY, far);

            internal static Vector2 NorthShoulder(int head, int height, bool far)
            {
                int side = far ? -1 : 1;
                int roll = Turn(head) == -side ? 1 : 0;
                return new Vector2(side * (4 - roll), Mathf.Clamp(height + roll, 11, 13));
            }

            // Only one stance can be visible at once. Keep all its phases on
            // the same strip so contact and recovery never allocate sprites.
            private readonly bool peat, north;
            private readonly Texture2D[] strips = new Texture2D[Rows.Length];
            private readonly Sprite[] frames = new Sprite[Rows.Length * Columns];

            internal MeleeBodies(bool peat, bool north = false)
            {
                this.peat = peat;
                this.north = north;
            }

            internal Sprite this[Motion style, int phase] => Frame(RowIndex(style), phase);

            private Sprite Frame(int row, int phase)
            {
                if (ReferenceEquals(strips[row], null)) BuildStrip(row);
                return frames[row * Columns + phase];
            }

            private void BuildStrip(int row)
            {
                var poses = Rows[row];
                int stride = Width * poses.Length;
                var pixels = new Color32[stride * Height];
                for (int phase = 0; phase < poses.Length; phase++)
                {
                    int center = phase * Width + Width / 2;
                    if (north) PaintNorth(pixels, stride, center, 0, peat, poses[phase]);
                    else Paint(pixels, stride, center, 0, poses[phase], peat);
                }

                var strip = new Texture2D(stride, Height, TextureFormat.RGBA32, false)
                {
                    name = north ? "North traveler melee stances" : "Traveler melee stances",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                strips[row] = strip;
                strip.SetPixels32(pixels);
                strip.Apply(false, true);
                for (int phase = 0; phase < poses.Length; phase++)
                {
                    int index = row * Columns + phase;
                    var rect = new Rect(phase * Width, 0, Width, Height);
                    var sprite = Sprite.Create(strip, rect, new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
                    sprite.name = (north ? "North melee stance " : "Melee stance ") + index;
                    sprite.hideFlags = HideFlags.HideAndDontSave;
                    frames[index] = sprite;
                }
            }

            public void Dispose()
            {
                foreach (var sprite in frames) Release(sprite);
                foreach (var strip in strips) Release(strip);
            }

            // The hood keeps its two lit eyes on the opponent as the chin
            // tucks in behind the near shoulder on the forward drive.
            private static readonly string[] Profile =
            {
                ".......####.....",
                "......#fffg##...",
                ".....#fyygyyg#..",
                "....#gyyggfffg#.",
                "...#gyyge#####g#",
                "...#egge##kkkk##",
                "..#ege#kkkfkfk#.",
                "..#eee#kkkfkfk#.",
                ".#geeeg##kkkk##.",
                ".#beerrgffffg#..",
                "..#brroooorr#..."
            };

            private static readonly string[] Opening =
            {
                "..gggg..", ".eyyyge.", ".yyyyyy.", "gyyyyyyg", "gg####gg",
                "gg#ff#y.", "gg#ff#y.", "ggeeeee.", "..bbbbb."
            };

            private static Color32 OpeningColor(char symbol)
            {
                int rgb = symbol switch
                {
                    '#' or 'k' => 0x342e25, 'b' => 0x5f4830, 'e' => 0x9c6b32,
                    'g' => 0xc99538, 'y' => 0xe8b34b, _ => 0xe4d0a0
                };
                return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            }

            private static readonly string[] OpeningBack =
            {
                "..gggg..", ".egyyyg.", ".yygyyy.", "gyygyyyg", "gyyggyyg",
                "gygegggg", "ggeeeegg", ".eeeebe.", "..bbbbb."
            };

            private static readonly string[] Satchel =
            {
                ".######.", ".#eeee#.", "#esgges#", "#bbbbbb#", "#eeffee#", "#beeeeb#", ".######."
            };

            // The one-handed hatchet has its own shoulder and guard. Keep its drops,
            // footwork and pack timing in the same back view as the long weapons.
            internal static void PaintNorthChop(Color32[] pixels, int stride, int center, bool peat,
                (int hx, int hy, int hip, int drop, int step, int heel, int pack) key)
            {
                int lift = key.step == 1 ? 1 : 0;
                var p = new Pose(5 + key.step, lift, key.heel, key.hip, 7 - key.drop,
                    -2, 2, 12 + key.hy, key.hx, key.hy, key.pack);
                PaintNorth(pixels, stride, center, 0, peat, p);
            }

            private static void PaintNorth(Color32[] pixels, int stride, int center, int bottom, bool peat, Pose p)
            {
                void Row(int x, int y, string line)
                {
                    int start = (bottom + y) * stride + center + x;
                    for (int i = 0; i < line.Length; i++)
                    {
                        char c = line[i];
                        if (c != '.') pixels[start + i] = peat ? Ink(c) : OpeningColor(c);
                    }
                }

                // Foreshorten the lead step into a higher sole on the far
                // side. A dark heel and a thin toe pivot anchor the near leg.
                int advance = p.Toe - 5;
                int lead = -3 - Math.Min(2, (advance + 1) / 2);
                int sole = 1 + p.Lift + (advance >= 3 ? 1 : 0);
                int hip = Turn(p.Hip);
                int hem = Math.Max(sole > 1 ? 4 : 3, p.Belt - 3);
                Row(lead - 2, sole, peat ? "####" : ".bbb");
                Row(lead - 2, sole + 1, peat ? "#eb#" : ".bbb");
                Row(1, 1, peat ? (p.Heel == 2 ? ".##." : "####") : ".bbb");
                Row(1, 2, peat ? (p.Heel == 0 ? "#be#" : "#ek#") : ".bb");
                for (int y = 3; y <= p.Belt; y++)
                {
                    float t = (float)(y - 3) / (p.Belt - 3);
                    int left = Mathf.RoundToInt(Mathf.Lerp(lead, hip - 2, t));
                    int right = Mathf.RoundToInt(Mathf.Lerp(3 + p.Heel / 2, hip + 2, t));
                    if (y > sole + 1) Row(left - 2, y, peat ? "#kb#" : "bbb");
                    Row(right - 2, y, peat ? "#bk#" : "bbb");
                }

                int neck = 14 + p.Rise;
                int turn = Turn(p.Head);
                int lag = Turn(p.Pack);
                for (int y = hem + 2; y <= neck; y++)
                {
                    int x = Mathf.RoundToInt(Mathf.Lerp(hip, turn, (float)(y - hem) / (neck - hem)));
                    Row(x - 6, y, peat ? "#gbeeeggebg#" : "..gyeggeyg");
                }
                Row(hip - 6, hem, peat ? "###bb##bb###" : "..gggeeggg");
                Row(hip - 6, hem + 1, peat ? "#eegeegeege#" : "..gggyyggg");
                Row(hip - 6, hem + 2, peat ? "#geygggygge#" : "..ggyggygg");

                // As the knees fold, the flap covers the top of the bag.
                // Keep the brass latch visible, even at maximum compression.
                int top = neck - 1;
                if (peat)
                {
                    int rows = Math.Min(Satchel.Length, top - p.Belt + 1);
                    for (int i = 0; i < rows; i++)
                    {
                        int index = i == 0 ? 0 : Satchel.Length - rows + i;
                        int x = i < 2 ? turn : lag;
                        Row(x - 4, top - i, Satchel[index]);
                    }
                    // Same seam, lining and red scarf as the northbound stairs.
                    for (int i = 0; i < 10; i++)
                        Row((i < 5 ? turn : 0) - 8, 23 + p.Rise - i, Back[i]);
                    if (lag > turn) Row(4, neck, "rroo");
                    if (lag < turn) Row(-8, neck, "oorr");
                }
                else
                {
                    Row(turn - 4, neck, "beeggeeb");
                    Row(turn - 3, top, "beeeeb");
                    Row(lag - 3, top - 1, "bggggb");
                    Row(lag - 3, top - 2, "bbffbb");
                    Row(lag - 3, top - 3, "beeeeb");
                    Row(lag - 3, top - 4, "bbbbbb");
                    for (int i = 0; i < OpeningBack.Length; i++)
                        Row((i < 5 ? turn : 0) - 4, 22 + p.Rise - i, OpeningBack[i]);
                }
            }

            private static void Paint(Color32[] pixels, int stride, int left, int bottom, Pose p, bool peat)
            {
                void Row(int x, int y, string line)
                {
                    int start = (bottom + y) * stride + left + x;
                    for (int i = 0; i < line.Length; i++)
                    {
                        char c = line[i];
                        if (c != '.') pixels[start + i] = peat ? Ink(c) : OpeningColor(c);
                    }
                }

                int chest = (p.Near + p.Far) / 2;
                int neck = 12 + p.Rise;
                // Gather the split panels above the boots on a deep bend.
                int hem = Math.Max(3, p.Belt - 3);
                int knee = p.Toe - 2 + (p.Belt <= 6 && p.Lift == 0 ? 1 : 0);
                int rear = -3 + p.Heel;
                int rearKnee = rear + Math.Sign(p.Hip);

                // The back toe never moves. Progressively peel the heel away
                // from the floor as the back leg extends through a strike.
                if (peat)
                {
                    Row(-4 + p.Heel, 1, p.Heel == 0 ? "####" : p.Heel == 1 ? "###" : "##");
                    Row(rear - 1, 2, p.Heel == 0 ? "#eb#" : "#be#");
                    Row(rearKnee - 1, 3, "#kb#");
                    Row(p.Toe - 4, 1 + p.Lift, "#####");
                    Row(p.Toe - 4, 2 + p.Lift, "#be##");
                }
                else
                {
                    Row(-4 + p.Heel, 1, p.Heel == 0 ? "bbb" : "bb");
                    Row(rear, 2, "bb");
                    Row(rearKnee, 3, "bb");
                    Row(p.Toe - 3, 1 + p.Lift, "bbb");
                    Row(p.Toe - 3, 2 + p.Lift, "bb");
                }
                for (int y = 4; y <= p.Belt; y++)
                {
                    float t = (float)(y - 3) / (p.Belt - 3);
                    int back = Mathf.RoundToInt(Mathf.Lerp(rearKnee, p.Hip - 2, t));
                    int front = Mathf.RoundToInt(Mathf.Lerp(knee, p.Hip + 2, t));
                    Row(back - 1, y, peat ? "#bb#" : "bbb");
                    Row(front - 2, y, peat ? "#bk#" : "bbb");
                }

                // Rear panel, split hem, belt, then a twisted front panel.
                // The buckle travels with the pelvis, not the upper chest.
                if (peat)
                {
                    Row(p.Hip - 7, hem, p.Belt == 5 ? "####.bb#bb##" : "####bbb#bb##");
                    Row(p.Hip - 7, hem + 1, "#eeg#ggbeeg#");
                    Row(p.Hip - 6, hem + 2, "#ege#yygge##");
                    Row(p.Hip - 5, p.Belt, "#ebbbbfbb#");
                }
                else
                {
                    for (int y = hem; y <= p.Belt; y++) Row(p.Hip - 4, y, "gggfffgg");
                }
                for (int y = p.Belt + 1; y <= neck; y++)
                {
                    float t = (float)(y - p.Belt) / (neck - p.Belt);
                    int x = Mathf.RoundToInt(Mathf.Lerp(p.Hip, chest, t));
                    if (peat)
                    {
                        Row(x - 4, y, "#egyyeeg#");
                        int seam = Mathf.RoundToInt(Mathf.Lerp(p.Hip + 1, p.Near, t));
                        Row(seam - 1, y, "bge");
                    }
                    else Row(x - 3, y, "ggfffgg");
                }

                // Bring the lead knee in front of the hem as the thigh folds.
                int shin = 3 + p.Lift;
                Row(knee - 2, shin, peat ? "#bk#" : "bb");
                if (p.Belt <= 6)
                {
                    Row(knee - 3, shin + 1, peat ? "#beb#" : "bbb");
                    if (p.Belt == 5) Row(knee - 4, shin + 2, peat ? "#ebb#" : "bbb");
                }

                if (!peat)
                {
                    Row(chest - 3, neck + 1, "ggfffgg");
                    for (int i = 0; i < Opening.Length; i++)
                        Row(p.Head - 4, 22 + p.Rise - i, Opening[i]);
                    return;
                }

                // The pack swings on a shoulder strap. Its base trails the
                // chest during acceleration and overtakes it on the brake.
                int pack = p.Pack - 7;
                int top = neck + 1;
                for (int y = hem + 1; y <= top; y++)
                {
                    int x = Mathf.RoundToInt(Mathf.Lerp(p.Hip - 6, chest - 5,
                        (float)(y - hem) / (top - hem)));
                    Row(x, y, "#ege");
                }
                Row(pack, top - 5, ".##");
                Row(pack, top - 4, "#bb#");
                Row(pack, top - 3, "#bb#");
                Row(pack, top - 2, "#fb#");
                Row(pack, top - 1, "#bb#");
                Row(pack, top, "####");
                int trail = p.Head - p.Pack;
                if (trail > 1)
                {
                    Row(pack - 1, neck + 1, "rroor");
                    if (trail >= 3) Row(pack - 3, neck + 2, "ror");
                }
                Row(chest - 3, neck, "grrregg#");
                var hood = p.Near >= 1 || p.Head - chest > 1 ? Profile : Hood;
                for (int i = 0; i < 11; i++) Row(p.Head - 8, 23 + p.Rise - i, hood[i]);
            }
        }
    }
}
