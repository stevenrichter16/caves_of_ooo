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
        readonly EnvironmentSpriteRenderer scenery;
        readonly AnimatedEntityRenderer motion;
        Material edge;
        MaterialPropertyBlock block;
        public static int Style=0;
        Sprite ring;Texture2D ripple;
        Texture2D pixels;
        Sprite mark;
        Material shared;
        public int Count {get; private set;}

        public NearbyInteractionCues(Transform parent,Tilemap tilemap,int layer, EnvironmentSpriteRenderer scenery=null,AnimatedEntityRenderer motion=null)
        {
            this.parent=parent;
            this.layer=layer;
            map=tilemap;
            this.scenery=scenery;
            this.motion=motion;
        }

        // The same visible target as C, including the object beneath the player.
        static bool HasTarget(Zone zone,Cell cell,Entity player,out Entity owner)
        {
            owner=null;
            if (cell==null || !cell.IsVisible || !cell.Explored || cell.ParentZone!=zone) return false;
            owner=WorldInteractionSystem.ResolveTarget(cell,player);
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
                if (cell==alreadyMarked || !HasTarget(zone,cell,player,out var owner)) continue;
                Place(next++,x,y,zone,owner);
            }
            Trim(next);
        }

        void CreateMark()
        {
            pixels=new Texture2D(16,24,TextureFormat.RGBA32,false)
                { name="Interaction footlights",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave };
            var colors=new Color32[16*24];
            var border=new Color32(4,15,24,174);
            var mint=new Color32(179,249,223,161);
            for(int x=3;x<=12;x++)
            {
                colors[x+21*16]=border;
                colors[x+22*16]=(x==3||x==12)?border:mint;
                colors[x+23*16]=border;
            }
            pixels.SetPixels32(colors);pixels.Apply(false,true);
            mark=Sprite.Create(pixels,new Rect(0,0,16,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            mark.name="Nearby interaction";mark.hideFlags=HideFlags.DontSave;
            var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader) shared=new Material(shader){name="Nearby interaction",hideFlags=HideFlags.DontSave};
        }

        void Place(int index,int x,int y,Zone zone,Entity owner)
        {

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

            var tile=new Vector3Int(x,Zone.Height-1-y,0);
            var centre=map ? (map.CellToWorld(tile)+map.CellToWorld(tile+new Vector3Int(1,1,0)))*.5f
                : new Vector3(tile.x+.5f,tile.y+.75f);
            centre.z=-.44f;
            cue.transform.SetPositionAndRotation(centre,Quaternion.identity);
            cue.transform.localScale=Vector3.one;
            cue.sortingOrder=7;
            cue.sprite=mark;
            cue.sharedMaterial=shared;
            if(Style==1)
            {
                if(!ring)
                {
                    ripple=new Texture2D(20,24,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                    var c=new Color32[480];
                    for(int a=0;a<20;a++) for(int b=0;b<8;b++)
                    {
                        float u=(a-9.5f)/9f,v=(b-3.5f)/3f;
                        float k=u*u+v*v;
                        if(k>=.68f && k<1.31f) c[a+b*20]=new Color32(167,247,215,144);
                        else if(k>=.46f && k<1.6f) c[a+b*20]=new Color32(6,22,26,83);
                    }
                    ripple.SetPixels32(c);ripple.Apply();
                    ring=Sprite.Create(ripple,new Rect(0,0,20,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
                }
                cue.sprite=ring;
                cue.sortingOrder=2;
            }
            else if(Style==0 && scenery && zone.GetEntityCell(owner)==zone.GetCell(x,y) && zone.GetCell(x,y).GetTopVisibleObject()==owner)
            {
                var actor=motion?motion.CueBody(zone,owner):null;
                var body=actor?actor.sprite:scenery.CueSprite(tile);
                if(body && body.pixelsPerUnit==16)
                {
                    if(!edge) edge=new Material(Resources.Load<Shader>("NearbyOutline"));
                    block??=new MaterialPropertyBlock();
                    var rect=body.rect;
                    block.SetVector("_Box",new Vector4(rect.x,rect.y,rect.width,rect.height));
                    block.SetVector("_Flip",new Vector4(actor&&actor.flipX?-1:1,1,0,0));
                    cue.sprite=body;cue.sharedMaterial=edge;
                    cue.SetPropertyBlock(block);
                    if(actor)
                    {
                       var tr=actor.transform;
                       cue.transform.SetPositionAndRotation(tr.position,tr.rotation);
                       cue.transform.localScale=tr.localScale;
                    }
                }
            }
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
            Release(ring);Release(ripple);Release(edge);Release(mark);Release(pixels);Release(shared);
        }
    }
}

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        internal SpriteRenderer CueBody(Zone zone,Entity owner)
            => zone==_zone && _views.TryGetValue(owner,out var v) && v.Flat && ValidFlatView(v)
               && v.Body && v.Body.enabled && v.Body.gameObject.activeInHierarchy?v.Body:null;
    }
}
