using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public enum UpperPlatformShape
    {
        TinySteppingKnoll,
        NarrowLookoutRidge,
        PromontoryFinger,
        CompactTerrace,
        TwinMesaSkybridge,
        HorseshoeCourtyard,
        RingAtollHollow,
        SwitchbackEscarpment,
        CrossBastionKeep,
        SteppingArchipelago,
        CrescentOverlook,
        GrandCausewayBastion,
    }

    /// <summary>
    /// Reusable catalog of 12 creative raised-platform shapes (pillars, narrow ridges,
    /// promontories, twin-mesa skybridges, U-courtyards, ring atolls, switchback escarpments,
    /// cross bastions, archipelagos, crescent overhangs, and causeway bastions).
    /// Stamps directly onto an <see cref="UpperLevelLayout"/> with optional horizontal mirroring.
    /// </summary>
    public static class UpperPlatformShapes
    {
        public readonly struct Template
        {
            public readonly UpperPlatformShape Kind;
            public readonly string Id;
            public readonly string DisplayName;
            public readonly string[] Grid;
            public int Width => Grid.Length > 0 ? Grid[0].Length : 0;
            public int Height => Grid.Length;

            public Template(UpperPlatformShape kind, string id, string displayName, string[] grid)
            {
                Kind = kind;
                Id = id;
                DisplayName = displayName;
                Grid = grid;
            }
        }

        // Legend: '.' ground, '#' UpperSupport.Solid, '=' UpperSupport.Span (pass-under bridge),
        // 'v' front stair foot (climbs north), '<' west stair foot (climbs east), '>' east stair foot (climbs west).
        public static readonly Template[] Catalog =
        {
            new Template(UpperPlatformShape.TinySteppingKnoll, "tiny-stepping-knoll", "Tiny Stepping Knoll (1x1)", new[]
            {
                "#>",
            }),
            new Template(UpperPlatformShape.NarrowLookoutRidge, "narrow-lookout-ridge", "Narrow Lookout Ridge (5x1)", new[]
            {
                "#####",
                "..v..",
            }),
            new Template(UpperPlatformShape.PromontoryFinger, "promontory-finger", "Promontory Finger (1x4)", new[]
            {
                ".#",
                "<#",
                ".#",
                ".#",
            }),
            new Template(UpperPlatformShape.CompactTerrace, "compact-square-terrace", "Compact Terrace (3x3)", new[]
            {
                "###.",
                "###>",
                "###.",
                ".v..",
            }),
            new Template(UpperPlatformShape.TwinMesaSkybridge, "twin-mesa-skybridge", "Twin-Mesa Skybridge", new[]
            {
                "###..###",
                "###==###",
                "###..###",
                ".v....v.",
            }),
            new Template(UpperPlatformShape.HorseshoeCourtyard, "horseshoe-courtyard", "Horseshoe Courtyard (U-Bay)", new[]
            {
                ".#######.",
                ".##...##.",
                "<##...##>",
                "..v...v..",
            }),
            new Template(UpperPlatformShape.RingAtollHollow, "ring-atoll-hollow", "Ring Atoll (Sunken Pit)", new[]
            {
                ".######",
                ".##..##",
                "<##..##",
                ".######",
                "....v..",
            }),
            new Template(UpperPlatformShape.SwitchbackEscarpment, "switchback-escarpment", "Switchback Zig-Zag Escarpment", new[]
            {
                ".####....",
                "...###...",
                "....####>",
                ".<##==##.",
                "...v.....",
            }),
            new Template(UpperPlatformShape.CrossBastionKeep, "cross-bastion", "Cross Bastion Keep", new[]
            {
                "...###...",
                ".#######.",
                "<#######>",
                "...###...",
                "....v....",
            }),
            new Template(UpperPlatformShape.SteppingArchipelago, "stepping-archipelago", "Archipelago Outcrops", new[]
            {
                "#....##.",
                "#==####.",
                "...###>.",
                "#...v...",
            }),
            new Template(UpperPlatformShape.CrescentOverlook, "crescent-overlook", "Crescent Moon Terrace", new[]
            {
                "..#####..",
                ".###.###.",
                "<##...##>",
            }),
            new Template(UpperPlatformShape.GrandCausewayBastion, "grand-causeway-bastion", "Grand Causeway Bastion", new[]
            {
                ".##.....##.",
                ".#########.",
                "<#########>",
                ".##.....##.",
                "..v.....v..",
            }),
        };

        public static Template Get(UpperPlatformShape kind)
        {
            for (int i = 0; i < Catalog.Length; i++)
                if (Catalog[i].Kind == kind) return Catalog[i];
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown upper platform shape.");
        }

        /// <summary>
        /// Stamps a creative platform template onto <paramref name="plan"/> anchored at (<paramref name="originX"/>, <paramref name="originY"/>).
        /// Supports horizontal mirroring (<paramref name="flipX"/>) so each shape doubles its layout variations.
        /// Returns false if any cell falls out of zone bounds or collides with existing supports/stairs.
        /// </summary>
        public static bool TryStamp(UpperLevelLayout plan, int originX, int originY, UpperPlatformShape kind, bool flipX = false)
        {
            if (plan == null) return false;
            var tpl = Get(kind);
            int w = tpl.Width, h = tpl.Height;
            var pendingStairs = new List<(int footX, int footY, int topX, int topY)>();

            // Pass 1: place all solid and span deck surfaces
            for (int gy = 0; gy < h; gy++)
            {
                string row = tpl.Grid[gy];
                for (int gx = 0; gx < w; gx++)
                {
                    char ch = row[gx];
                    int tx = originX + (flipX ? (w - 1 - gx) : gx);
                    int ty = originY + gy;
                    if (ch == '#')
                    {
                        if (!plan.TryAddSurface(tx, ty, UpperSupport.Solid)) return false;
                    }
                    else if (ch == '=')
                    {
                        if (!plan.TryAddSurface(tx, ty, UpperSupport.Span)) return false;
                    }
                    else if (ch == 'v')
                    {
                        pendingStairs.Add((tx, ty, tx, ty - 1));
                    }
                    else if (ch == '<')
                    {
                        int dir = flipX ? -1 : 1;
                        pendingStairs.Add((tx, ty, tx + dir, ty));
                    }
                    else if (ch == '>')
                    {
                        int dir = flipX ? 1 : -1;
                        pendingStairs.Add((tx, ty, tx + dir, ty));
                    }
                }
            }

            // Pass 2: connect all stairs once deck surfaces exist
            foreach (var (fx, fy, topX, topY) in pendingStairs)
            {
                if (!plan.TryAddStair(fx, fy, topX, topY)) return false;
            }

            return true;
        }
    }
}
