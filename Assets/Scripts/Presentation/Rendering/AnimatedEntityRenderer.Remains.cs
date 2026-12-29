using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using UnityEngine;
using Art = CavesOfOoo.Rendering.ToolFieldGuide.SeveredPartArt;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        // A pool is keyed by its floor cell. A limb is keyed by the actual
        // pickup, so it can be removed or dropped without moving the blood.
        private sealed class GroundPiece
        {
            public SpriteRenderer Plane;
            public int Color, Size;
            public string Pose;
            public int Offset;
            public bool Seen;
        }

        private readonly Dictionary<object, GroundPiece> _groundPieces = new();
        private readonly List<object> _oldPieces = new();
        private readonly List<Entity> _floorCorpses = new();
        private const int PoseBytes = 1 + Art.Width * Art.Height * 4;

        internal static bool HasGroundPose(Entity item)
            => item != null && (item.HasTag("SeveredLimb") && item.HasPart<SeveredLimbPart>()
                && item.GetProperty(Art.PoseKey)?.Length == (PoseBytes + 2) / 3 * 4 ||
                item.HasTag("Corpse") && item.GetProperty(DeathArt.RestKey) is { Length: > 0 and <= DeathArt.MaxPoseLength });

        private void RefreshRemains()
        {
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled ||
                !FlatPixelFallbackCatalog.IsCurrentGraph(_zone))
            {
                ClearRemains();
                return;
            }
            if (_zone.Bloodstains != null)
                foreach (var entry in _zone.Bloodstains)
                {
                    var cell = entry.Key;
                    if (!cell.Explored || !cell.IsVisible) continue;
                    if (WaitingForPushRemains(cell) || WaitingForStain(cell))
                    {
                        if (_groundPieces.TryGetValue(cell, out var previous)) previous.Seen = true;
                        continue;
                    }
                    var mark = entry.Value;
                    if (!_groundPieces.TryGetValue(cell, out var piece) ||
                        piece.Size != mark.Size || piece.Color != mark.Color)
                    {
                        if (piece != null) DisposePiece(piece);
                        piece = CreatePiece(cell, "Blood pool", PoolPixels(mark));
                        piece.Color = mark.Color;
                        piece.Size = mark.Size;
                    }
                    PlacePiece(piece, cell, mark.Offset, false);
                }

            // Loot can occupy the foreground at the same time. Draw each
            // disclosed body underneath that item, until the body is taken.
            _zone.GetEntitiesWithTagNonAlloc("Corpse", _floorCorpses);
            foreach (var corpse in _floorCorpses)
            {
                var cell = _zone.GetEntityCell(corpse);
                if (cell == null || !cell.ShowsOccupant(corpse) || !HasGroundPose(corpse) ||
                    WaitingForRemains(cell, corpse)) continue;
                var key = corpse.GetProperty(DeathArt.RestKey);
                if (!_groundPieces.TryGetValue(corpse, out var piece) || piece.Pose != key)
                {
                    var pixels = DeathArt.RestingFrame(key);
                    if (pixels == null) continue;
                    if (piece != null) DisposePiece(piece);
                    piece = CreatePiece(corpse, "Fallen body", pixels, DeathArt.RestWidth, DeathArt.RestHeight, 2);
                    piece.Pose = key;
                }
                PlacePiece(piece, cell, 0, true);
            }
            _floorCorpses.Clear();

            var items = _zone.GetReadOnlyEntitiesWithPart<SeveredLimbPart>();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var cell = _zone.GetEntityCell(item);
                if (cell == null || !cell.ShowsOccupant(item) || !HasGroundPose(item) || InFlight(item)) continue;
                string pose = item.GetProperty(Art.PoseKey);
                if (!_groundPieces.TryGetValue(item, out var piece) || piece.Pose != pose)
                {
                    byte[] bytes;
                    try { bytes = Convert.FromBase64String(pose); }
                    catch (FormatException) { continue; }
                    if (bytes.Length != PoseBytes || bytes[0] > 12) continue;
                    if (piece != null) DisposePiece(piece);
                    var pixels = new Color32[Art.Width * Art.Height];
                    for (int j = 0, p = 1; j < pixels.Length; j++, p += 4)
                        pixels[j] = new Color32(bytes[p], bytes[p+1], bytes[p+2], bytes[p+3]);
                    piece = CreatePiece(item, "Resting limb", pixels);
                    piece.Pose = pose;
                    piece.Offset = bytes[0] - 6;
                }
                PlacePiece(piece, cell, piece.Offset, true);
            }
            foreach (var entry in _groundPieces)
            {
                if (!entry.Value.Seen) _oldPieces.Add(entry.Key);
                entry.Value.Seen = false;
            }
            foreach (var key in _oldPieces)
            {
                DisposePiece(_groundPieces[key]);
                _groundPieces.Remove(key);
            }
            _oldPieces.Clear();
        }

        private bool InFlight(Entity item)
        {
            foreach (var flight in _limbFlights)
                if (flight.Drop == item) return true;
            return false;
        }

        private GroundPiece CreatePiece(object key, string label, Color32[] pixels,
            int width = Art.Width, int height = Art.Height, int ground = Art.GroundRow)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = label, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height),
                new Vector2(.5f, (float)ground / height), PixelsPerWorldUnit, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            var plane = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            plane.transform.SetParent(transform, false);
            plane.gameObject.layer = gameObject.layer;
            plane.sharedMaterial = _flatMaterial;
            plane.sortingOrder = 2; // between floor decoration and static as well as moving bodies
            plane.sprite = sprite;
            return _groundPieces[key] = new GroundPiece { Plane = plane };
        }

        private void PlacePiece(GroundPiece piece, Cell cell, int offset, bool solid)
        {
            piece.Seen = true;
            var position = CellAnchor(cell.X, cell.Y);
            position.x += offset / (float)PixelsPerWorldUnit;
            if (_zone.UpperLayout != null) position.y += ArchwayArt.FootHeight(cell) / 16f;
            if (solid) position.z -= .0005f;
            if (piece.Plane.transform.position != position) piece.Plane.transform.position = position;
        }

        private static Color32[] PoolPixels(Bloodstain mark)
        {
            var pixels = new Color32[Art.Width * Art.Height];
            int color = mark.Color, dark = (color & 0xfefefe) >> 1;
            int w = mark.Size + 1;
            void Run(int x, int y, int width, int c, byte a = 255)
            {
                var pixel = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, a);
                int p = (Art.GroundRow + y) * Art.Width + Art.Width / 2 + x;
                for (int i = 0; i < width; i++) pixels[p+i] = pixel;
            }
            // A dark uneven border, a thin glint and a few separated beads.
            Run(-w, 0, 2*w, dark, 226);
            Run(1-w, 1, 2*w+1, dark);
            Run(2-w, 1, 2*w-1, color);
            Run(-w-2, 2, 1, color);
            if (mark.Size >= 2)
            {
                Run(2-w, 2, 2*w-2, dark);
                Run(3-w, 2, w-1, color);
                Run(w+2, 0, 1, color);
            }
            if (mark.Size >= 3)
            {
                Run(-w, -1, w+2, dark, 220);
                Run(1-w, 0, w, color);
                Run(w-2, 2, 2, color + dark);
                Run(1, 3, w-2, dark);
                Run(-w-1, 4, 2, color);
                Run(w+1, 3, 1, dark);
            }
            if (mark.Size >= 4)
            {
                Run(-w-2, 0, 3, dark);
                Run(-w+2, -1, w-2, color);
                Run(-2, -2, w, dark, 209);
                Run(-1, -1, 2, color + dark);
                Run(4, 4, 1, color);
            }
            return pixels;
        }

        private static void DisposePiece(GroundPiece piece)
        {
            var plane = piece.Plane;
            if (!plane) return;
            plane.enabled = false;
            DestroyOwned(plane.sprite.texture);
            DestroyOwned(plane.sprite);
            DestroyOwned(plane.gameObject);
        }

        private void ClearRemains()
        {
            foreach (var piece in _groundPieces.Values) DisposePiece(piece);
            _groundPieces.Clear();
        }
    }
}
