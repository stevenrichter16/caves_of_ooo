using System;
using System.Collections.Generic;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        internal const string RestKey = "FallenBody.v1";
        internal const int RestWidth = 48, RestHeight = 20;
        internal const int MaxPoseLength = (RestWidth * RestHeight * 5 + 2) / 3 * 4;

        internal Vector3 Origin(bool native) => new Vector3(
            (middle - body.Pivot.x) * (flip ? -1 : 1),
            body.Foot - body.Pivot.y + (native ? 0 : 12), 0) / 16f;

        // Only store occupied pixels on an actual corpse. The pickup owns
        // its appearance through saves, drops and butchery, like severed parts.
        internal string RestingPixels()
        {
            Array.Clear(pixels, 0, pixels.Length);
            Draw(Duration);
            var bytes = new List<byte>();
            for (int i = 0; i < RestWidth * RestHeight; ++i)
            {
                int y = i / RestWidth - 2;
                var c = pixels[Side * (Base + y) + Side / 2 - RestWidth / 2 + i % RestWidth];
                if (c.a < 128) continue;
                bytes.Add((byte)(i >> 8)); bytes.Add((byte)i);
                bytes.Add(c.r); bytes.Add(c.g); bytes.Add(c.b);
            }
            return Convert.ToBase64String(bytes.ToArray());
        }

        internal static Color32[] RestingFrame(string pose)
        {
            if (string.IsNullOrEmpty(pose) || pose.Length > MaxPoseLength) return null;
            byte[] data;
            try { data = Convert.FromBase64String(pose); }
            catch (FormatException) { return null; }
            if (data.Length == 0 || data.Length % 5 != 0) return null;
            var frame = new Color32[RestWidth * RestHeight];
            for (int i = 0; i < data.Length; i += 5)
            {
                int p = (data[i] << 8) + data[i + 1];
                if (p >= frame.Length) return null;
                frame[p] = new Color32(data[i + 2], data[i + 3], data[i + 4], 255);
            }
            return frame;
        }
    }
}
