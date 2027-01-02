using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Storylets;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Evaluate offers on a cadence. Recheck the visible body and fit the pin
    /// around the current scene every frame, after movement and combat text.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class FlatQuestCueLayer : MonoBehaviour
    {
        public const int CadenceFrames = 15;
        public const int SortingOrder = EnvironmentSpriteRenderer.TrunkOrder + 2;
        const float Pixel = 1f/16f, BodyHeightUnits = 24*Pixel;

        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        readonly List<(Entity owner, Sprite pin)> offers = new List<(Entity, Sprite)>();
        Tilemap world;
        Func<Zone> zoneSource;
        Func<bool> activeSource;
        AnimatedEntityRenderer actors;
        AsciiFxRenderer effects;
        Zone observed;
        Entity player;
        Sprite available, active, smallOffer, smallActive;
        Texture2D sheet;
        Material material;
        int frame, shown;

        public int ShownCount => shown;

        public void Init(Tilemap worldTilemap, Func<Zone> zone, Func<bool> isActive,
            AnimatedEntityRenderer motion = null, AsciiFxRenderer readouts = null)
        {
            world = worldTilemap; zoneSource = zone; activeSource = isActive;
            actors = motion; effects = readouts;
            BuildPins();
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader != null) material = new Material(shader) { name = "Flat quest cues (Runtime)", hideFlags = HideFlags.DontSave };
        }

        void LateUpdate() => Sync(false);

        void OnDisable() => Clear();

        void Clear()
        {
            observed = null; player = null;
            offers.Clear();
            HideFrom(0);
        }

        public void Sync(bool force)
        {
            var zone = zoneSource?.Invoke();
            if (zone == null || activeSource?.Invoke() != true || !FlatPixelFallbackCatalog.IsCurrentGraph(zone))
            {
                Clear();
                return;
            }

            if (force || observed != zone || ++frame >= CadenceFrames)
            {
                frame = 0;
                observed = zone;
                offers.Clear();
                player = null;
                foreach (var e in zone.GetReadOnlyEntities())
                    if (e != null && e.HasTag("Player")) { player = e; break; }

                if (player != null)
                    foreach (var e in zone.GetReadOnlyEntities())
                    {
                        if (e == null || e == player || !e.HasTag("Creature") || Body(zone,e) == null) continue;
                        var state = QuestCueStateQuery.Evaluate(e, zone, player);
                        if (state != QuestCueState.None)
                            offers.Add((e,state == QuestCueState.Available ? available : active));
                    }
            }

            int count = 0;
            if (player != null && player.SpatialZone == zone && player.HasTag("Player"))
                foreach (var (owner,pin) in offers)
                {
                    var cell = Body(zone,owner);
                    if (cell != null) Place(count++,pin,zone,cell,owner);
                }
            HideFrom(count);
        }

        void HideFrom(int count)
        {
            for (int i = count; i < shown; i++) pool[i].enabled = false;
            shown = count;
        }

        static Cell Body(Zone zone, Entity owner)
        {
            var c = zone.GetEntityCell(owner);
            if (c == null || !c.IsVisible || !c.Explored || !owner.HasTag("Creature")
                || !FlatPixelFallbackCatalog.CurrentOwner(zone,c,owner,out _)
                || c.GetTopVisibleObject() != owner || CombatSystem.IsDeathHandled(owner)
                || (owner.GetStat("Hitpoints") != null && owner.GetStatValue("Hitpoints") <= 0)) return null;
            return c;
        }

        bool Free(Zone zone, int x, int y, Entity owner)
        {
            var c = zone.GetCell(x,y);
            // Unknown space is always unavailable. Never inspect or reveal
            // the contents of a hidden neighbor through a change of position.
            if (c == null || !c.IsVisible || !c.Explored || effects?.HasReadoutAt(zone,x,y) == true)
                return false;
            var top = c.GetTopVisibleObject();
            if (top != null && (!top.HasTag("Terrain") || top.HasTag("Wall")
                || top.GetPart<RenderPart>().RenderLayer > 1)) return false;
            return !PeatWorksRelief.CoversLandmark(zone,x,y)
                && (!actors || !actors.HasDisclosedMovingBodyAt(zone,x,y,owner));
        }

        // A host walking under a scale beam or a low slung tent edge
        // should not acquire a gold "cup" at eye level. Slide the pin
        // along the nearest disclosed edge of clear sky. Both the corner
        // and the shoulder below it must be free, including moving people.
        // Keep the ordinary fallback in crowds, at stairs and on diagonals.
        internal bool CampPin(Zone zone,Entity owner,int x,int y,Vector3 feet,float height,
            Vector3 half,ref Vector3 anchor)
        {
            if(zone.ZoneID is not (WellmeetCompositionPlan.ZoneID or FirstTentCompositionPlan.ZoneID)
                || Mathf.Abs(anchor.y-feet.y)>.001f || !BeatingRelief.HasShelters(zone))return false;
            float travel=anchor.x-feet.x;
            if(Mathf.Abs(travel)>1+Pixel)return false;
            float shift=0;
            if(Free(zone,x,y-1,owner))
            {
                // Center it over the moving head, constraining the edge
                // touching the cell just left until there is room for it.
                if(Mathf.Abs(travel)+half.x>.5f && !Free(zone,x+Math.Sign(travel),y-1,owner))
                    shift=Mathf.Sign(travel)*(.5f-half.x)-travel;
            }
            else
            {
                int side=Mathf.Abs(travel)>Pixel?Math.Sign(travel):
                    owner.GetPart<RenderPart>().VisualFacing==EntityVisualFacing.West?1:-1;
                bool Clear(int dx)=>Free(zone,x+dx,y-1,owner) && Free(zone,x+dx,y,owner);
                if(!Clear(side))
                {
                    if(Mathf.Abs(travel)>Pixel || !Clear(-side))return false;
                    side=-side;
                }
                shift=side*Mathf.Max(0,.5f+half.x-side*travel);
            }
            anchor.x+=shift;
            anchor.y+=height+half.y+Pixel-Mathf.Min(5*Pixel,Mathf.Abs(shift)*.4f);
            return true;
        }

        // During a stride the interpolated head can cross a corner before
        // its feet. Test the actual badge rectangle against disclosed cells.
        // Preserve the small fallback where a neighbour or its readout wins.
        internal bool OpenPin(Zone zone,Entity owner,int x,int y,Vector3 feet,float height,
            Vector3 half,Vector3 anchor)
        {
            if(height<=0 || zone.ZoneID!=DrownedLedgerCompositionPlan.ZoneID ||
                PeatWorksRelief.TownAt(zone)!=TownStyle.DrownedLedger)return false;
            float dx=anchor.x-feet.x+.5f,dy=anchor.y-feet.y+height+Pixel;
            if(Mathf.Abs(dx-.5f)>1+Pixel || Mathf.Abs(dy-height-Pixel)>height+Pixel)return false;
            int l=Mathf.FloorToInt(dx-half.x),r=Mathf.CeilToInt(dx+half.x);
            int low=Mathf.FloorToInt(dy/height),high=Mathf.CeilToInt((dy+2*half.y)/height);
            for(int j=low;j<high;j++)
            for(int i=l;i<r;i++)
            {
                if(i==0 && j==0)
                {
                    if(Body(zone,owner)!=zone.GetCell(x,y) || effects?.HasReadoutAt(zone,x,y)==true)return false;
                }
                else if(!Free(zone,x+i,y-j,owner))return false;
            }
            return true;
        }

        void Place(int index, Sprite pin, Zone zone, Cell cell, Entity owner)
        {
            if (pool.Count <= index)
            {
                var go = new GameObject("QuestCue") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                go.layer = gameObject.layer;
                var r = go.AddComponent<SpriteRenderer>();
                r.sortingOrder = SortingOrder;
                if (material != null) r.sharedMaterial = material;
                pool.Add(r);
            }
            var cue = pool[index];
            int x = cell.X, y = cell.Y;
            var at = new Vector3Int(x,Zone.Height - 1 - y,0);
            var feet = new Vector3(x+.5f,at.y,0);
            float height = BodyHeightUnits;
            if (world)
            {
                var origin = world.CellToWorld(at);
                feet = (world.CellToWorld(at+Vector3Int.right)+origin)*.5f;
                height = (world.CellToWorld(at+Vector3Int.up)-origin).y;
            }
            Vector3 anchor = default;
            bool walking = actors && actors.TryGetWalkingAnchor(zone,owner,out anchor);
            if (!walking) anchor = feet;
            if (!CampPin(zone,owner,x,y,feet,height,pin.bounds.extents,ref anchor))
            {
                if (walking?OpenPin(zone,owner,x,y,feet,height,pin.bounds.extents,anchor):Free(zone,x,y-1,owner))
                    anchor.y += height+pin.bounds.extents.y+Pixel;
                else
                {
                    // Borrow only the near half of a free neighbor. In a crowd,
                    // use a smaller badge against the brim, clear of the face.
                    if (!walking && Free(zone,x+1,y,owner)) anchor.x += 10*Pixel;
                    else if (!walking && Free(zone,x-1,y,owner)) anchor.x -= 10*Pixel;
                    else
                    {
                        pin = pin==available ? smallOffer : smallActive;
                        anchor.x += .5f-pin.bounds.extents.x;
                    }
                    anchor.y += height-pin.bounds.extents.y-Pixel;
                }
            }
            if (cue.sprite != pin) cue.sprite = pin;
            anchor.z = -y*.001f-.5f;
            cue.transform.position = anchor;
            if (!cue.enabled) cue.enabled = true;
        }

        // One small point-filtered sheet. A pointed gold exclamation marks
        // an offer, a shorter blue speech bubble marks unfinished work.
        void BuildPins()
        {
            sheet = new Texture2D(32,11,TextureFormat.RGBA32,false) {
                name="Field quest pins", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave };
            sheet.SetPixels32(new Color32[32*11]);
            available = Pin("quest_cue_available",0,new[]{
                ".######.", "#gggggg#", "#gywwyg#", "#gywwyg#", "#gywwyg#", "#gyyyyg#",
                "#gywwyg#", ".#gggg#.", "..#gg#..", "...##..." });
            active = Pin("quest_cue_active",8,new[]{
                ".#######.", "#aaaaaaa#", "#attttta#", "#awtwtwa#",
                "#attttta#", ".#aaa###.", "..#a#....", "...#....." });
            smallOffer = Pin("quest_cue_available_tight",17,new[]{
                ".###.", "#gwg#", "#gwg#", "#gwg#", "#gyg#", "#gwg#", ".#g#.", "..#.." });
            smallActive = Pin("quest_cue_active_tight",22,new[]{
                ".#####.", "#aaaaa#", "#twtwt#", "#aaaaa#", ".#a###.", "..#...." });
            sheet.Apply(false,true);
        }

        Sprite Pin(string label,int left,string[] rows)
        {
            int width=rows[0].Length;
            for (int y=0;y<rows.Length;y++)
            for (int x=0;x<width;x++)
            {
                if (rows[y][x]=='.') continue;
                Color32 c=rows[y][x] switch {
                    'g'=>new Color32(235,165,45,255), 'y'=>new Color32(57,28,42,255),
                    'w'=>new Color32(255,252,206,255), 'a'=>new Color32(102,221,201,255),
                    't'=>new Color32(20,63,80,255), _=>new Color32(25,16,31,255) };
                sheet.SetPixel(left+x,rows.Length-1-y,c);
            }
            var pin=Sprite.Create(sheet,new Rect(left,0,width,rows.Length),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            pin.name=label;
            pin.hideFlags=HideFlags.HideAndDontSave;
            return pin;
        }

        void OnDestroy()
        {
            foreach (var r in pool) if (r != null) DestroyImmediate(r.gameObject);
            pool.Clear();
            if (available) DestroyImmediate(available);
            if (active) DestroyImmediate(active);
            if (smallOffer) DestroyImmediate(smallOffer);
            if (smallActive) DestroyImmediate(smallActive);
            if (sheet) DestroyImmediate(sheet);
            if (material) DestroyImmediate(material);
        }
    }
}
