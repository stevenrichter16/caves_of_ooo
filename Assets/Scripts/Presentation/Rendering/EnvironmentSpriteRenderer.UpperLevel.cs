using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        private Zone upperZone;
        private ArchwayArt upperArt;
        private Tilemap masonry, streetSteps, upperObjects, upperLids, upperShadows, upperCrowns;

        internal Sprite NearbyBank(Zone zone, Cell cell)
        {
            if (zone!=upperZone || !masonry || !cell.IsFoundation) return null;
            var pos=new Vector3Int(cell.X,Zone.Height-1-cell.Y,0);
            var piece=masonry.GetSprite(pos);
            return !piece && upperArt.Desert && upperCrowns ? upperCrowns.GetSprite(pos) : piece;
        }
        private Tile upperShade;
        private bool cutaway;
        private bool RaisedCourt => upperArt.Desert && upperZone.HasPortico;
        private Material groveBank, fenBridge;
        private Vector2 bridgeFocus;
        internal Material DesertMasonry(Zone zone)
            => upperZone==zone && upperArt?.Desert==true ? groveBank : null;
        private Vector2 bankFocus, awningFocus;
        private static readonly int BankFeet=Shader.PropertyToID("_Feet");
        private static readonly int WetShelf=Shader.PropertyToID("_WetShelf");
        private float shelfLight;
        private int upperLightStep = -1;
        private static readonly int CourtFog=Shader.PropertyToID("_CourtFog");

        // Structural owners and actors can share a cell. Sort local building
        // layers together between the platform and the character sprites.
        private GameObject buildingRoot;
        private Tilemap planks,roofing,damage;
        private readonly HashSet<Vector3Int> buildingCells=new HashSet<Vector3Int>();

        private void BeginBuildingLayers()
        {
            buildingRoot=new GameObject("Upper building blocks");
            buildingRoot.layer=GameplayRenderLayers.WorldLayer;
            buildingRoot.transform.SetParent(_overlayTilemap.transform.parent,false);
            var group=buildingRoot.AddComponent<UnityEngine.Rendering.SortingGroup>();
            group.sortingOrder=OverlaySortingOrder+2;
            Tilemap Layer(string name,int order)
            {
                var map=LeafLayer(name,order);
                map.transform.SetParent(buildingRoot.transform,false);
                map.transform.localPosition=Vector3.up*(ArchwayArt.Lift/16f);
                return map;
            }
            planks=Layer("Boards and masonry",0);
            roofing=Layer("Interior cover",1);
            damage=Layer("Masonry damage",2);
        }

        private void EndBuildingLayers()
        {
            if(!buildingRoot)return;
            buildingRoot.SetActive(false);
            if(Application.isPlaying)Destroy(buildingRoot);else DestroyImmediate(buildingRoot);
            buildingRoot=null;
            buildingCells.Clear();
            planks=roofing=damage=null;
        }

        private void DrawBuilding(Cell deck,Vector3Int pos,Color tint,ref Entity owner)
        {
            var layers=upperArt.BuildingAt(deck);
            var wall=layers.Wall ? _peatWorks?.RoomWall(deck) : null;
            var leaf=deck?.Objects.Find(e=>e.BlueprintName=="VillageDoor" && e.GetPart<RenderPart>() is {Visible:true});
            var door=leaf?.GetPart<DoorPart>() is DoorPart hinge ? _flatPixelGreybox?.RoomDoor(hinge) : null;
            if(door && owner==leaf || owner?.BlueprintName is "StoneWall" or "Rubble" ||
                BuildingBlocks.Flooring(owner)!=BuildingBlocks.Deck.None ||
                BuildingBlocks.Roofing(owner)!=BuildingBlocks.Roof.None)owner=null;
            if(wall || door || layers.Floor || layers.Overhead || layers.Damage)
                buildingCells.Add(pos);
            else if(!buildingCells.Remove(pos))return;
            // Town stone already has a time-of-day palette.
            PutUpper(planks,pos,wall ?? door ?? layers.Floor,wall ? Color.white : tint);
            PutUpper(roofing,pos,layers.Overhead,tint);
            PutUpper(damage,pos,layers.Damage,tint);
        }

        private void BeginUpperFloor(Zone zone)
        {
            if (zone?.UpperLayout==null) zone=null;
            if (zone==upperZone && (zone==null || (upperArt.Style==ArchwayArt.PlatformSetting &&
                (!zone.HasHoneyBank || upperArt.HoneyStyle==ArchwayArt.HoneySetting)))) return;
            DisposeUpperFloor();
            if (zone==null) return;
            upperZone=zone;
            upperArt=new ArchwayArt(zone);
            if(zone.HasBuildingBlocks)BeginBuildingLayers();
            // Projected paving extends north of the cell that owns it.
            // Ground fog must not erase a remembered flight, or paint a
            // stripe of low road across an explored court. Keep the deck
            // above that veil and below the bodies and loose provisions.
            masonry=LeafLayer("Raised masonry",OverlaySortingOrder+(RaisedCourt ? 2 : 1));
            bool grove=(zone.HasLoamyard || zone.HasSpringwell || zone.HasMossreach || zone.HasSporewalk) &&
                !zone.HasSupplyYard;
            if ((grove || upperArt.Desert) && upperArt.Style==PlatformArtMode.Original &&
                Resources.Load<Shader>(upperArt.Desert ? "BeatingBank" : "GroveBank") is { } bankShader)
            {
                groveBank=new Material(bankShader){hideFlags=HideFlags.HideAndDontSave};
                if(upperArt.Desert) groveBank.SetFloat("_SliceHeight",upperArt.SliceHeight);
                if(upperArt.Desert && zone.HasWaystation) groveBank.SetFloat("_Station",1);
                groveBank.SetMatrix("_WorldToMap",masonry.transform.parent.worldToLocalMatrix);
                bankFocus=awningFocus=new Vector2(-100,-100);
                masonry.GetComponent<TilemapRenderer>().sharedMaterial=groveBank;
            }
            if (PaintingFen && (zone.HasCauseway || zone.HasCopseWalk || zone.HasPeatRim) &&
                upperArt.Style==PlatformArtMode.Original && Resources.Load<Shader>("SoddenBridge") is { } bridge)
            {
                fenBridge = new Material(bridge) { hideFlags = HideFlags.HideAndDontSave };
                fenBridge.SetTexture("_FenBank",shores.Bank);
                fenBridge.SetMatrix("_WorldToMap",masonry.transform.parent.worldToLocalMatrix);
                bridgeFocus = new Vector2(-100,-100);
                shelfLight = -1f;
                masonry.GetComponent<TilemapRenderer>().sharedMaterial=fenBridge;
            }
            // A standing creature at a stair foot belongs above its treads.
            // Keep the vault itself in front of brush on the low street behind.
            streetSteps=LeafLayer("Street steps",OverlaySortingOrder-1);
            if(upperArt.Desert)
            {
                // Only the real flight crosses behind the body on its
                // ground tread. Keep uncut walls on the original layer.
                upperCrowns=LeafLayer("Stair returns",OverlaySortingOrder-1);
                if(groveBank)upperCrowns.GetComponent<TilemapRenderer>().sharedMaterial=groveBank;
            }
            else if(upperArt.Crowns.Count!=0)
            {
                upperCrowns=LeafLayer("Platform crests",OverlaySortingOrder+1);
                upperCrowns.transform.localPosition=Vector3.up*3f;
            }
            var shade=Resources.Load<Sprite>("Sprites/Actors/actor_shadow");
            if(shade) upperShade=upperArt.Icon(shade);
            bool behindWalkers=grove || (PaintingFen && zone.HasPeatRim);
            upperObjects=LeafLayer("Upper occupants",AnimatedEntityRenderer.BodySortingOrder-(behindWalkers ? 1 : 0));
            upperObjects.transform.localPosition=Vector3.up*(ArchwayArt.Lift/16f);
        }

        private void DisposeUpperFloor()
        {
            if (upperZone==null) return;
            foreach (var layer in new[]{masonry,streetSteps,upperObjects,upperLids,upperShadows,cascadeLayer,upperCrowns,upperGrowth,upperLeaves})
            {
                if (!layer) continue;
                layer.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(layer.gameObject);
                else DestroyImmediate(layer.gameObject);
            }
            masonry=streetSteps=upperObjects=upperLids=upperShadows=upperCrowns=null;
            upperGrowth=upperLeaves=null;
            ClearDeckWalkers();
            EndBuildingLayers();
            upperShade=null;
            PeatWorksPalette.Release(fenBridge);
            fenBridge=null;
            PeatWorksPalette.Release(groveBank);
            groveBank=null;
            cascadeLayer=null;
            cascade?.Release();
            cascade=null;
            upperArt?.Dispose();
            upperArt=null;
            cutaway=false;
            upperLightStep=-1;
            upperZone=null;
        }

        private void PaintUpperFloor(HashSet<int> dirty)
        {
            if (upperZone==null) return;
            bool open=false;
            var plan=upperZone.UpperLayout;
            if(RaisedCourt && groveBank && _activeFog!=null &&
                groveBank.GetTexture(CourtFog)!=_activeFog.Veil)
                groveBank.SetTexture(CourtFog,_activeFog.Veil);
            // Peel the deck back only for a traveler on the lower road.
            // A passerby never makes the paving disappear under your feet.
            var player=_flatStateOwner?.PlayerEntity;
            if (!fenBridge && player!=null && upperZone.GetEntityCell(player) is Cell sight && sight.Level==WalkLevel.Ground
                && plan.TrySupport(sight.X,sight.Y,out var here) && here==UpperSupport.Span) open=true;
            // A pool can advance the ground palette before this pass.
            // The deck owns its per-tile tints, including distant spans.
            int step=PeatWorksRelief.LightStep(WorldClock.CurrentTick);
            if (upperLightStep!=step)
            {
                dirty=null;
                upperLightStep=step;
            }
            float night=step/(float)PeatWorksRelief.DuskSteps;
            Color sky=Color.Lerp(Color.white,upperArt.Desert ? BeatingRelief.Night : new Color(.40f,.51f,.65f),night);
            PaintCascade(sky);
            // Marsh night is cool teal. Match the lower turf without
            // rebuilding the sheet or washing out the people standing on it.
            bool rim=upperZone.HasPeatRim && night>0;
            bool groveNight=night>0 && _peatWorks?.PaintingGrove==true;
            bool fenNight=night>0 && PaintingFen && upperArt.Style==PlatformArtMode.Original &&
                (upperZone.HasCauseway || upperZone.HasCopseWalk || upperZone.HasPeatRim);
            if (upperZone.HasPeatRim && fenBridge && shelfLight!=night)
            {
                shelfLight=night;
                fenBridge.SetFloat(WetShelf,night);
            }
            var turf=Color.Lerp(Color.white,new Color(.20f,.62f,1f),night);
            var timber=Color.Lerp(Color.white,new Color(.68f,.76f,.83f),night);
            bool changed=cutaway!=open;
            cutaway=open;
            bool hasCloth=upperZone.HasDunePass || upperZone.HasWaystation;
            bool clothChanged=(hasCloth || upperZone.HasSkycup) && upperArt.RefreshAwning(upperZone);
            foreach (var pair in upperArt.Floor)
            {
                var (x,y)=pair.Key;
                bool span=plan.TrySupport(x,y,out var support) && support==UpperSupport.Span;
                bool rimBack=!span && y>0 && !plan.TrySupport(x,y-1,out _);
                bool hasCut=upperArt.Cuts.TryGetValue(pair.Key,out var cut);
                if (dirty!=null && !(hasCut && dirty.Contains(y*Zone.Width+cut.stairX)) && !(changed && span) && !((rimBack || buildingRoot) && dirty.Contains((y-1)*Zone.Width+x))
                    && !(buildingRoot && (dirty.Contains((y+1)*Zone.Width+x) ||
                        x>0 && dirty.Contains(y*Zone.Width+x-1) || x+1<Zone.Width && dirty.Contains(y*Zone.Width+x+1))) && !dirty.Contains(y*Zone.Width+x)
                    && !(clothChanged && upperArt.UnderAwning(x,y))) continue;
                var baseCell=upperZone.GetCell(x,y);
                var deck=upperZone.GetCell(x,y,WalkLevel.Upper);
                var pos=new Vector3Int(x,Zone.Height-1-y,0);
                bool visible=baseCell.IsVisible && baseCell.Explored;
                bool known=visible || (deck?.Explored ?? baseCell.Explored);
                Color light=visible ? FlatLight(upperZone,Color.white,x,y) : Color.white;
                Color tint=visible ? Color.Lerp(sky,light,.10f+night*.21f) : new Color(.39f,.43f,.50f);
                if (span && visible)
                {
                    if (open) tint.a=.32f;
                    else if (FlatPixelGreyboxCatalog.VisibleOwner(upperZone,baseCell) is { } traveler &&
                        traveler.HasTag("Creature") && (!fenBridge || traveler!=player))
                        tint.a=.68f;
                }
                Color floorTint=(rim || night>0 && upperZone.IsCopseKnoll(x,y)) && visible
                    ? Color.Lerp(plan.TryStair(x,y,out _) ? timber : turf,light,.10f+night*.21f)
                    : tint;
                // Only the front of the top cell contains wood. Its turf
                // continues onto the landing without a yellow square at night.
                if (rim && PaintingFen && visible && deck!=null && upperArt.Style==PlatformArtMode.Original &&
                    plan.TryStair(x,y,out _))
                    floorTint=Color.Lerp(Color.Lerp(turf,timber,.13f*night),light,.10f+night*.21f);
                // A little cool light along the raised walk. Keep the
                // dark peat crown, remembered floors and local cutaway.
                if (fenNight && visible && (deck==null || deck.IsVisible && deck.Explored) &&
                    (upperZone.HasCauseway || upperZone.HasCopseWalk && !upperZone.IsCopseKnoll(x,y) ||
                        deck==null && plan.TryStair(x,y,out _)))
                {
                    bool foot = deck==null;
                    floorTint.r=Mathf.Min(1,floorTint.r*(1+night*(foot ? .30f : .18f)));
                    floorTint.g=Mathf.Min(1,floorTint.g*(1+night*(foot ? .28f : .16f)));
                    floorTint.b=Mathf.Min(1,floorTint.b*(1+night*(foot ? .35f : .25f)));
                }
                // Reflect open sky in the sand. Keep the small warm pool
                // from the real light source and leave the standing actor
                // entirely on its own light path.
                if (upperArt.Desert && upperZone.HasDunePass && visible && night>0)
                {
                    floorTint.r*=1-night*.23f;
                    floorTint.g*=1+night*.034f;
                    floorTint.b=Mathf.Min(1,floorTint.b*(1+night*.333f));
                }
                if (upperArt.Desert && deck==null && visible && night>0 && plan.TryStair(x,y,out _))
                    floorTint=Color.Lerp(floorTint,new Color(.63f,.69f,.86f),night*.54f);
                if (groveNight && visible && plan.TryStair(x,y,out _))
                {
                    // The low tile is the flight. The top is mostly turf.
                    // A full tread light there reads as a selected square.
                    float glow=deck!=null && groveBank ? .08f : .56f;
                    floorTint=Color.Lerp(floorTint,timber,glow*night);
                }
                var floor=known ? pair.Value : null;
                if(known && hasCut && upperZone.GetCell(cut.stairX,y,WalkLevel.Upper)?.Explored==true)
                    floor=cut.tile;
                if(visible && deck is { IsVisible:true,Explored:true } && hasCloth)
                    floor=upperArt.AwningTile(x,y) ?? floor;
                // The Grovelands follow the player's displayed feet, which
                // can trail a step behind the new cell during movement.
                if (rimBack && visible && deck!=null && upperZone.GetCell(x,y-1) is { IsVisible:true,Explored:true } behind &&
                    FlatPixelGreyboxCatalog.VisibleOwner(upperZone,behind) is { } covered && covered.HasTag("Creature")
                    && (covered!=player || !groveBank)) floorTint.a=.62f;
                if(RaisedCourt && !visible)
                    floorTint=Color.Lerp(new Color(.47f,.53f,.78f),new Color(.25f,.32f,.56f),night);
                if(upperArt.Desert && deck!=null && !span && plan.TryStair(x,y,out var landing) && landing.y>y)
                {
                    // The actor's center is already twenty native pixels
                    // higher on the lower cell. The projected tread belongs
                    // under it, including while an approach is in progress.
                    // In memory the unoccupied step still sits over the fog.
                    PutUpper(upperCrowns,pos,visible ? floor : null,floorTint);
                    PutUpper(masonry,pos,visible ? null : floor,floorTint);
                }
                else if(RaisedCourt && deck==null)
                {
                    // An occupied flight stays beneath the standing body.
                    // In memory it has no occupants or live light.
                    PutUpper(streetSteps,pos,visible ? floor : null,floorTint);
                    PutUpper(masonry,pos,visible ? null : floor,floorTint);
                }
                else PutUpper(streetSteps && deck==null ? streetSteps : masonry,pos,floor,floorTint);
                if (deck==null && upperArt.WestHead && plan.TryStair(x,y,out var top) && top.y==y)
                {
                    bool rise=upperArt.Desert;
                    bool join=known && (!rise || visible && y>0 &&
                        upperZone.GetCell(x,y-1) is { IsVisible:true,Explored:true });
                    PutUpper(rise ? upperCrowns : masonry,pos,!join ? null :
                        top.x>x ? upperArt.WestHead : upperArt.EastHead,floorTint);
                }
                if(upperCrowns && upperArt.Crowns.TryGetValue(pair.Key,out var crown))
                    PutUpper(upperCrowns,pos,known ? crown : null,floorTint);

                Entity owner=visible && deck!=null && deck.IsVisible && deck.Explored
                    ? UpperOwner(deck) : null;
                if (owner != null && (WaitingForPushRemains?.Invoke(deck, owner) == true ||
                    AnimatedEntityRenderer.HasGroundPose(owner))) owner = null;
                if(buildingRoot)
                    DrawBuilding(visible && deck is { IsVisible:true,Explored:true } ? deck : null,pos,tint,ref owner);
                Tile tile=null;
                Tile lids=null;
                bool drawn=owner!=null && !upperArt.IsAwning(owner);
                if (drawn && _flatActorObserver?.Invoke(upperZone,owner,x,y)==true)
                {
                    // The actor keeps its own interpolated pose. Leave a real
                    // ground patch in place as the feet cross into this cell.
                    var low=Underfoot(deck,owner);
                    drawn=low!=null;
                    if (drawn) owner=low;
                }
                if (drawn)
                {
                    // This yard has separate tied and empty sacks. The common
                    // bag frame would hide changes to the actual contents.
                    if((upperZone.HasRillway || upperZone.HasHoneyBank) && owner.BlueprintName is "Beehive" or "Honeycomb" or "BerryBush" or "WickrushCandle" or "Waterskin" or "WovenBasket")
                        tile=upperArt.Item(owner);
                    else if((upperZone.HasLarkspur || upperZone.HasStoneYard) && owner.BlueprintName is "Torch" or "LanternOil" or "Antidote" or "AlchemyShelf" or "WoodenBarrel" or "Hatchet")
                        tile=upperArt.Item(owner);
                    else if((upperZone.HasBridleway || upperZone.HasWaypost || upperZone.HasThornstep) && owner.BlueprintName is "SalvagedTimber" or "Cistern" or "Waterskin" or "BerryBush" or "WovenBasket" or "HealingTonic")
                        tile=upperArt.Item(owner);
                    else if(upperZone.HasFarmstead && owner.BlueprintName=="Oven")
                    {
                        tile=upperArt.Item(owner);
                        if(_peatWorks!=null)tile=_peatWorks.FarmOven(tile);
                    }
                    else if(upperZone.HasFarmstead && owner.BlueprintName is "Cistern" or "BerryBush" or "SpreadWaysideCook")
                        tile=upperArt.Item(owner);
                    else tile=(upperZone.HasSupplyYard || upperZone.HasHeadgate || upperZone.HasGleanbank || upperZone.HasMeadowBank || upperZone.HasFallowBank || upperZone.HasWillowbank) && owner.BlueprintName=="Sack"
                        ? upperArt.Item(owner) : _peatWorks?.UpperBody(owner);
                    if (!tile && owner.HasTag("Creature") && _flatPixelGreybox!=null &&
                        _flatPixelGreybox.TryGetPresentationSubjectSprite(upperZone,owner,x,y,out var sprite,out var bodyInk))
                    {
                        tile=upperArt.Icon(sprite);
                        // Carry the creature's ground palette up the flight.
                        // The deck's blue stone grade is not a body light.
                        if(upperArt.Desert && tile)tint=bodyInk;
                    }
                    if (tile && owner.HasTag("Creature") && !owner.HasTag("Corpse"))
                    {
                        stillBlink??=new FlatBlinkAtlas(false);
                        int id=stillBlink.Identify(tile.sprite);
                        if (id>=0) lids=stillBlink.Cycle(id);
                    }
                    if (!tile) tile=upperArt.Item(owner);
                }
                if (fenNight && upperZone.HasPeatRim && tile && owner?.BlueprintName=="WovenBasket")
                    tint=Color.Lerp(tint,timber,.85f*night);
                // Both levels share the phase-painted growth and speaker.
                // Multiplying that sprite by a second blue sky tint erases
                // the red warning. Plain wicker still needs its night tint.
                if (groveNight && tile && owner!=null)
                {
                    if (owner.BlueprintName is "GroveRedGrowth" or "ChoirTendril" or "CompostRow" or "CompostCache")
                        tint=Color.white;
                    else if (owner.BlueprintName=="WovenBasket")
                        tint=Color.Lerp(tint,timber,.65f*night);
                }
                tint.a=1f;
                // Static creature art uses a center pivot. Match the animated
                // feet without shifting pickups, work surfaces or dead bodies.
                bool standing=tile && owner!=null && (owner.HasTag("Creature") || owner.HasTag("Player")) &&
                    !owner.HasTag("Corpse");
                if(standing && upperShade && !upperShadows)
                {
                    upperShadows=LeafLayer("Raised footing",OverlaySortingOrder+2);
                    upperShadows.transform.localPosition=Vector3.up*((ArchwayArt.Lift+ArchwayArt.FootInset-11)/16f);
                }
                if(upperShadows) PutUpper(upperShadows,pos,standing ? upperShade : null,new Color(.16f,.07f,.04f,.41f));
                ref var plants = ref windArt[pos.y * Zone.Width + x];
                byte profile = tile && deck is { IsInterior:false } ? PlantProfile(owner) : (byte)0;
                var stand = profile == Shrub ? new Stand(owner,tile,tint) :
                    Walker(owner) ? new Stand(owner,null,tint) : default;
                PaintStand(pos, visible ? deck : null, stand, plants.a, ref profile, true);
                // The existing disclosed mask lets an actual solid sand
                // lip take the wind. Stop at the throat and both cheeks.
                if(profile==0 && upperArt.Desert && upperZone.HasDunePass && visible &&
                    deck is { IsVisible:true,Explored:true,IsInterior:false } && !span &&
                    !plan.TryStair(x,y,out _) && !plan.TrySupport(x,y+1,out _) &&
                    !(hasCut && floor==cut.tile)) profile=SandLip;
                windDirty |= plants.a != profile;
                plants.a = profile;
                if(PutUpper(upperObjects,pos,tile,tint) && tile)
                {
                    upperObjects.SetTransformMatrix(pos,standing
                        ? Matrix4x4.Translate(Vector3.up*(ArchwayArt.FootInset/16f)) : Matrix4x4.identity);
                    Perf.TilemapWrites++;
                }
                if (lids && !upperLids)
                {
                    upperLids=LeafLayer("Upper eyelids",AnimatedEntityRenderer.BodySortingOrder+1);
                    upperLids.transform.localPosition=upperObjects.transform.localPosition+Vector3.up*(ArchwayArt.FootInset/16f);
                }
                if (upperLids) PutUpper(upperLids,pos,lids,tint);
                if(upperArt.Desert && deck!=null)
                    RememberDeckWalker(pos,deck,standing ? owner : null);
            }
        }

        private Entity Underfoot(Cell deck,Entity actor)
        {
            if (deck.Occupants.Count<2) return null;
            bool drying=PaintingFen && upperZone.HasPeatRim;
            if (!drying && (_peatWorks?.PaintingGrove!=true ||
                !(upperZone.HasSpringwell || upperZone.HasMossreach || upperZone.HasLoamyard) ||
                upperZone.HasSupplyYard)) return null;
            Entity low=null;
            int layer=int.MinValue;
            foreach (var e in deck.Occupants)
            {
                if (e==actor || !FlatPixelFallbackCatalog.CurrentOwner(upperZone,deck,e,out var render) ||
                    render.RenderLayer<layer) continue;
                low=e; layer=render.RenderLayer;
            }
            // The step commits before the body crosses the drying mat.
            // Draw the current basket behind the feet, even when emptied.
            if (drying)
                return low?.BlueprintName=="WovenBasket" && low.HasPart<ContainerPart>() &&
                    WorldResourceActions.Ground(low,upperZone) ? low : null;
            if (low?.BlueprintName is not ("CompostRow" or "CompostCache" or "GroveRedGrowth")) return null;
            return FlatPixelGrovelandsMaterialsCatalog.ForegroundFrame(low,upperZone,deck,deck.X,deck.Y)>=0
                ? low : null;
        }

        // A portable on the deck has an upper anchor. The ground catalog
        // intentionally rejects it because the road has a different owner.
        private Entity UpperOwner(Cell deck)
        {
            var owner=deck.GetTopVisibleObject();
            if (owner==null || owner==upperZone.BankPool || upperZone.LevelOf(owner)!=deck.Level ||
                SpatialQuery.DistanceToCell(upperZone,owner,deck.X,deck.Y)!=0) return null;
            if (owner.HasTag("Creature") || owner.HasTag("Player")) return owner;
            if (!owner.HasTag("Item") && !owner.HasTag("Corpse") &&
                owner.GetPart<PhysicsPart>()?.Takeable!=true) return owner;
            var stack=owner.GetPart<StackerPart>();
            return WorldResourceActions.Ground(owner,upperZone) &&
                (stack==null || stack.ParentEntity==owner && stack.StackCount>0) ? owner : null;
        }

        private static bool PutUpper(Tilemap map,Vector3Int pos,Tile tile,Color tint)
        {
            bool changed=map.GetTile(pos)!=tile;
            if (changed)
            {
                map.SetTile(pos,tile);
                Perf.TilemapWrites++;
            }
            if (tile && !map.GetColor(pos).Equals(tint))
            {
                map.SetColor(pos,tint);
                Perf.TilemapWrites++;
            }
            return changed;
        }
    }
}
