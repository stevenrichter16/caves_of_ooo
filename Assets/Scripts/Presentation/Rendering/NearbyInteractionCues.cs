using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>A low contour on visible neighbors, including diagonals.
    /// Expresses position only. The action picker decides what can be done.</summary>
    public sealed partial class NearbyInteractionCues : IDisposable
    {
        const int Width=3;
        readonly Tilemap map;
        readonly Transform parent;
        readonly int layer;
        readonly SpriteRenderer[] slots=new SpriteRenderer[Width*Width];
        readonly EnvironmentSpriteRenderer scenery;
        readonly AnimatedEntityRenderer motion;
        readonly bool[] flipped=new bool[Width*Width];
        Contact[] previous=new Contact[Width*Width], current=new Contact[Width*Width];
        readonly Vector4[] profiles=new Vector4[Width*Width], joins=new Vector4[Width*Width];
        static readonly int Profile=Shader.PropertyToID("_Profile"), EdgesId=Shader.PropertyToID("_Edges");
        static readonly int Box=Shader.PropertyToID("_Box"), Flip=Shader.PropertyToID("_Flip");
        static readonly int ContourAlpha=Shader.PropertyToID("_ContourAlpha");
        bool woven;
        Material outline;
        MaterialPropertyBlock properties;
        Texture2D pixels;
        Sprite mark,foot;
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
        static bool UnderfootTarget(Zone zone,Cell cell,Entity player,out Entity owner)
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
                || !Disclosed(zone,origin) || !FlatPixelFallbackCatalog.CurrentOwner(zone,origin,player,out _))
            { Clear(); return; }

            if (scenery) scenery.PrepareNearbyBodies(zone);
            bool moving=motion && motion.BeforePlant(player,0);
            woven=false;
            RefreshContacts(player,zone,origin,moving,scenery && scenery.DrawingOpenFlats);
            if (woven && scenery && outline) scenery.ApplyClothWind(outline);
        }

        // A dry stalk which borders both ends of the stride must not blink
        // off and on. Carry only the same previously drawn contact, after
        // rechecking visibility, level and the live owner. Newly adjacent
        // objects still wait for the planted foot.
        bool WasShown(in Contact contact)
        {
            for(int i=0;i<Count;i++)
                if (previous[i].Cell==contact.Cell && previous[i].Owner==contact.Owner &&
                    previous[i].Kind==contact.Kind) return true;
            return false;
        }

        internal void RefreshContacts(Entity player,Zone zone,Cell origin,bool moving,bool flats)
        {
            int next=0;
            for (int y=origin.Y-1; y<=origin.Y+1; y++)
            for (int x=origin.X-1; x<=origin.X+1; x++)
            {
                bool between=moving && (x!=origin.X || y!=origin.Y);
                if (between && (!flats || Count==0)) continue;
                if (!TryContact(zone,origin,player,x,y,out var contact)) continue;
                if (between && !WasShown(in contact)) continue;
                if (flats) current[next]=contact;
                Place(next++,zone,origin,in contact);
            }
            if(Count>0) Array.Clear(previous,0,Count);
            (previous,current)=(current,previous);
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
            const int stride=34;
            pixels=new Texture2D(stride,24,TextureFormat.RGBA32,false)
                { name="Interaction footing",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave };
            var colors=new Color32[stride*24];
            for(int x=0;x<18;x++)
            for(int y=0;y<8;y++)
            {
                float u=(x-8.5f)/8f,v=(y-3.5f)/3f;
                float d=u*u+v*v;
                if(d>=.68f && d<1.31f) colors[x+y*stride]=new Color32(167,247,215,143);
                else if(d>=.46f && d<1.6f) colors[x+y*stride]=new Color32(6,22,26,83);
            }
            // A glyph, packed sprite or missing body still gets a short
            // contact at its feet. Do not outline a rectangular tile.
            for (int x=0;x<10;x++)
            {
                bool end=x==0 || x==9;
                int index=21+x+(end ? 3 : 2)*stride;
                colors[index]=new Color32(123,232,186,end ? (byte)79 : (byte)139);
                colors[index-stride]=new Color32(6,22,26,83);
            }
            pixels.SetPixels32(colors);pixels.Apply(false,true);
            mark=Sprite.Create(pixels,new Rect(0,0,18,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            foot=Sprite.Create(pixels,new Rect(18,0,16,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            foot.name="Adjacent footing";foot.hideFlags=HideFlags.DontSave;
            mark.name="Nearby interaction";mark.hideFlags=HideFlags.DontSave;
            var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader) shared=new Material(shader){name="Nearby interaction",hideFlags=HideFlags.DontSave};
        }

        void Place(int index,Zone zone,Cell origin,in Contact contact)
        {
            var cell=contact.Cell;
            var owner=contact.Owner;
            var shape=contact.Kind;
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
            var edges=Edges(zone,in contact);
            if (shape==Shape.Tread)
            {
                // FrontSteps starts four pixels inside the tile above
                // Threshold. Meet the lowest riser instead of its shadow.
                int rise=cell.Level==WalkLevel.Upper ? ArchwayArt.Lift
                    : edges.y<0 ? 24+2 : ArchwayArt.FootHeight(cell);
                centre.y+=rise/16f;
            }
            else if (zone.UpperLayout!=null && shape!=Shape.Bank)
                centre.y+=(owner?.HasTag("Creature")==true && !owner.HasTag("Corpse")
                    ? ArchwayArt.FootHeight(cell) : cell.Level==WalkLevel.Upper ? ArchwayArt.Lift : 0)/16f;

            // Follow the submitted body at its anchor. A footprint extending
            // into the ring must never light up a distant anchor through fog.
            bool anchored=owner!=null && shape!=Shape.Underfoot && zone.GetEntityCell(owner)==cell;
            var actor=anchored && motion ? motion.NearbyBody(zone,owner) : null;
            Sprite sprite=null;
            if (actor) sprite=actor.sprite;
            else if (shape is Shape.Shore or Shape.Tread) sprite=foot;
            else if (shape==Shape.Bank && scenery) sprite=scenery.NearbyBank(zone,cell);
            else if (anchored && scenery && cell.GetTopVisibleObject()==owner)
            {
                if (shape==Shape.Tree && (sprite=scenery.NearbyRoots(zone,cell)))
                    shape=Shape.Roots;
                else sprite=scenery.NearbySprite(zone,cell,owner);
            }

            if (shape==Shape.Body && owner?.BlueprintName=="BrinePool" && scenery &&
                scenery.NearbyBrine(tile,sprite) is { } water)
            {
                shape=Shape.Brine;
                int mask=water.Joins;
                edges=new Vector4((mask>>3)&1,(mask>>1)&1,mask&1,(mask>>2)&1);
            }
            if (shape==Shape.Body && !actor && scenery && scenery.DesertStroke(sprite)) shape=Shape.Striking;
            if (shape==Shape.Body && !actor && scenery && sprite && owner?.BlueprintName=="LooseEndFixture" &&
                scenery.IsWovenHem(zone,cell))
            {
                shape=Shape.Weft;
                edges=new Vector4(cell.X*16,(Zone.Height-1-cell.Y)*24,0,0);
                woven=true;
            }
            bool rim=outline && sprite && sprite.pixelsPerUnit==16 && !sprite.packed;
            bool flip=actor && actor.flipX;
            var display=rim ? sprite : shape==Shape.Underfoot ? mark : foot;
            bool plant=shape is Shape.Tree or Shape.Roots or Shape.Wall ||
                owner!=null && owner.HasTag("Vegetation") && !owner.HasTag("Creature");
            var profile=new Vector4((int)shape,origin.X-cell.X,origin.Y-cell.Y,plant?1:0);
            if (cue.sprite!=display || flipped[index]!=flip || profiles[index]!=profile || joins[index]!=edges)
            {
                joins[index]=edges;
                profiles[index]=profile;
                cue.sprite=display;
                cue.sharedMaterial=rim ? outline : shared;

                flipped[index]=flip;
                if (rim)
                {
                    var rect=actor ? motion.InteractionBounds(sprite) : sprite.rect;
                    // The spinning legs are opaque. Keep a mint edge on them
                    // without outlining each translucent thread in the web.
                    bool web=!actor && scenery && owner?.BlueprintName=="GiantSpider"
                        && scenery.SpinningWheel(sprite, rect);
                    properties.SetFloat(ContourAlpha,web ? .99f : plant ? .84f : .74f);
                    properties.SetVector(Profile,profile);
                    properties.SetVector(EdgesId,edges);
                    properties.SetVector(Box,new Vector4(rect.x,rect.y,rect.width,rect.height));
                    properties.SetVector(Flip,new Vector4(flip?-1:1,1,0,0));
                }
                cue.SetPropertyBlock(rim ? properties : null);
            }
            // A plant on the upper floor must not draw over the player's face.
            int order=shape==Shape.Underfoot ? 2 : shape==Shape.Roots ? EnvironmentSpriteRenderer.TrunkOrder+1
                : shape==Shape.Bank && ArchwayArt.BehindBank(origin) ? AnimatedEntityRenderer.LowBankOrder-1
                : ArchwayArt.BehindBank(cell) ? AnimatedEntityRenderer.LowBankOrder
                : actor ? AnimatedEntityRenderer.BodySortingOrder+1 : AnimatedEntityRenderer.BodySortingOrder-1;
            if(cue.sortingOrder!=order) cue.sortingOrder=order;
            var pose=rim && actor ? actor.transform : null;
            var rotation=pose ? pose.rotation : Quaternion.identity;
            var scale=pose ? pose.localScale : Vector3.one;
            if (pose) centre=pose.position;
            else if (!actor && anchored && scenery)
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
        public void Clear()
        {
            if(Count>0) Array.Clear(previous,0,Count);
            Trim(0);
        }
        static void Release(Object item)
        {
            if (!item) return;
            if (Application.isPlaying) Object.Destroy(item); else Object.DestroyImmediate(item);
        }
        public void Dispose()
        {
            Clear();
            foreach (var cue in slots) if (cue) Release(cue.gameObject);
            Release(foot);Release(mark);Release(pixels);Release(shared);Release(outline);
        }
    }
}
