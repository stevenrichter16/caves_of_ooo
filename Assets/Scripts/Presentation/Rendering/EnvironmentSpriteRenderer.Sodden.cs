using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // One texel per submitted square. Never project a hidden tree from the
        // generator's plan, or treat a depleted or covered pool as a mirror.
        // Red holds liquid, green the foot of a disclosed silhouette, blue
        // the dry substrate and alpha the work over it. Same y as windArt.
        sealed class FenSurface
        {
            internal readonly Texture2D Snags = Resources.Load<Texture2D>("SoddenSnags");
            internal readonly Texture2D Flight = Resources.Load<Texture2D>("SoddenFlight");
            internal readonly Texture2D Weather = Resources.Load<Texture2D>("SoddenWeather");
            internal readonly Texture2D Bank = new Texture2D(Zone.Width,Zone.Height,TextureFormat.RGBA32,false,true)
            {
                name="Visible Sodden shores",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            readonly Color32[] cells = new Color32[Zone.Width*Zone.Height];
            internal Color32 Stamp;
            internal Vector4 Origin;
            bool dirty=true;

            internal bool Liquid(int index) => cells[index].r!=0;
            // The blue channel distinguishes untouched grass from the
            // six wear stamps cast by a mooring or a departing fire.
            internal bool WasPlainGrass(int index)
                => cells[index] is { r:0, g:0, b:1, a:0 };

            internal byte Mirror(Vector2 feet,out float weight)
            {
                weight=0;
                int x=Mathf.FloorToInt(feet.x/16);
                int y=Mathf.FloorToInt((feet.y+3)/24);
                if ((uint)x>=Zone.Width || (uint)y>=Zone.Height) return 0;
                int k=y*Zone.Width+x;
                byte water=cells[k].r;
                if (water is not (1 or 2)) return 0;
                // Lose the gold over the last few moving pixels instead
                // of switching the whole inverted hood off at the bank.
                float u=feet.x-16*x, v=feet.y+3-24*y, distance=1;
                if (x==0 || water!=cells[k-1].r) distance=Mathf.Min(distance,u/7);
                if (x==Zone.Width-1 || water!=cells[k+1].r) distance=Mathf.Min(distance,(16-u)/7);
                if (y==0 || water!=cells[k-Zone.Width].r) distance=Mathf.Min(distance,v/10);
                if (y==Zone.Height-1 || water!=cells[k+Zone.Width].r) distance=Mathf.Min(distance,(24-v)/10);
                weight=Mathf.SmoothStep(0,1,distance);
                return water;
            }

            internal void Clear()
            {
                System.Array.Clear(cells,0,cells.Length);
                dirty=true;
            }

            internal void Record(int index)
            {
                ref var last=ref cells[index];
                if (last.r==Stamp.r && last.g==Stamp.g && last.b==Stamp.b && last.a==Stamp.a) return;
                last=Stamp;
                dirty=true;
            }

            internal void Apply()
            {
                if (!dirty) return;
                Bank.SetPixels32(cells);
                Bank.Apply(false,false);
                dirty=false;
            }
        }

        FenSurface shores;
        internal bool PaintingFen { get; private set; }

        internal bool ReflectsRain(Zone zone,int x,int y) =>
            PaintingFen && zone==foliageZone && shores.Liquid((Zone.Height-1-y)*Zone.Width+x);

        // Compare the live stock and the exact same source, even when a
        // permanent coating was renewed. Do not consume another dirty reason.
        // Only two plain objects, in drawing order, can take this shortcut.
        static bool SimpleFenPool(in FlatPaintReceipt r,Zone zone,int x,int y,int volume)
        {
            var c=r.Cell;
            if (!c.IsVisible || !c.Explored || c.ParentZone!=zone || c.X!=x || c.Y!=y ||
                c.SpatialAnchors!=null || c.SpatialOwners!=null || c.Objects.Count!=2 ||
                c.Objects[1]!=r.Owner || r.Owner.SpatialZone!=zone || zone.GetEntityCell(r.Owner)!=c)
                return false;
            var state=zone.TileState.Get(x,y);
            if (!FlatPixelSoddenTravelCatalog.PlainMire(r.Owner,state,out var render,out int current) ||
                render!=r.Render || volume!=current || state.Heat!=0 || state.Cold!=0 ||
                state.Charge!=0 || state.Residues.Count>0 || !string.IsNullOrEmpty(state.Cloud)) return false;
            var grass=c.Objects[0];
            return grass?.BlueprintName=="Grass" && grass.GetPart<RenderPart>() is { } floor
                && floor.RenderLayer<=render.RenderLayer;
        }

        // Brine renews a four-turn coating even if the level has not
        // moved. Retain only the uncovered native bank we could draw now.
        // Extra handlers, ice, a changed supply or a second liquid still
        // need the full mark and neighboring shoreline update.
        static bool PlainSaltWater(Zone zone, Cell cell, Entity owner, Entity visitor=null)
        {
            if (cell.SpatialAnchors!=null || cell.SpatialOwners!=null ||
                (visitor==null ? cell.Objects.Count!=2 : cell.Objects.Count!=3 || cell.Objects[2]!=visitor) ||
                cell.Objects[1]!=owner || owner.IntProperties.Count!=0 || owner.Tags.Count!=4 ||
                !owner.HasTag("Water") || !owner.HasTag("Liquid") || !owner.HasTag("Conductor") ||
                !FlatPixelSoddenTravelCatalog.PlainGrass(cell.Objects[0]) ||
                !PeatWorksRelief.OpenFen(zone) || PeatWorksRelief.IsCopse(zone.ZoneID)) return false;
            var p=owner.Parts;
            return p.Count==7 && p[0].GetType()==typeof(RenderPart) && p[1].GetType()==typeof(PhysicsPart) &&
                p[2].GetType()==typeof(ExaminablePart) && p[3].GetType()==typeof(MaterialPart) &&
                p[4].GetType()==typeof(LiquidPoolPart) && p[5].GetType()==typeof(ThermalPart) &&
                p[6].GetType()==typeof(TileStateSourcePart) && FlatPixelKitchenBrineCatalog.HasBrineBody(owner);
        }

        // The live water is drawn in front. Its displaced backdrop may use
        // the moving light. Keep both the release snapshot and the visible
        // layer exact, without resolving the pool and its four joins again.
        bool RelightPool(Cell cell,in FlatPaintReceipt receipt)
        {
            if (!receipt.PoolBase) return true;
            if (!_bgTilemap || !_flatStateOwner || _flatStateOwner.CurrentZone!=receipt.Zone) return false;
            var pos=new Vector3Int(cell.X,Zone.Height-1-cell.Y,0);
            if (!_bgClaims.TryGetValue(pos,out var claim) || claim.MainTile!=receipt.PoolBase ||
                !claim.Written || _bgTilemap.GetTile(pos)!=claim.Written ||
                (!receipt.BareWet && claim.Written!=receipt.PoolBase)) return false;
            claim.MainColor=_flatStateOwner.ApplyFlatLighting(receipt.BaseGroundColor,cell.X,cell.Y);
            _bgClaims[pos]=claim;
            if (!receipt.BareWet)
            {
                _bgTilemap.SetColor(pos,claim.MainColor);
                Perf.TilemapWrites++;
            }
            return true;
        }

        // A grounded creature crossing unbroken grass or permanent flood
        // has no effect outside its own square. Check both submissions.
        // A lamp, step, new source, footprint, or change of bed still has
        // to reach the neighbors. The material under the body is live.
        static Entity OpenStepBed(Zone zone,Cell cell,Entity owner,bool water)
        {
            if (cell==null || !cell.IsVisible || !cell.Explored || cell.ParentZone!=zone ||
                cell.IsInterior || cell.IsFoundation || cell.Level!=WalkLevel.Ground ||
                cell.SpatialOwners!=null || cell.SpatialAnchors!=null || cell.Objects.Count is not (1 or 2))
                return null;
            if (zone.UpperLayout!=null && (zone.GetCell(cell.X,cell.Y,WalkLevel.Upper)!=null ||
                ArchwayArt.FootHeight(cell)>0)) return null;
            var floor=cell.Objects[0];
            if (cell.Objects.Count==2)
            {
                if (owner==null || cell.Objects[1]!=owner || !owner.HasTag("Creature") ||
                    owner.HasTag("Wall") || owner.HasPart<LightSourcePart>() ||
                    owner.HasPart<TileStateSourcePart>() || owner.HasPart<LiquidPoolPart>() ||
                    owner.SpatialZone!=zone || zone.GetEntityCell(owner)!=cell) return null;
            }
            else if (owner!=floor) return null;
            if (floor==null || floor.IntProperties.Count!=0 || floor.SpatialZone!=zone ||
                zone.GetEntityCell(floor)!=cell || !FlatPixelSoddenTravelCatalog.PlainGrass(floor)) return null;
            return UnchangedBed(zone.TileState.Get(cell.X,cell.Y),water) ? floor : null;
        }

        internal bool StepStaysLocal(Zone zone,int key)
        {
            ref readonly var r=ref _flatPaintReceipts[key];
            if (r.StepBed==null || r.Zone!=zone || r.Cell!=zone.GetCell(key%Zone.Width,key/Zone.Width))
                return false;
            var top=PeatWorksRelief.VisibleSource(zone,r.Cell.X,r.Cell.Y);
            return r.StepBed==OpenStepBed(zone,r.Cell,top,r.WaterBed);
        }

        // A walking neighbor is included for joins, even on ground
        // that cannot join. Only retain a previously bare, still bare
        // receiver. Any former contact or current source gets repainted.
        bool KeepFenTurf(Zone zone,int key,int x,int y,Vector3Int pos)
        {
            ref readonly var r=ref _flatPaintReceipts[key];
            if (r.Zone!=zone || !r.AuthoredBed || r.WaterBed ||
                zone.LastSeenTerrain[key]!=SeenTerrain.Grass) return false;
            var c=zone.GetCell(x,y);
            var stem=r.Owner;
            if (r.Cell!=c || !c.IsVisible || !c.Explored || c.IsInterior || c.IsFoundation ||
                c.Objects.Count!=1 || c.Objects[0]!=stem || c.SpatialOwners!=null || c.SpatialAnchors!=null ||
                stem.SpatialZone!=zone || stem.IntProperties.Count!=0 || zone.GetEntityCell(stem)!=c ||
                (zone.UpperLayout!=null && zone.GetCell(x,y,WalkLevel.Upper)!=null) ||
                zone.TileState.Get(x,y) is { IsEmpty:false } || _contact.Cell==c || _struck.Cell==c ||
                !FlatPixelSoddenTravelCatalog.PlainGrass(stem) || r.Render!=stem.Parts[0]) return false;
            int slot=pos.y*Zone.Width+x;
            var mask=windArt[slot];
            if (!shores.WasPlainGrass(slot) || mask.r!=Grass || mask.g!=0 || mask.b!=0 || HasBranch(x,y) ||
                !_peatWorks.OpenTurf(zone,x,y)) return false;
            return _bgTilemap && _bgClaims.TryGetValue(pos,out var bg) && bg.Written &&
                _bgTilemap.GetTile(pos)==bg.Written && _claims.ContainsKey(pos) &&
                !_mainTilemap.HasTile(pos) && !_overlayTilemap.HasTile(pos) &&
                (!_flatGroundDecorationTilemap || !_flatGroundDecorationTilemap.HasTile(pos)) &&
                (!_flatGroundShadowTilemap || !_flatGroundShadowTilemap.HasTile(pos)) &&
                _bgTilemap.GetColor(pos).Equals(_flatStateOwner.ResolveFlatGroundColor(r.BaseGroundColor,x,y,true,false)) &&
                _bgTilemap.GetTransformMatrix(pos)==Matrix4x4.identity;
        }

        internal bool CanShiftFenLight(Zone zone) => PaintingFen && foliageZone==zone &&
            _activeFog!=null && _peatWorks?.Fog==_activeFog && _activeFog.Tracks(zone) &&
            _peatWorks.MovingTwilight(PeatWorksRelief.LightStep(WorldClock.CurrentTick)) &&
            PeatWorksRelief.OpenFen(zone);

        void OpenFen(Zone zone)
        {
            bool open=zone!=null && PeatWorksRelief.OpenFen(zone);
            if (!open)
            {
                if (PaintingFen) shores.Clear();
                PaintingFen=false;
                return;
            }
            shores ??= new FenSurface();
            PaintingFen=shores.Weather!=null;
            var (x,y,_)=WorldMap.FromZoneID(zone.ZoneID);
            // Take the west edge as origin. The sky repeats at 1536 pixels,
            // the bank strips at 1152. Let each sampler wrap independently
            // so neither jumps where the other starts a new repeat.
            var formation=FormationSelector.For(BiomeType.Sodden,zone.ZoneID);
            shores.Origin=new Vector4((x-12)*1280,(2-y)*600,formation switch
            {
                Formation.DrownedCopse=>1, Formation.Causeway=>2, Formation.OpenMire=>3,
                Formation.ReedMaze=>4, Formation.PeatCuts=>5, _=>6
            },0);
        }

        void RecordFen(Zone zone,in FlatPixelGreyboxCell flat,Color32 plants,int x,int y,bool trunk,bool bare)
        {
            ref var receipt=ref _flatPaintReceipts[y*Zone.Width+x];
            if (receipt.PlainWet && receipt.Owner==flat.Owner) receipt.BareWet=bare;
            receipt.StepBed=receipt.Owner==flat.Owner && !flat.Remembered && flat.LocalGround
                ? OpenStepBed(zone,receipt.Cell,flat.Owner,receipt.WaterBed) : null;
            ref var mark=ref shores.Stamp;
            if (flat.RepresentedMire && (plants.g==WaterSurface || plants.r==WaterSurface)) mark.r=1;
            else if (flat.RepresentedBrine && (plants.g==WaterSurface || plants.r==WaterSurface)
                && FlatPixelKitchenBrineCatalog.IsSoleLiveBrine(zone.TileState.Get(x,y)))
                mark.r=_peatWorks.LowBrine ? (byte)4 : (byte)3;
            else if (shores.Origin.z==1 && plants.r==WaterSurface && _peatWorks.Flood
                && !flat.RepresentedAcid) mark.r=2;
            mark.b=bare ? (byte)1 : _peatWorks.FenTurf;
            // In open water this channel is free. Record the actual front
            // slice that survived composition, not a neighboring tree guess.
            if (mark.r==2 && branchHere && branchHere.sprite is { } branch)
            {
                int slice=PeatWorksPalette.LocalFrame(branch.rect)-PeatWorksPalette.Bole;
                if ((uint)slice<6*PeatWorksPalette.BoleCount) mark.b=(byte)(32+slice);
            }
            if (zone.UpperLayout!=null && zone.GetCell(x,y,WalkLevel.Upper) is { IsVisible:true,Explored:true }
                && zone.UpperLayout.TrySupport(x,y,out var support))
            {
                if (zone.HasPeatRim && support==UpperSupport.Solid) mark.a=3;
                else if ((zone.HasCauseway || zone.HasCopseWalk) && support==UpperSupport.Span) mark.a=1;
                if (mark.a==1 && zone.HasCauseway && upperArt?.Style==PlatformArtMode.Original &&
                    ArchwayArt.HasTrestlePile(zone.UpperLayout,x,y)) mark.a=2;
            }
            // The wood under a body still owns the landing. Never
            // infer it from a gap, a pending plan or the previous visit.
            if (shores.Origin.z==5 && _peatWorks.FenBoard) mark.g=18;
            if (!flat.NativeForeground || flat.Owner==null) return;
            if (trunk && shores.Origin.z==1 && flat.Owner.BlueprintName=="DeadTree")
                mark.g=(byte)(1+PeatWorksRelief.BoleShape(zone.ZoneID,x,y));
            else if (flat.Owner.BlueprintName=="Reeds" && plants.g==Rush) mark.g=16;
            else if (flat.Owner.BlueprintName=="PeatBank") mark.g=17;
            else if (flat.Owner.BlueprintName=="Duckboard") mark.g=18;
        }

        // A reflection borrows the actual displayed body and current pose.
        // Map a native pixel at the waterline back into that sprite's rect,
        // including mirroring, pivot, stride lift and reaction transforms.
        // No second view, camera, texture upload or animation clock.
        readonly struct FenPose
        {
            internal readonly Texture2D Page;
            internal readonly Vector4 Plane, Rect, Across, Up;

            internal FenPose(Transform grid,SpriteRenderer body,Sprite sprite,Vector2 feet,byte liquid,float weight)
            {
                Page=sprite.texture;
                var rect=sprite.rect;
                Rect=new Vector4(rect.x,rect.y,rect.width,rect.height);
                Plane=new Vector4(feet.x,feet.y+3,liquid,body.color.a*weight);
                Matrix4x4 pose=body.transform.worldToLocalMatrix * grid.localToWorldMatrix;
                var sole=pose.MultiplyPoint3x4(new Vector3(Plane.x,Plane.y,0)/16);
                float sx=body.flipX ? -sprite.pixelsPerUnit : sprite.pixelsPerUnit;
                float sy=body.flipY ? -sprite.pixelsPerUnit : sprite.pixelsPerUnit;
                var pivot=sprite.pivot;
                Across=new Vector4(pose.m00*sx/16,pose.m01*sx/16,sole.x*sx+pivot.x,1f/Page.width);
                Up=new Vector4(pose.m10*sy/16,pose.m11*sy/16,sole.y*sy+pivot.y,1f/Page.height);
            }
        }

        void ReflectTraveler(Zone zone,Entity player,AnimatedEntityRenderer actors,Vector2 feet,bool grounded)
        {
            FenPose pose=default;
            float weight=0;
            byte water=grounded ? shores.Mirror(feet,out weight) : (byte)0;
            if (water!=0 && actors && !player.HasTag("Flying") &&
                actors.NearbyBody(zone,player) is { } body &&
                body.sprite is { packed:false } sprite && sprite.texture)
                pose=new FenPose(_overlayTilemap.transform.parent,body,sprite,feet,water,weight);
            turfWind.Mirror(in pose);
            plantWind.Mirror(in pose);
        }

        // Both materials use the same continuous motion. Fog, actors, trees,
        // objects on the deck and interaction cues remain separate layers.
        internal void FenLight(Vector4 light,float rain)
        {
            if (!PaintingFen) return;
            var place=shores.Origin;
            place.w=rain;
            turfWind.Sky(light,place);
            plantWind.Sky(light,place);
        }
    }
}
