using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>A small floating diamond for nearby actors, containers and gear.
    /// They identify things worth inspecting, never grant reach or promise a
    /// specific action. The brighter action brackets already cover one target.</summary>
    public sealed class NearbyInteractionCues : IDisposable
    {
        const int Radius=2, Width=Radius*2+1;
        readonly Tilemap map;
        readonly Transform parent;
        readonly int layer;
        readonly SpriteRenderer[] slots=new SpriteRenderer[Width*Width];
        readonly Vector2Int[] positions=new Vector2Int[Width*Width];
        Texture2D pixels;
        Sprite mark;
        Material shared;
        public int Count {get; private set;}

        public NearbyInteractionCues(Transform parent,Tilemap tilemap,int layer)
        {
            this.parent=parent;
            this.layer=layer;
            map=tilemap;
        }

        // The same visible target as C, including the object beneath the player.
        static bool HasTarget(Zone zone,Cell cell,Entity player)
        {
            if (cell==null || !cell.IsVisible || !cell.Explored || cell.ParentZone!=zone) return false;
            var owner=WorldInteractionSystem.ResolveTarget(cell,player);
            if (owner==null || !FlatPixelFallbackCatalog.CurrentOwner(zone,cell,owner,out _)) return false;
            // Match the equipment pane and physical storage parts. A creature
            // need not speak or disclose its allegiance to count.
            return !owner.HasTag("Player") && (owner.HasTag("Creature") || owner.HasPart<BrainPart>()
                || owner.HasPart<ContainerPart>() || owner.HasPart<LiquidVesselPart>()
                || owner.HasPart<EquippablePart>());
        }

        public void Refresh(Entity player,Zone zone,Cell alreadyMarked)
        {
            if (player==null || !player.HasTag("Player") || !FlatPixelFallbackCatalog.IsCurrentGraph(zone)
                || zone.GetEntityCell(player) is not { } origin
                || !FlatPixelFallbackCatalog.CurrentOwner(zone,origin,player,out _))
            { Clear(); return; }

            int next=0;
            for(int y=origin.Y-Radius;y<=origin.Y+Radius;y++)
            for(int x=origin.X-Radius;x<=origin.X+Radius;x++)
            {
                var cell=zone.GetCell(x,y);
                if (cell==alreadyMarked || !HasTarget(zone,cell,player)) continue;
                Place(next++,x,y);
            }
            Trim(next);
        }

        void CreateMark()
        {
            pixels=new Texture2D(16,24,TextureFormat.RGBA32,false)
                { name="Interaction footlights",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave };
            var colors=new Color32[16*24];
            // A single hollow UI symbol, inset in the same upper corner of
            // every cell. Leave the feet clear and never paint into the row
            // above, even when two creatures stand one behind the other.
            var edge=new Color32(7,20,25,183);
            var glint=new Color32(174,249,224,200);
            for(int y=-3;y<=3;y++)
            for(int x=-3;x<=3;x++)
            {
                int radius=Math.Abs(x)+Math.Abs(y);
                if (radius>3 || radius==0) continue;
                colors[12+x+(20+y)*16]=radius==2 ? glint : edge;
            }
            pixels.SetPixels32(colors);pixels.Apply(false,true);
            mark=Sprite.Create(pixels,new Rect(0,0,16,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            mark.name="Nearby interaction";mark.hideFlags=HideFlags.DontSave;
            var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader) shared=new Material(shader){name="Nearby interaction",hideFlags=HideFlags.DontSave};
        }

        void Place(int index,int x,int y)
        {
            var point=new Vector2Int(x,y);
            var cue=slots[index];
            if (!cue)
            {
                if (!mark) CreateMark();
                var go=new GameObject("Nearby interaction"){layer=layer,hideFlags=HideFlags.DontSave};
                go.transform.SetParent(parent,false);
                cue=slots[index]=go.AddComponent<SpriteRenderer>();
                cue.sortingOrder=7;
                if (shared) cue.sharedMaterial=shared;
                cue.sprite=mark;
            }
            else if (cue.enabled && positions[index]==point) return;
            positions[index]=point;
            var tile=new Vector3Int(x,Zone.Height-1-y,0);
            var centre=map ? (map.CellToWorld(tile)+map.CellToWorld(tile+new Vector3Int(1,1,0)))*.5f
                : new Vector3(tile.x+.5f,tile.y+.75f);
            centre.z=-.44f;
            cue.transform.position=centre;
            cue.enabled=true;
        }

        void Trim(int next)
        {
            for(int i=next;i<Count;i++) if (slots[i]) slots[i].enabled=false;
            Count=next;
        }
        public void Clear() => Trim(0);
        static void Release(Object item)
        {
            if (!item) return;
            if (Application.isPlaying) Object.Destroy(item); else Object.DestroyImmediate(item);
        }
        public void Dispose()
        {
            Clear();
            foreach (var cue in slots) if (cue) Release(cue.gameObject);
            Release(mark);Release(pixels);Release(shared);
        }
    }
}
