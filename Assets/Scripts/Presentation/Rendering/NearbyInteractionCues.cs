using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>A quiet rim around nearby actors, containers and gear.
    /// Identifies things worth inspecting, without promising a
    /// specific action.</summary>
    public sealed class NearbyInteractionCues : IDisposable
    {
        const int Radius=2, Width=Radius*2+1;
        readonly Tilemap map;
        readonly Transform parent;
        readonly int layer;
        readonly SpriteRenderer[] slots=new SpriteRenderer[Width*Width];
        readonly EnvironmentSpriteRenderer scenery;
        readonly AnimatedEntityRenderer motion;
        readonly bool[] flipped=new bool[Width*Width];
        static readonly int Box=Shader.PropertyToID("_Box"), Flip=Shader.PropertyToID("_NearbyFacing");
        static readonly int ContourAlpha=Shader.PropertyToID("_ContourAlpha");
        Material outline;
        MaterialPropertyBlock properties;
        Texture2D pixels;
        Sprite mark;
        Material shared;
        public int Count {get; private set;}

        public NearbyInteractionCues(Transform parent,Tilemap tilemap,int layer,
            EnvironmentSpriteRenderer scenery=null,AnimatedEntityRenderer motion=null)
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

        public void Refresh(Entity player,Zone zone)
        {
            if (player==null || !player.HasTag("Player") || !FlatPixelFallbackCatalog.IsCurrentGraph(zone)
                || zone.GetEntityCell(player) is not { } origin
                || !FlatPixelFallbackCatalog.CurrentOwner(zone,origin,player,out _))
            { Clear(); return; }

            if (scenery) scenery.PrepareNearbyBodies(zone);
            int next=0;
            for(int y=origin.Y-Radius;y<=origin.Y+Radius;y++)
            for(int x=origin.X-Radius;x<=origin.X+Radius;x++)
            {
                var cell=zone.GetCell(x,y,origin.Level);
                if (!HasTarget(zone,cell,player,out var owner)) continue;
                Place(next++,zone,cell,owner);
            }
            Trim(next);
        }

        void CreateMaterials()
        {
            var edge=Resources.Load<Shader>("NearbyOutline");
            if (edge && edge.isSupported)
            {
                outline=new Material(edge){name="Nearby rim",hideFlags=HideFlags.DontSave};
                properties=new MaterialPropertyBlock();
            }

            // An item under the player has no visible silhouette. Draw one
            // continuous ellipse behind the player, never a pair of toe marks.
            pixels=new Texture2D(18,24,TextureFormat.RGBA32,false)
                { name="Interaction footing",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave };
            var colors=new Color32[18*24];
            for(int x=0;x<18;x++)
            for(int y=0;y<8;y++)
            {
                float u=(x-8.5f)/8f,v=(y-3.5f)/3f;
                float d=u*u+v*v;
                if(d>=.68f && d<1.31f) colors[x+y*18]=new Color32(167,247,215,143);
                else if(d>=.46f && d<1.6f) colors[x+y*18]=new Color32(6,22,26,83);
            }
            pixels.SetPixels32(colors);pixels.Apply(false,true);
            mark=Sprite.Create(pixels,new Rect(0,0,18,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            mark.name="Nearby interaction";mark.hideFlags=HideFlags.DontSave;
            var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader) shared=new Material(shader){name="Nearby interaction",hideFlags=HideFlags.DontSave};
        }

        void Place(int index,Zone zone,Cell cell,Entity owner)
        {
            var cue=slots[index];
            if (!cue)
            {
                if (!mark) CreateMaterials();
                var go=new GameObject("Nearby interaction"){layer=layer,hideFlags=HideFlags.DontSave};
                go.transform.SetParent(parent,false);
                cue=slots[index]=go.AddComponent<SpriteRenderer>();
            }
            var tile=new Vector3Int(cell.X,Zone.Height-1-cell.Y,0);
            var centre=map ? (map.CellToWorld(tile)+map.CellToWorld(tile+new Vector3Int(1,1,0)))*.5f
                : new Vector3(tile.x+.5f,tile.y*1.5f+.75f);
            if (zone.UpperLayout!=null)
                centre.y+=(owner.HasTag("Creature") && !owner.HasTag("Corpse")
                    ? ArchwayArt.FootHeight(cell) : cell.Level==WalkLevel.Upper ? ArchwayArt.Lift : 0)/16f;
            var actor=motion ? motion.NearbyBody(zone,owner) : null;
            var sprite=actor ? actor.sprite : scenery && cell.GetTopVisibleObject()==owner
                ? scenery.NearbySprite(zone,cell,owner) : null;
            bool rim=outline && sprite && sprite.pixelsPerUnit==16 && !sprite.packed;
            bool flip=actor ? actor.flipX : rim && scenery && scenery.NearbyMirrored(cell,owner,tile);
            var display=rim ? sprite : mark;
            if (cue.sprite!=display || flipped[index]!=flip)
            {
                cue.sprite=display;
                cue.sharedMaterial=rim ? outline : shared;

                flipped[index]=flip;
                if (rim)
                {
                    var rect=actor ? motion.InteractionBounds(sprite) : sprite.rect;
                    // The spinning legs are opaque. Keep a mint edge on them
                    // without outlining each translucent thread in the web.
                    bool web=!actor && scenery && owner.BlueprintName=="GiantSpider"
                        && scenery.SpinningWheel(sprite, rect);
                    properties.SetFloat(ContourAlpha,web ? .99f : .74f);
                    properties.SetVector(Box,new Vector4(rect.x,rect.y,rect.width,rect.height));
                    properties.SetVector(Flip,new Vector4(flip?-1:1,1,0,0));
                }
                cue.SetPropertyBlock(rim ? properties : null);
            }
            int order=!rim ? 2 : ArchwayArt.BehindBank(cell) ? AnimatedEntityRenderer.LowBankOrder : 7;
            if(cue.sortingOrder!=order) cue.sortingOrder=order;
            var pose=rim && actor ? actor.transform : null;
            var rotation=pose ? pose.rotation : Quaternion.identity;
            var scale=pose ? pose.localScale : Vector3.one;
            if (pose) centre=pose.position;
            else if (!actor && scenery)
                centre += scenery.TileActorOffset(owner,cell,out rotation,out scale);
            centre.z=-.44f;
            var view=cue.transform;
            if (!view.position.Equals(centre) || !view.rotation.Equals(rotation))
                view.SetPositionAndRotation(centre,rotation);
            if (!view.localScale.Equals(scale)) view.localScale=scale;
            if (!cue.enabled) cue.enabled=true;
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
            Release(mark);Release(pixels);Release(shared);Release(outline);
        }
    }
}
