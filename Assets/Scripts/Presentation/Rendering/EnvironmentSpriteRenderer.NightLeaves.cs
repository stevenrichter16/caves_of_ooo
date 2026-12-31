using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // Foliage layers are visual only. No occupants, light sources, action
        // targets or memory records are created by a watching tree.
        private Tilemap woodBehind, branches, glances, elders;
        private Texture2D eyeSheet;
        private Tile[] eyeTiles;
        private Zone foliageZone;
        private BiomeType leafBiome;
        private int leafSeed;
        private bool afterDark;
        // Keep the write receipts in managed memory. Empty cells never
        // need a GetTile, color query or transform update on a walk.
        private struct LeafStamp
        {
            internal Tile Wood, Branch, Elder;
            internal float Alpha;
            internal int Eye, Lids;
        }
        private LeafStamp[] leaves;
        private Tile branchHere, woodHere, elderHere;
        private bool HasBranch(int x,int y) => leaves!=null && !ReferenceEquals(leaves[y*Zone.Width+x].Branch,null);
        private float branchAlpha;
        private int eyeHere;

        private void BeginFoliage(Zone zone)
        {
            if (zone!=foliageZone)
            {
                ClearFoliage();
                foliageZone=zone;
                if (zone!=null && BiomeCropPlan.TryParseCanonicalAddress(zone.ZoneID,out int wx,out int wy,out int depth) && depth==0)
                {
                    leafBiome=WorldMapAuthoring.BiomeAt(wx,wy);
                    leafSeed=FormationSelector.StableIndex(zone.ZoneID,65521);
                }
            }
            OpenFen(zone);
            afterDark=zone!=null && WorldClock.GetBand(WorldClock.CurrentTick)==DayBand.Dark;
        }

        private void ClearFoliage()
        {
            if (foliageZone==null) return;
            ClearWildlife();
            ClearWind();
            stands.Clear();
            if (undergrowth) undergrowth.ClearAllTiles();
            if (upperGrowth) upperGrowth.ClearAllTiles();
            if (lowLeaves) lowLeaves.ClearAllTiles();
            if (upperLeaves) upperLeaves.ClearAllTiles();
            if (woodBehind) woodBehind.ClearAllTiles();
            if (elders) elders.ClearAllTiles();
            elderWood?.Clear();
            if (leaves!=null) System.Array.Clear(leaves,0,leaves.Length);
            if (branches) branches.ClearAllTiles();
            if (glances) glances.ClearAllTiles();
            if (lidLayer) lidLayer.ClearAllTiles();
            leafBiome=BiomeType.Cave;
            foliageZone=null;
            afterDark=false;
        }

        private Tilemap LeafLayer(string label,int level)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(_overlayTilemap.transform.parent,false);
            obj.layer=GameplayRenderLayers.WorldLayer;
            var map=obj.AddComponent<Tilemap>();
            var view=obj.AddComponent<TilemapRenderer>();
            view.sortingOrder=level;
            view.sharedMaterial=plantWind.Base(_overlayTilemap.GetComponent<TilemapRenderer>());
            return map;
        }

        private void ResolveCell(Zone zone,int x,int zoneY,Vector3Int pos)
        {
            elderHere=woodHere=branchHere=null;
            branchAlpha=1;
            eyeHere=lidHere=-1;
            ref var plants = ref windArt[pos.y * Zone.Width + x];
            if (PaintingFen) shores.Stamp=default;
            var before = plants;
            plants.r = plants.g = plants.b = 0;
            revealHere=foregroundHere=false;
            ResolveMaterial(zone,x,zoneY,pos,ref plants,out var paintedStand,out var brineAtFeet);
            PaintStand(pos, zone.GetCell(x,zoneY), paintedStand, before.g, ref plants.g, false);
            if (PaintingFen)
            {
                // A visitor owns the foreground. Only the final painted
                // stand can still cast a reed shadow over the water.
                int slot=pos.y*Zone.Width+x;
                if (plants.g==Covered+Rush && shores.Stamp.g==0 && CoveredReed(zone,slot)!=null)
                    shores.Stamp.g=16;
                shores.Record(slot);
            }
            // A short ring sits over disclosed wet feet on the existing
            // near-leaf layer. No change to the body or its animation.
            if((plants.b&WetFeet)!=0)
            {
                EnsureBrushLayers(false);
                PutUpper(lowLeaves,pos,brineAtFeet ? brineAtFeet : _beating.Heel,_beating.HeelTint);
            }
            else if((before.b&WetFeet)!=0 && lowLeaves && plants.g!=Covered+Rush && plants.g!=Covered+Shrub)
                PutUpper(lowLeaves,pos,null,Color.white);
            if (!ReferenceEquals(branchHere,null) && zone.GetCell(x,zoneY) is { IsVisible:true, Explored:true, IsInterior:false })
                plants.b = (byte)(Crown + _peatWorks.BranchRow);
            windDirty |= before.r != plants.r || before.g != plants.g || before.b != plants.b;
            if (leafBiome==BiomeType.Grovelands && _peatWorks?.HasElderSite==true)
            {
                elderWood ??= new ElderWood();
                elderWood.Observe(zone, pos, revealHere, ReferenceEquals(elderHere,null)
                    && (foregroundHere || !ReferenceEquals(branchHere,null)));
            }
            if (leaves==null)
            {
                if (ReferenceEquals(branchHere,null) && ReferenceEquals(woodHere,null) && ReferenceEquals(elderHere,null) && eyeHere<0 && lidHere<0) return;
                leaves=new LeafStamp[Zone.Width*Zone.Height];
            }
            ref var old=ref leaves[zoneY*Zone.Width+x];
            if (!ReferenceEquals(old.Elder,elderHere))
            {
                if (!elders)
                {
                    // The spreading roots share the ground plane. The wood above
                    // them is sorted by its foot, independently of chunk batching.
                    elders=LeafLayer("Old growth",OverlaySortingOrder-1);
                    var view=elders.GetComponent<TilemapRenderer>();
                    view.detectChunkCullingBounds=TilemapRenderer.DetectChunkCullingBounds.Manual;
                    view.chunkCullingBounds=new Vector3(3,0,0);
                    elders.color=_peatWorks.ElderLight;
                }
                elders.SetTile(pos,ReferenceEquals(elderHere,null) ? null : _peatWorks.ElderFlare);
                elderWood.GeometryDirty=true;
                Perf.TilemapWrites++;
                old.Elder=elderHere;
            }
            if (!ReferenceEquals(old.Wood,woodHere))
            {
                if (!woodBehind) woodBehind=LeafLayer("Rear wood",OverlaySortingOrder-1);
                woodBehind.SetTile(pos,woodHere);
                Perf.TilemapWrites++;
                old.Wood=woodHere;
            }
            if (!ReferenceEquals(old.Branch,branchHere) || (!ReferenceEquals(branchHere,null) && old.Alpha!=branchAlpha))
            {
                if (!branches) branches=LeafLayer("Foreground branches",AnimatedEntityRenderer.BodySortingOrder+2);
                if (!ReferenceEquals(old.Branch,branchHere))
                {
                    branches.SetTile(pos,branchHere);
                    Perf.TilemapWrites++;
                }
                if (branchHere)
                {
                    if (!ReferenceEquals(old.Branch,branchHere)) branches.SetTileFlags(pos,TileFlags.None);
                    branches.SetColor(pos,new Color(1,1,1,branchAlpha));
                    if (ReferenceEquals(old.Branch,branchHere)) Perf.TilemapWrites++;
                }
                old.Branch=branchHere;
                old.Alpha=branchAlpha;
            }
            StationaryLids(pos, lidHere);
            if (old.Eye==eyeHere+1) return;
            if (!glances)
            {
                glances=LeafLayer("Night foliage",AnimatedEntityRenderer.BodySortingOrder+3);
                BuildEyes();
            }
            glances.SetTile(pos,eyeHere>=0 ? eyeTiles[eyeHere] : null);
            Perf.TilemapWrites++;
            old.Eye=eyeHere+1;
        }

        private void StationaryLids(Vector3Int pos, int lid)
        {
            if (leaves == null) return;
            ref var old = ref leaves[(Zone.Height-1-pos.y)*Zone.Width+pos.x];
            if (old.Lids!=lid+1)
            {
                if (!lidLayer) lidLayer=LeafLayer("Stationary eyelids",OverlaySortingOrder+1);
                lidLayer.SetTile(pos,lid>=0 ? stillBlink.Cycle(lid) : null);
                Perf.TilemapWrites++;
                old.Lids=lid+1;
            }
            if (lid>=0)
            {
                // Lamp light and an affliction can change without a change of sprite.
                var tint=_overlayTilemap.GetColor(pos);
                if (!lidLayer.GetColor(pos).Equals(tint))
                {
                    lidLayer.SetColor(pos,tint);
                    Perf.TilemapWrites++;
                }
                if (_staticAfflictionBodies.TryGetValue(pos,out var body) && lidLayer.GetTransformMatrix(pos)!=body.Last)
                {
                    lidLayer.SetTransformMatrix(pos,body.Last);
                    Perf.TilemapWrites++;
                }
            }
        }

        private void WatchStand(int x,int y,in FlatPixelGreyboxCell flat,bool visibleBody,int crown)
        {
            if (!afterDark || leafBiome==BiomeType.Cave || flat.Remembered || crown<0) return;
            string kind=flat.Owner?.BlueprintName;
            bool low=false;
            if (crown==0)
            {
                if (!visibleBody || !flat.NativeForeground) return;
                low=leafBiome==BiomeType.Beating && kind is "DryBrush" or "Saltbriar"
                    || leafBiome==BiomeType.Overwrit && kind=="OverwritNewGrowth";
                if (!low && kind is not ("Tree" or "DeadTree")) return;
            }
            // Anchor the roll at the root, independent of visibility order,
            // movement, the campaign RNG, or how many trees were felled.
            int interval=leafBiome switch
            {
                BiomeType.Grovelands=>12, BiomeType.Stump=>10, BiomeType.Spread=>9,
                BiomeType.Sodden=>5, BiomeType.Beating=>low ? 14 : 6,
                BiomeType.Overwrit=>low ? 18 : 6, _=>0
            };
            if (interval==0) return;
            uint hash=unchecked((uint)(leafSeed*19349663+x*73856093+(y+crown)*83492791));
            hash=unchecked((hash^(hash>>16))*0x7feb352du);
            hash^=hash>>15;
            if (hash%interval!=0) return;
            int pose=low || !ReferenceEquals(woodHere,null) ? 2 : crown>0 ? 1 : 0;
            eyeHere=((int)leafBiome-(int)BiomeType.Spread)*3+pose;
        }

        private sealed class WatchTile : Tile
        {
            internal Sprite[] Blink;
            public override bool GetTileAnimationData(Vector3Int pos,ITilemap map,ref TileAnimationData data)
            {
                int phase=PeatWorksRelief.Pattern(pos.x,pos.y);
                data.animatedSprites=Blink;
                data.animationSpeed=FlatBlinkAtlas.BlinkRate*(10f+phase*.16f);
                data.animationStartTime=phase*.13f;
                return true;
            }
        }

        private Sprite[] expressions;
        private void BuildEyes()
        {
            // A long stare, lids drawn in, a beat fully shut. Unity plays
            // shared sprite references without any new turns or cell writes.
            Color32[] colors={new(236,202,136,240),new(141,225,202,245),new(252,175,103,235),
                new(230,225,151,245),new(190,178,232,240),new(167,211,239,245)};
            const int count=18;
            eyeTiles=new Tile[count];
            expressions=new Sprite[count*3];
            eyeSheet=new Texture2D(count*16,24*3,TextureFormat.RGBA32,false) {
                name="Night foliage",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave };
            var pixels=new Color32[count*16*24*3];
            for (int i=0;i<count;i++)
            for (int pose=0;pose<3;pose++)
            {
                bool bog=i/3==(int)BiomeType.Sodden-(int)BiomeType.Spread;
                bool moss=bog && i%3!=0;
                int lowRow=i/3==(int)BiomeType.Overwrit-(int)BiomeType.Spread ? 6 : 9;
                int row=moss ? (i%3==2 ? 16 : 5) : i%3==2 ? lowRow : i%3==1 ? 11 : 15;
                int origin=(24*pose+row)*count*16+16*i;
                if (moss)
                {
                    // Drape the fork, even on the sparsely leafed drowned trees.
                    for (int x=3;x<13;x++)
                    {
                        int tip=-1-(x*7%4);
                        int cap=x<5 || x>10 ? 1 : 2;
                        for (int y=tip;y<=cap;y++)
                            pixels[origin+y*count*16+x]=y==cap ? new Color32(39,91,62,254)
                                : y==tip ? new Color32(14,45,39,230) : new Color32(8,29,30,245);
                    }
                }
                for (int side=0;side<2;side++)
                {
                    int left=origin+5+side*4;
                    for (int u=-1;u<=2;u++)
                    for (int v=-1;v<=1;v++)
                        if (v==0 || u==0 || u==1)
                            pixels[left+u+v*count*16]=new Color32(7,11,18,190);
                    if (pose==0) pixels[left+side]=colors[i/3];
                    if (pose<2) pixels[left+1-side]=pose==0 ? new Color32(255,249,213,255) : colors[i/3];
                }
            }
            eyeSheet.SetPixels32(pixels);
            eyeSheet.Apply(false,true);
            for (int i=0;i<count;i++)
            {
                for (int pose=0;pose<3;pose++)
                {
                    var sprite=Sprite.Create(eyeSheet,new Rect(i*16,pose*24,16,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
                    sprite.hideFlags=HideFlags.HideAndDontSave;
                    expressions[i*3+pose]=sprite;
                }
                var tile=ScriptableObject.CreateInstance<WatchTile>();
                tile.hideFlags=HideFlags.HideAndDontSave;
                tile.sprite=expressions[i*3];
                tile.colliderType=Tile.ColliderType.None;
                tile.Blink=FlatBlinkAtlas.BlinkFrames(77,tile.sprite,expressions[i*3+1],expressions[i*3+2]);
                eyeTiles[i]=tile;
            }
        }

        private void DisposeFoliage()
        {
            static void Drop(Object thing)
            {
                if (!thing) return;
                if (Application.isPlaying) Destroy(thing); else DestroyImmediate(thing);
            }
            if (lidLayer) Drop(lidLayer.gameObject);
            stillBlink?.Dispose();
            if (woodBehind) Drop(woodBehind.gameObject);
            if (elders) Drop(elders.gameObject);
            elderWood?.Dispose();
            elderWood=null;
            if (undergrowth) Drop(undergrowth.gameObject);
            if (lowLeaves) Drop(lowLeaves.gameObject);
            if (branches) Drop(branches.gameObject);
            if (glances) Drop(glances.gameObject);
            if (eyeTiles!=null) foreach (var tile in eyeTiles)
                Drop(tile);
            if (expressions!=null) foreach (var sprite in expressions) Drop(sprite);
            expressions=null;
            Drop(eyeSheet);
            eyeTiles=null;
            foliageZone=null;
        }
    }
}
