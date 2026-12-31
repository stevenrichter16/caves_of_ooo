using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        internal const int TrunkOrder = AnimatedEntityRenderer.BodySortingOrder + 4;
        internal Material TrunkLight => elderWood?.Lighting;
        ElderWood elderWood;
        bool revealHere, foregroundHere;

        void PresentElders()
        {
            if (leafBiome == BiomeType.Grovelands && elders)
                elderWood.Present(elders.transform.parent, leaves, elders.color);
        }

        internal void FocusGrove(Zone zone, Entity player, AnimatedEntityRenderer actors)
        {
            if (zone==null || zone!=foliageZone) return;
            bool tree=elderWood!=null && elderWood.Visible;
            bool bank=groveBank && upperZone==zone;
            bool fronds=DrawingFlats && _beating.AtOasis;
            bool fen=PaintingFen;
            if (!tree && !bank && !fronds && !fen && !fenBridge) return;
            var at = player == null ? null : zone.GetEntityCell(player);
            Vector2 away=new(-100,-100);
            Vector2 soles=away;
            bool seen=at is { IsVisible:true, Explored:true };
            if (seen)
            {
                soles = actors && actors.TryGetWalkingAnchor(zone, player, out var feet)
                    ? (Vector2)_overlayTilemap.transform.parent.InverseTransformPoint(feet) * 16
                    : new Vector2(at.X*16+8, (Zone.Height-1-at.Y)*24 + ArchwayArt.FootHeight(at));
            }
            if (fen)
            {
                bool lowWater=seen && at.Level==WalkLevel.Ground && ArchwayArt.FootHeight(at)==0;
                if (branches) branchWind.Clearance(seen && at.Level==WalkLevel.Ground ? soles : away);
                ReflectTraveler(zone,player,actors,soles,lowWater);
            }
            if (fenBridge)
            {
                Vector2 low = seen && at.Level==WalkLevel.Ground && ArchwayArt.FootHeight(at)==0 ? soles : away;
                if (bridgeFocus!=low)
                {
                    bridgeFocus=low;
                    fenBridge.SetVector(BankFeet,new Vector4(low.x,low.y,0,0));
                }
            }
            if (tree) elderWood.Focus(seen ? soles + Vector2.up*12 : away);
            if (fronds) vergeWind.Clearance(seen && at.Level==WalkLevel.Ground ? soles : away);
            if (bank)
            {
                var focus=seen && ArchwayArt.BehindBank(at) ? soles : away;
                // The open passage and the occupied awning face opposite
                // ways. Never punch a hole in a bank from its working top.
                bool desert=upperArt.Desert && (zone.HasDunePass || zone.HasWaystation);
                var high=seen && desert && at.Level==WalkLevel.Upper ? soles : away;
                if (focus==bankFocus && high==awningFocus) return;
                bankFocus=focus;
                awningFocus=high;
                groveBank.SetVector(BankFeet,desert ? new Vector4(focus.x,focus.y,high.x,high.y) :
                    new Vector4(focus.x,focus.y,0,0));
            }
        }

        // One atlas shared by two ordered strips. The root tile remains the only gameplay
        // owner. A trunk can cover another tree's foot, but not the reverse.
        sealed class ElderWood
        {
            const int W = Zone.Width, H = Zone.Height;
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly List<int> triangles = new();
            readonly Color32[] cells = new Color32[W*H];
            Texture2D sight;
            MeshRenderer view, shoulders;
            Mesh mesh, lowMesh;
            internal Material Lighting => Visible ? material : null;
            Material material;
            Vector2 focus;
            bool sightDirty;
            internal bool GeometryDirty;
            internal bool Visible => shoulders && shoulders.enabled;

            // Some catalog entries have custom foreground art and do not
            // carry the generic loose-item or actor classification.
            internal static bool Protect(Entity owner) => owner != null && !owner.HasTag("Player") &&
                (owner.BlueprintName is "StairsUp" or "StairsDown" || owner.HasTag("Creature")
                 || owner.HasTag("Item") || owner.GetPart<PhysicsPart>()?.Takeable == true);

            // Receivers are recorded alongside the normal full or dirty cell
            // paint. Never read an occupant through fog or rebuild per frame.
            internal void Observe(Zone zone, Vector3Int pos, bool reveal, bool foreground)
            {
                int x = pos.x, y = H-1-pos.y;
                Color32 next = default;
                if (zone.GetCell(x,y) is { IsVisible:true, Explored:true })
                {
                    // R/G protect ground/upper cues. B distinguishes a neighbor
                    // in the root row from raised paving. A controls fog falloff.
                    if (foreground) next.b = 128;
                    var state = zone.TileState.Get(x,y);
                    if (state is { Heat:>0 } or { Charge:>0 } or { CloudTurns:>0 }) reveal = true;
                    var upper = zone.UpperLayout == null ? null : zone.GetCell(x,y,WalkLevel.Upper);
                    if (upper is { IsVisible:true, Explored:true })
                    {
                        next.b = 255;
                        if (Protect(upper.GetTopVisibleObject())) next.g = 255;
                    }
                    if (reveal) next.r = 255;
                    next.a = 255;
                }
                ref var prior = ref cells[pos.y*W+x];
                if (prior.Equals(next)) return;
                prior = next;
                sightDirty = true;
            }

            internal void Clear()
            {
                if (view) view.enabled = shoulders.enabled = false;
                System.Array.Clear(cells, 0, cells.Length);
                sightDirty = GeometryDirty = true;
            }

            void Create(Transform grid)
            {
                sight = new Texture2D(W,H,TextureFormat.RGBA32,false,true) {
                    name = "Trunk visibility", hideFlags = HideFlags.HideAndDontSave,
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                material = new Material(Resources.Load<Shader>("GroveOverhang")) { hideFlags = HideFlags.HideAndDontSave };
                material.SetTexture("_Sight", sight);
                // The first row of wood is behind the crowns rooted next to the
                // elder. Let the moving sprites themselves cover it, including
                // their transparent corners. Higher wood also covers distant eyes.
                shoulders = Layer("Old growth shoulders",AnimatedEntityRenderer.BodySortingOrder+1,out lowMesh);
                view = Layer("Old growth trunks",TrunkOrder,out mesh);
                MeshRenderer Layer(string label,int order,out Mesh buffer)
                {
                    var go = new GameObject(label) { layer = GameplayRenderLayers.WorldLayer };
                    go.transform.SetParent(grid, false);
                    buffer = new Mesh { name = label, hideFlags = HideFlags.HideAndDontSave };
                    buffer.MarkDynamic();
                    go.AddComponent<MeshFilter>().sharedMesh = buffer;
                    var layer = go.AddComponent<MeshRenderer>();
                    layer.sharedMaterial = material;
                    layer.sortingOrder = order;
                    layer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    layer.receiveShadows = false;
                    return layer;
                }
                Focus(new Vector2(-100,-100));
            }

            internal void Focus(Vector2 value)
            {
                if (focus == value) return;
                focus = value;
                material.SetVector("_Focus", value);
            }

            internal void Present(Transform grid, LeafStamp[] stamps, Color tint)
            {
                if (GeometryDirty)
                {
                    GeometryDirty = false;
                    Build(grid,stamps,0,48);
                    if (!view) return;
                    Build(grid,stamps,48,H*24);
                }
                if (!Visible) return;
                material.SetColor("_Tint", tint);
                if (!sightDirty) return;
                sight.SetPixels32(cells);
                sight.Apply(false,false);
                sightDirty = false;
            }

            void Build(Transform grid,LeafStamp[] stamps,int start,int end)
            {
                vertices.Clear();
                uv.Clear();
                triangles.Clear();
                // Zone y increases southward. Submit the farthest first,
                // irrespective of tilemap chunk boundaries or dirty order.
                if (stamps == null) return;
                for (int i=W*(start/24); i<stamps.Length; ++i)
                {
                    var tile = stamps[i].Elder;
                    if (ReferenceEquals(tile,null)) continue;
                    if (!view) Create(grid);
                    Add(tile.sprite,i%W,i/W,start,end);
                }
                if (!view) return;
                var layer = start == 0 ? shoulders : view;
                var buffer = start == 0 ? lowMesh : mesh;
                buffer.Clear();
                layer.enabled = vertices.Count > 0;
                if (!layer.enabled) return;
                buffer.SetVertices(vertices);
                buffer.SetUVs(0,uv);
                buffer.SetTriangles(triangles,0);
            }

            void Add(Sprite sprite, int x, int y, int start, int end)
            {
                var sheet = sprite.texture;
                var rect = sprite.rect;
                if (vertices.Count == 0) material.mainTexture = sheet;
                float left = (x+.5f)*16 - sprite.pivot.x;
                float bottom = (H-1-y)*24;
                int i = vertices.Count;
                void Corner(float dx, float dy)
                {
                    vertices.Add(new Vector3((left+dx)/16, (bottom+dy)/16, 0));
                    uv.Add(new Vector2((rect.x+dx)/sheet.width, (rect.y+dy)/sheet.height));
                }
                float top = Mathf.Min(rect.height, Mathf.Min(end,(y+1)*24));
                float west = Mathf.Max(0,-left), east = Mathf.Min(rect.width,W*16-left);
                Corner(west,start);
                Corner(west,top);
                Corner(east,top);
                Corner(east,start);
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
                triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
            }

            internal void Dispose()
            {
                if (view) PeatWorksPalette.Release(view.gameObject);
                if (shoulders) PeatWorksPalette.Release(shoulders.gameObject);
                PeatWorksPalette.Release(lowMesh);
                PeatWorksPalette.Release(mesh);
                PeatWorksPalette.Release(material);
                PeatWorksPalette.Release(sight);
            }
        }
    }
}
