using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // Cosmetic traces only. These are not liquid stocks, hazards or occupants.
        internal Dictionary<Cell, Bloodstain> Bloodstains;
    }

    internal readonly struct Bloodstain
    {
        internal readonly int Color, Size, Offset;

        private Bloodstain(int color, int size, int offset)
            => (Color, Size, Offset) = (color, size, offset);

        internal static void Add(Cell cell, int color, int size, int offset)
        {
            if (cell == null || color == 0 || size <= 0) return;
            var marks = cell.ParentZone.Bloodstains ??= new Dictionary<Cell, Bloodstain>();
            if (marks.TryGetValue(cell, out var previous))
            {
                // Repeated cuts spread into one pool instead of stacking sprites.
                offset = (previous.Offset * previous.Size + offset * size) / (previous.Size + size);
                size += previous.Size;
            }
            marks[cell] = new Bloodstain(color, Math.Min(5, size), Math.Max(-6, Math.Min(6, offset)));
        }

        // The optional world properties also carry seen terrain. Use a sparse
        // list of six-byte marks so untouched zones need no extra save data.
        private const string Prefix = "Bloodstains.v1.";
        private const int Area = Zone.Width * Zone.Height;

        internal static Entity BindForSave(OverworldZoneManager manager, Entity world)
        {
            if (manager?.CachedZones == null) return world;
            foreach (var pair in manager.CachedZones)
            {
                var marks = pair.Value?.Bloodstains;
                if (marks == null || marks.Count == 0) continue;
                var data = new byte[6 * marks.Count];
                int p = 0;
                foreach (var entry in marks)
                {
                    var cell = entry.Key;
                    var stain = entry.Value;
                    int index = cell.X + Zone.Width * cell.Y + (cell.Level == WalkLevel.Upper ? Area : 0);
                    data[p++] = (byte)index;
                    data[p++] = (byte)(index >> 8);
                    data[p++] = (byte)(stain.Color >> 16);
                    data[p++] = (byte)(stain.Color >> 8);
                    data[p++] = (byte)stain.Color;
                    data[p++] = (byte)(stain.Size * 16 + stain.Offset + 6);
                }
                if (world == null)
                {
                    world = new Entity { BlueprintName = "World", ID = Guid.NewGuid().ToString("N") };
                    world.SetTag("WorldEntity");
                }
                world.Properties[Prefix + pair.Key] = Convert.ToBase64String(data);
            }
            return world;
        }

        internal static void Restore(OverworldZoneManager manager, Entity world)
        {
            if (manager?.CachedZones == null || world == null) return;
            foreach (var pair in manager.CachedZones)
            {
                var encoded = world.GetProperty(Prefix + pair.Key);
                if (string.IsNullOrEmpty(encoded) || encoded.Length > Area * 16) continue;
                byte[] data;
                try { data = Convert.FromBase64String(encoded); }
                catch (FormatException) { continue; }
                if (data.Length % 6 != 0) continue;
                for (int p = 0; p < data.Length; p += 6)
                {
                    int index = data[p] | data[p+1] << 8;
                    int size = data[p+5] >> 4, offset = (data[p+5] & 15) - 6;
                    if (index >= Area * 2 || size < 1 || size > 5 || offset > 6) continue;
                    var cell = pair.Value.GetCell(index % Zone.Width, index % Area / Zone.Width,
                        index < Area ? WalkLevel.Ground : WalkLevel.Upper);
                    Add(cell, data[p+2] << 16 | data[p+3] << 8 | data[p+4], size, offset);
                }
            }
        }
    }
}
