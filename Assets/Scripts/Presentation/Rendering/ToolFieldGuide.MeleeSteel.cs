using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // Each profile is drawn point-right, top row first. The contact pixel
            // stays at the solved end of the stroke, even when the shaft is short
            // in projection. The socket is the point where the haft meets the head.
            // p, d, h = face, shade, edge. g = fitting, s = steel, k = recess.
            private sealed class WeaponProfile
            {
                internal readonly int EdgeX, EdgeY, SocketX, SocketY;
                internal readonly string[] Rows;

                internal WeaponProfile(int edgeX, int edgeY, int socketX, int socketY, params string[] rows)
                {
                    EdgeX = edgeX;
                    EdgeY = edgeY;
                    SocketX = socketX;
                    SocketY = socketY;
                    Rows = rows;
                }
            }

            private static readonly WeaponProfile Knife = new(5, 2, 0, 2,
                "g.....",
                "gppp..",
                "ghhhhh",
                "gd....",
                "g.....");

            private static readonly WeaponProfile Needle = new(6, 1, 0, 1,
                "gp.....",
                "gppphhh",
                "gd.....");

            private static readonly WeaponProfile Thorn = new(6, 2, 0, 2,
                "..p.p..",
                ".ghhhp.",
                "gpd..ph",
                "g......");

            private static readonly WeaponProfile ArmingBlade = new(10, 3, 0, 3,
                ".g.........",
                "g..........",
                "gpppppppp..",
                "ghhhhhhhhhh",
                "g..........",
                "g..........",
                ".g.........");

            private static readonly WeaponProfile Perch = new(8, 2, 0, 2,
                "..h.hh...",
                ".hppppph.",
                "gpppppkph",
                "gddppph..",
                "...hh....");

            private static readonly WeaponProfile LongBlade = new(12, 3, 0, 3,
                ".g...........",
                "g............",
                "gpppppppppp..",
                "gpddddddddpph",
                "ghhhhhhhhhhh.",
                "g............",
                ".g...........");

            private static readonly WeaponProfile TwinBit = new(3, 6, 3, 3,
                ".hhhhh.",
                "ppppppp",
                ".ddgdd.",
                "..gsg..",
                ".ddgdd.",
                "ppppppp",
                ".hhhhh.");

            private static readonly WeaponProfile Wedge = new(8, 4, 0, 2,
                "..ddddddd.",
                ".gdppppkpd",
                "ggpppppppp",
                "..pppppppp",
                "...hhhhhh.");

            private static readonly WeaponProfile Spearhead = new(6, 1, 0, 1,
                ".gpp...",
                "gghhhhh",
                ".gdd...");

            private static readonly WeaponProfile Vamplate = new(13, 3, 0, 3,
                "g.............",
                "gg............",
                "gghhhhhh......",
                "ggppppppppphhh",
                "ggddddd.......",
                "gg............",
                "g.............");

            private static readonly WeaponProfile Hook = new(8, 4, 0, 3,
                "....hhhh.",
                "..hhpppph",
                ".gpppdddp",
                "ggpdd..dp",
                ".g......h");

            private static readonly WeaponProfile Knob = new(5, 1, 0, 1,
                "..hhh.",
                "gpppdp",
                ".gdddp");

            private static readonly WeaponProfile Flanges = new(6, 3, 0, 3,
                "...hh..",
                "..hppp.",
                ".ggdkdp",
                "gshhhhp",
                ".ggdkdp",
                "..pddd.",
                "...dd..");

            private static readonly WeaponProfile ElbowPipe = new(3, 1, 0, 1,
                "shhp",
                "ppgp",
                "..gs",
                "..gg");

            private static readonly WeaponProfile Rake = new(3, 4, 0, 4,
                ".gph",
                ".g..",
                ".gph",
                ".g..",
                "ggph",
                ".g..",
                ".gph",
                ".g..",
                ".gph");

            // The face is below the eye of the hammer. The opposite end of
            // the head is either a tapered peen or a second weighted face.
            private static readonly WeaponProfile Peen = new(3, 7, 3, 4,
                "..hh...",
                ".dpph..",
                "..dph..",
                "..ggg..",
                ".pgsgp.",
                ".dpgdp.",
                "dppppph",
                "hhhhhhh");

            private static readonly WeaponProfile Counterweight = new(2, 7, 2, 4,
                ".hhh.",
                "dppph",
                "dppph",
                "ggsgg",
                "ggsgg",
                "dppph",
                "dppph",
                ".hhh.");

            private static WeaponProfile MeleeProfile(MeleeGeometry shape) => shape switch
            {
                MeleeGeometry.Dagger => Knife,
                MeleeGeometry.Stiletto => Needle,
                MeleeGeometry.ChoirSpine => Thorn,
                MeleeGeometry.Sword => ArmingBlade,
                MeleeGeometry.FishCutlass => Perch,
                MeleeGeometry.Greatsword => LongBlade,
                MeleeGeometry.Battleaxe => TwinBit,
                MeleeGeometry.Cleaver => Wedge,
                MeleeGeometry.Spear => Spearhead,
                MeleeGeometry.Lance => Vamplate,
                MeleeGeometry.Glaive => Hook,
                MeleeGeometry.Cudgel => Knob,
                MeleeGeometry.Mace => Flanges,
                MeleeGeometry.Pipe => ElbowPipe,
                MeleeGeometry.SaltRake => Rake,
                MeleeGeometry.Warhammer => Peen,
                MeleeGeometry.Maul => Counterweight,
                _ => null
            };

            private void PaintMeleeWeapon(MeleeWeaponVisual v, Vector2 grip, float degrees, float length, float butt, float u, float penetration = 0, bool pointFirst = false)
            {
                // Looking at the pack, the haft passes beyond the torso.
                // Let the actual hood and pack pixels occlude it on the way out.
                Sheet surface = meleeNorth ? back : front;
                void Stroke(Vector2 a, Vector2 b, int color, int size = 1)
                    => surface.Line(R(a.x),R(a.y),R(b.x),R(b.y),color,size);
                var profile = MeleeProfile(v.Geometry);
                if (profile == null) return;
                var along = Rotate(Vector2.right, degrees);
                var up = new Vector2(-along.y, along.x);
                // On the reverse view the cut travels right to left. The
                // sharpened face must lead, with the poll behind the edge.
                if (meleeNorth && v.IsOverhead) up = -up;
                var tip = grip + along * length;
                if (v.IsOverhead) tip -= up * HeadOffset(v);
                if (!pointFirst && v.Geometry == MeleeGeometry.Greatsword) tip += up + along;
                var end = grip - along * butt;
                bool swordGrip = v.Geometry is MeleeGeometry.Sword or MeleeGeometry.Greatsword
                    or MeleeGeometry.Dagger or MeleeGeometry.ChoirSpine or MeleeGeometry.Stiletto
                    or MeleeGeometry.FishCutlass or MeleeGeometry.Cleaver or MeleeGeometry.Lance;

                // A blade's guard clears the leading knuckles. Long hafted
                // weapons keep the weight in the head as the shaft turns away.
                float scale = swordGrip ? Mathf.Max(.4f, (length - 2.5f) / profile.EdgeX)
                    : Mathf.Clamp(length / v.Length, .72f, 1.1f);
                if (v.Geometry == MeleeGeometry.Glaive) scale = Mathf.Clamp((length - 1.75f) / profile.EdgeX, .52f, 1.12f);
                // Sliding the guide hand changes visible shaft length only.
                if (v.IsSpear) scale = v.Geometry == MeleeGeometry.Lance ? .47f : .90f;
                var socket = tip + along * ((profile.SocketX - profile.EdgeX) * scale)
                    + up * (profile.EdgeY - profile.SocketY);

                Stroke(end, grip, Ink, 3);
                Stroke(grip, socket, Ink, 3);
                Stroke(end, grip, v.HaftColor);
                Stroke(grip, socket, v.HaftColor);
                if (v.Geometry == MeleeGeometry.FishCutlass)
                {
                    // Twin tail fins beyond the glove.
                    Stroke(end + 2 * up, end + 2 * along, Ink, 3);
                    Stroke(end - 2 * up, end + 2 * along, Ink, 3);
                    Stroke(end + 2 * up, end + 2 * along, v.GuardColor);
                    Stroke(end - 2 * up, end + 2 * along, v.PrimaryColor);
                }
                else if (swordGrip)
                {
                    Stroke(end - up, end + up, Ink, 3);
                    Stroke(end - up, end + up, v.GuardColor);
                    surface.Dot(R(end.x), R(end.y), v.HighlightColor);
                }
                else
                {
                    Stroke(end, end + along, v.GuardColor);
                    Stroke(Vector2.Lerp(grip, socket, .38f), Vector2.Lerp(grip, socket, .64f),
                        v.Geometry == MeleeGeometry.Pipe ? Steel : Tan);
                }
                if (v.Element == MeleeElement.Fire && penetration < length - 3)
                {
                    // Small tongues of flame remain attached to the moving edge.
                    for (int k = 0; k < 3; k++)
                    {
                        float cycle = Mathf.Repeat(u * 4 + k * .37f, 1);
                        var root = Vector2.Lerp(grip, tip - along * (thrustDepth + penetration), .45f + k * .21f);
                        var flare = root + Vector2.up * (3 + 3 * cycle) - along * cycle;
                        surface.Line(R(root.x),R(root.y),R(flare.x),R(flare.y),Red,2,R(190*(1-cycle)));
                        surface.Line(R(root.x),R(root.y),R(flare.x),R(flare.y),Fire,1,R(240*(1-cycle)));
                        surface.Dot(R(flare.x),R(flare.y),GoldLight,R(180*(1-cycle)));
                    }
                }
                // Keep the pommel behind the hood, but show the unburied
                // point over defenders that have their own sprite renderer.
                bool returning = !v.IsThrust && !v.IsOverhead && !v.IsMace && u > v.Contact + .19f;
                if (v.Mycelium != MyceliumKind.None && u < v.Contact && penetration + thrustDepth <= 0 &&
                    SpellFxSettings.Mode != SpellFxMode.Off)
                    GraftWindup(surface, v, socket, tip, v.RisingCut ? -up : up, u/v.Contact);
                StampMeleeHead(returning ? surface : front, profile, v, tip, along, up, scale, u, thrustDepth + penetration);
            }

            private void StampMeleeHead(Sheet surface, WeaponProfile p, MeleeWeaponVisual v, Vector2 tip,
                Vector2 along, Vector2 up, float scale, float u, float buried)
            {
                int width = p.Rows[0].Length, height = p.Rows.Length;
                int x = R(tip.x), y = R(tip.y);
                float span = Mathf.Max(p.EdgeX + .5f, width - p.EdgeX - .5f) * scale;
                float rise = Mathf.Max(p.EdgeY + .5f, height - p.EdgeY - .5f);
                int rx = Mathf.CeilToInt(Mathf.Abs(along.x) * span + Mathf.Abs(up.x) * rise);
                int ry = Mathf.CeilToInt(Mathf.Abs(along.y) * span + Mathf.Abs(up.y) * rise);
                var ink = GraftInk(v);
                int shade = ((ink.Face & 0xfefefe) >> 1) + ((ink.Face & 0xfcfcfc) >> 2);

                // A single glint passes through the bevel as the weapon turns.
                // Enchanted metals carry it in the inset or ridge itself.
                int shine = Mathf.FloorToInt((u - .25f) * width / .46f);
                int accent = v.Mycelium != MyceliumKind.None ? ink.Bud : v.Element switch
                {
                    MeleeElement.Fire or MeleeElement.Lightning => GoldLight,
                    MeleeElement.Ice or MeleeElement.Sonic => Foam,
                    MeleeElement.Poison or MeleeElement.Acid or MeleeElement.Spore => Light,
                    MeleeElement.Arcane => Purple,
                    _ => White
                };

                // Inverse sampling keeps the blade filled between diagonal poses.
                // Outline the resulting silhouette in screen pixels before inlaying
                // the facets, so the border stays one pixel at every angle.
                var axis = along / scale;
                for (int pass = 0; pass < 2; pass++)
                for (int j = -ry; j <= ry; j++)
                for (int i = -rx; i <= rx; i++)
                {
                    int row = p.EdgeY - R(i * up.x + j * up.y);
                    int col = p.EdgeX + R(i * axis.x + j * axis.y);
                    if ((uint)row >= height || (uint)col >= width) continue;
                    char mark = p.Rows[row][col];
                    if (mark == '.') continue;
                    // Clip the edge and its outline at the same moving surface.
                    // Retain the original profile and grip-to-tip distance.
                    float burial = buried + i * along.x + j * along.y;
                    if (buried > 0 && burial > .25f) continue;
                    if (pass == 0)
                    {
                        if (buried <= 0)
                            surface.Box(x + i - 1, y + j - 1, 3, 3, Ink);
                        else
                            for (int oy = -1; oy <= 1; oy++)
                            for (int ox = -1; ox <= 1; ox++)
                                if (burial + ox * along.x + oy * along.y <= .25f)
                                    surface.Dot(x + i + ox, y + j + oy, Ink);
                        continue;
                    }
                    int color = mark switch
                    {
                        'g' => v.Mycelium != MyceliumKind.None && row == p.EdgeY ? ink.Bud : ink.Guard,
                        's' => Steel,
                        'h' => ink.Edge,
                        'd' => shade,
                        'k' => Ink,
                        _ => ink.Face
                    };
                    if (col == shine && mark == 'p') color = ink.Edge;
                    if (col == shine && mark == 'h') color = accent;
                    if (mark == 's' && v.Element == MeleeElement.Lightning && u > .32f && u < .64f)
                        color = White;
                    if (thrustStain != 0 && mark != 'g' && col <= p.EdgeX
                        && (p.EdgeX - col) * scale <= (mark == 'p' ? 2 : 1.35f))
                        color = thrustStain;
                    surface.Dot(x + i, y + j, color);
                }
            }
        }
    }
}
