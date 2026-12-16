namespace CavesOfOoo.Core
{
    /// <summary>
    /// Pure C# cursor state for world-space inspection/targeting.
    /// This stores intent only; Unity input and rendering stay elsewhere.
    /// </summary>
    public sealed class WorldCursorState
    {
        public bool Active { get; private set; }
        public WorldCursorMode Mode { get; private set; }
        public Zone Zone { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }
        public int AnchorX { get; private set; }
        public int AnchorY { get; private set; }
        public int? MaxRange { get; private set; }
        public bool FollowMouse { get; private set; }
        /// <summary>For <see cref="WorldCursorMode.PlaceTarget"/>: whether the thing being placed fits in the cursor's cell. Set by the picker each time the cursor moves; the renderer only reads it.</summary>
        public bool PlaceValid { get; private set; }
        public LookSnapshot PlaceFocus { get; private set; }
        public void SetPlaceValid(bool valid, LookSnapshot focus = null)
        {
            PlaceValid = valid;
            PlaceFocus = focus;
        }
        public bool ThrowGroundAim { get; private set; }
        public bool ThrowFocused { get; private set; }
        public ThrowPreview ThrowPreview { get; private set; }
        public LookSnapshot ThrowFocus { get; private set; }
        public void SetThrowPreview(bool ground, bool focused, ThrowPreview preview, LookSnapshot focus = null)
        {
            ThrowGroundAim = ground;
            ThrowFocused = focused;
            ThrowPreview = preview;
            ThrowFocus = preview == null ? null : focus;
        }

        public void Activate(
            WorldCursorMode mode,
            Zone zone,
            int x,
            int y,
            int anchorX,
            int anchorY,
            int? maxRange = null,
            bool followMouse = true)
        {
            Active = true;
            SetThrowPreview(false, false, null);
            SetPlaceValid(false);
            Mode = mode;
            Zone = zone;
            X = x;
            Y = y;
            AnchorX = anchorX;
            AnchorY = anchorY;
            MaxRange = maxRange;
            FollowMouse = followMouse;
            ClampToZone();
        }

        public void Deactivate()
        {
            SetPlaceValid(false);
            Active = false;
            SetThrowPreview(false, false, null);
            Zone = null;
            X = 0;
            Y = 0;
            AnchorX = 0;
            AnchorY = 0;
            MaxRange = null;
            FollowMouse = false;
        }

        public void SetPosition(int x, int y)
        {
            X = x;
            Y = y;
            ClampToZone();
        }

        public void MoveBy(int dx, int dy)
        {
            SetPosition(X + dx, Y + dy);
        }

        public void ClampToZone()
        {
            if (Zone == null)
                return;

            X = X < 0 ? 0 : (X >= Zone.Width ? Zone.Width - 1 : X);
            Y = Y < 0 ? 0 : (Y >= Zone.Height ? Zone.Height - 1 : Y);
        }

        public int DistanceFromAnchor()
        {
            int dx = X - AnchorX;
            if (dx < 0)
                dx = -dx;

            int dy = Y - AnchorY;
            if (dy < 0)
                dy = -dy;

            return dx > dy ? dx : dy;
        }

        public bool CanOccupy(int x, int y)
        {
            return Zone != null && Zone.InBounds(x, y);
        }
    }
}
