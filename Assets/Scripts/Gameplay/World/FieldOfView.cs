namespace CavesOfOoo.Core
{
    /// <summary>
    /// Recursive shadowcasting field-of-view algorithm.
    /// Computes which cells are visible from a given origin within a zone.
    /// Updates Cell.IsVisible and Cell.Explored flags.
    /// </summary>
    public static class FieldOfView
    {
        // Multiplier arrays for the 8 octants of shadowcasting
        private static readonly int[] xx = { 1, 0, 0, -1, -1, 0, 0, 1 };
        private static readonly int[] xy = { 0, 1, -1, 0, 0, -1, 1, 0 };
        private static readonly int[] yx = { 0, 1, 1, 0, 0, -1, -1, 0 };
        private static readonly int[] yy = { 1, 0, 0, 1, -1, 0, 0, -1 };

        /// <summary>
        /// Compute FOV from (originX, originY) with the given radius.
        /// Clears all IsVisible flags first, then marks visible cells.
        /// </summary>
        public static void Compute(Zone zone, int originX, int originY, int radius)
        {
            // Clear visibility
            for (int x = 0; x < Zone.Width; x++)
            {
                for (int y = 0; y < Zone.Height; y++)
                {
                    var cell = zone.GetCell(x, y);
                    if (cell != null)
                        cell.IsVisible = false;
                }
            }

            // Origin is always visible
            var originCell = zone.GetCell(originX, originY);
            if (originCell != null)
            {
                originCell.IsVisible = true;
                originCell.Explored = true;
            }

            Cast(new PlayerSight(zone), originX, originY, radius);

            // Both open surfaces share the column's sight limit. A deck
            // never discloses an occupant beyond the ground visibility mask.
            if (zone.UpperLayout!=null)
                foreach (var deck in zone.UpperCells)
                {
                    deck.IsVisible=zone.GetCell(deck.X,deck.Y).IsVisible;
                    if (deck.IsVisible) deck.Explored=true;
                }
        }

        // Use the same slopes and blockers for a route survey as for the
        // player. A survey never touches either floor's fog or exploration.
        private interface ISight
        {
            bool Visit(int x, int y, bool inRange);
        }

        private readonly struct PlayerSight : ISight
        {
            private readonly Zone zone;
            private readonly bool hasTileState;
            internal PlayerSight(Zone zone)
            {
                this.zone = zone;
                // One synchronous cast. Recheck for new clouds on the next cast.
                hasTileState = zone.TileState.WrittenCount != 0;
            }

            public bool Visit(int x, int y, bool inRange)
            {
                var cell = zone.Cells[x, y]; // CastLight has already checked both coordinates.
                if (cell == null) return false;
                if (inRange) cell.IsVisible = cell.Explored = true;
                return cell.BlocksSight() || hasTileState && zone.TileState.ObscuresSight(x, y);
            }
        }

        // Snapshot the finished zone once. Reuse the output between samples.
        internal readonly struct Survey : ISight
        {
            private readonly bool[] opaque, visible;

            internal Survey(Zone zone)
            {
                opaque = new bool[Zone.Width * Zone.Height];
                visible = new bool[opaque.Length];
                var sight = new PlayerSight(zone);
                for (int i = 0; i < opaque.Length; i++)
                    opaque[i] = sight.Visit(i % Zone.Width, i / Zone.Width, false);
            }

            internal bool[] From(int x, int y, int radius)
            {
                System.Array.Clear(visible, 0, visible.Length);
                if ((uint)x < Zone.Width && (uint)y < Zone.Height)
                    visible[y * Zone.Width + x] = true;
                Cast(this, x, y, radius);
                return visible;
            }

            bool ISight.Visit(int x, int y, bool inRange)
            {
                int i = y * Zone.Width + x;
                if (inRange) visible[i] = true;
                return opaque[i];
            }
        }

        private static void Cast<T>(T sight, int x, int y, int radius) where T : struct, ISight
        {
            for (int oct = 0; oct < 8; oct++)
                CastLight(sight, x, y, radius, 1, 1.0f, 0.0f,
                    xx[oct], xy[oct], yx[oct], yy[oct]);
        }

        private static void CastLight<T>(T sight, int cx, int cy, int radius,
            int row, float startSlope, float endSlope,
            int dxx, int dxy, int dyx, int dyy) where T : struct, ISight
        {
            if (startSlope < endSlope)
                return;

            float newStart = startSlope;
            int radiusSq = radius * radius;

            // One coordinate is constant across each row (dy = -j). Once it
            // passes the far edge of this octant, all later rows miss the zone.
            // Keep the original radius for the circular distance check.
            int edge = dxy != 0
                ? (dxy > 0 ? cx : Zone.Width - 1 - cx)
                : (dyy > 0 ? cy : Zone.Height - 1 - cy);
            int lastRow = System.Math.Min(radius, edge);
            // The other axis starts at -j and approaches zero. Skip just
            // the leading samples which would fail the map bounds check.
            // Keep the original slopes, octant overlap and off-map origins.
            int span = dxx != 0
                ? (dxx > 0 ? cx : Zone.Width - 1 - cx)
                : (dyx > 0 ? cy : Zone.Height - 1 - cy);
            for (int j = row; j <= lastRow; j++)
            {
                int dx = -(span >= 0 && span < j ? span : j) - 1;
                int dy = -j;
                bool blocked = false;

                while (dx <= 0)
                {
                    dx++;
                    int mapX = cx + dx * dxx + dy * dxy;
                    int mapY = cy + dx * dyx + dy * dyy;

                    if (mapX < 0 || mapX >= Zone.Width || mapY < 0 || mapY >= Zone.Height)
                        continue;

                    float lSlope = (dx - 0.5f) / (dy + 0.5f);
                    float rSlope = (dx + 0.5f) / (dy - 0.5f);

                    if (rSlope > startSlope)
                        continue;
                    if (lSlope < endSlope)
                        break;

                    bool isOpaque = sight.Visit(mapX, mapY, dx * dx + dy * dy <= radiusSq);

                    if (blocked)
                    {
                        if (isOpaque)
                        {
                            newStart = rSlope;
                        }
                        else
                        {
                            blocked = false;
                            startSlope = newStart;
                        }
                    }
                    else if (isOpaque && j < radius)
                    {
                        blocked = true;
                        CastLight(sight, cx, cy, radius, j + 1,
                            startSlope, lSlope,
                            dxx, dxy, dyx, dyy);
                        newStart = rSlope;
                    }
                }

                if (blocked)
                    break;
            }
        }
    }
}
