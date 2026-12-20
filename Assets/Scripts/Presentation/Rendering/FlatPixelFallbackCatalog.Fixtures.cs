using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatPixelFallbackCatalog
    {
        // Extra cells after the world glyph bank. The placement, opportunity cue,
        // lighting, visibility and collision still belong to the world owner.
        const int Tray = BackgroundIndex+1, Frame = Tray+3, Intake = Frame+4;
        const int Bench = Intake+1, Pot = Bench+1, Trough = Pot+1;
        const int Box = Trough+1, Chest = Box+1, Guard = Chest+1, Felt = Guard+1, Spring = Felt+1;
        const int Lamp = Spring+1, Quartz = Lamp+1, Beam = Quartz+1, OnSled = Beam+1, Vapor = OnSled+1, LastFixture = Vapor+3;
        internal const int BenchTop = 12, StillMouth = 14, TroughRim = 9;
        internal const int PanHeight = 8, ClothHeight = 12, IntakeHeight = 8;

        Tile WorkFixture(Entity owner, char? cue)
        {
            // Keep explicit visual variants and remembered cells on their
            // existing paths. Carryable kits acquire their silhouette on site.
            if (owner.GetPart<RenderPart>() is { } art && string.IsNullOrEmpty(art.VisualID)
                && string.IsNullOrEmpty(art.VisualVariant) && string.IsNullOrEmpty(art.GlyphVariants))
            {
                if (owner.GetPart<InstallablePart>()?.State == InstallablePart.Installed && owner.HasPart<PackableFixturePart>())
                {
                    if (owner.BlueprintName == "CampBox" && art.RenderString == "=" && owner.HasPart<ContainerPart>()) return _tiles[Box];
                    if (owner.BlueprintName == "BaseChest" && owner.HasPart<ContainerPart>()) return _tiles[Chest];
                    if (owner.BlueprintName == "CampGuard" && art.RenderString == "^" && owner.HasPart<FieldSiteDefensePart>()) return _tiles[Guard];
                }
                if (owner.HasPart<GasPoolPart>() && LooseCloud(owner))
                {
                    int density=owner.GetPart<GasPoolPart>().Density;
                    return _tiles[Vapor + (density<6 ? 0 : density<15 ? 1 : density<21 ? 2 : 3)];
                }
                // Both the beam and its runner kit can win the tile draw.
                // Preserve the load silhouette when their ordering changes.
                if (owner.BlueprintName is "CargoSled" or "FallenBeam")
                {
                    var load = owner.GetPart<CargoSledPart>()?.Load ?? owner;
                    if (load.BlueprintName == "FallenBeam")
                    {
                        var sled = load.GetPart<SledLoadPart>()?.Sled;
                        if (sled != null && sled.GetPart<CargoSledPart>()?.Load == load
                            && load.SpatialZone == sled.SpatialZone && load.SpatialZone is Zone zone
                            && zone.GetEntityCell(load) == zone.GetEntityCell(sled))
                            return _tiles[OnSled];
                        if (owner == load) return _tiles[Beam];
                    }
                }
                if (owner.BlueprintName == "HushStripLaid" && art.RenderString == "=" && owner.HasPart<HushStripPart>()) return _tiles[Felt];
                if (owner.BlueprintName == "SpringTrapLaid" && art.RenderString == "v" && owner.HasPart<SpringTrapPart>()) return _tiles[Spring];
                if (owner.BlueprintName == "PeatlanternCup" && art.RenderString == "!" && owner.HasPart<LightSourcePart>()) return _tiles[Lamp];
                if (owner.BlueprintName == EquipmentUtilityActions.GlowBlueprint && art.RenderString == "*" && owner.HasPart<LightSourcePart>()) return _tiles[Quartz];
            }
            if (owner.BlueprintName == "AlchemyStill" && owner.GetProperty(SpreadExplorationWorksites.RoleKey) == "still"
                && owner.HasPart<AlchemyStillPart>()
                && owner.HasPart<LiquidSettlingPart>() && owner.GetPart<RenderPart>() is { RenderString: "&" } still
                && string.IsNullOrEmpty(still.VisualID) && string.IsNullOrEmpty(still.VisualVariant)
                && string.IsNullOrEmpty(still.GlyphVariants)) return _tiles[Pot];
            if (owner.BlueprintName is "CampBench" or "CampStill" or "CampTrough"
                && owner.HasPart<PackableFixturePart>()
                && owner.GetPart<InstallablePart>()?.State == InstallablePart.Installed
                && owner.GetPart<RenderPart>() is RenderPart render
                && string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant)
                && string.IsNullOrEmpty(render.GlyphVariants))
            {
                if (owner.BlueprintName == "CampBench" && render.RenderString == "n" && owner.HasPart<ForgePart>()) return _tiles[Bench];
                if (owner.BlueprintName == "CampStill" && render.RenderString == "&" && owner.HasPart<AlchemyStillPart>()) return _tiles[Pot];
                if (owner.BlueprintName == "CampTrough" && render.RenderString == "U" && owner.HasPart<SteepTroughPart>()) return _tiles[Trough];
            }
            if (owner.BlueprintName == "CampPumpIntake" && owner.HasPart<CampPumpIntakePart>()
                && owner.GetPart<InstallablePart>()?.State == InstallablePart.Installed)
                return _tiles[Intake];
            if (owner.BlueprintName == "CampSettlingTray" && owner.HasPart<SettlingTrayPart>()
                && !PackableFixturePart.IsInertKit(owner))
                return _tiles[Tray + (cue == 'U' ? 2 : cue == 'u' ? 1 : 0)];
            if (owner.BlueprintName == "CampAwning" && owner.HasPart<SeedFramePart>())
                return _tiles[Frame + (cue == '=' ? 1 : cue == 'v' ? 2 : cue == '_' ? 3 : 0)];
            return null;
        }

        internal static bool LooseCloud(Entity owner)
            => owner.GetPart<GasPoolPart>() is { Stable:false, Density:>0 } gas
               && gas.ParentEntity == owner && owner.BlueprintName == gas.GasId+"Cloud"
               && owner.GetPart<RenderPart>() is { RenderString:"°" } art
               && string.IsNullOrEmpty(art.VisualID) && string.IsNullOrEmpty(art.VisualVariant)
               && string.IsNullOrEmpty(art.GlyphVariants);

        static void PaintFixtures(Color32[] pixels)
        {
            const int ink=0x241627, bark=0x573036, oak=0x9e5332, rim=0xe09a55, sun=0xffdc88;
            for (int i=Tray; i<=LastFixture; ++i)
            {
                int start=i/Columns*Height*AtlasWidth+i%Columns*Width;
                void Row(int x,int y,int n,int rgb)
                {
                    for(int k=0;k<n;k++)
                        pixels[start+x+k+y*AtlasWidth]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                }
                const int steel=0x59727b, silver=0xbdd9cb;
                if (i == Box || i == Chest)
                {
                    int top=i==Box ? 12 : 15;
                    for(int y=2;y<=top;y++)
                    {
                        int edge=y==top ? 2 : y==top-1 ? 1 : 0;
                        Row(edge,y,16-edge*2,ink);
                        if(y==2 || y==top || y==9) continue;
                        Row(1+edge,y,14-2*edge,y%3==0 ? bark : y==top-1 || y==10 ? rim : oak);
                        for(int x=2;x<14;x+=10)
                        {
                            Row(x,y,2,steel);
                            if(y==4 || y==10) Row(x,y,1,silver);
                        }
                    }
                    Row(6,8,4,ink); Row(6,9,4,ink); Row(7,9,2,sun); Row(7,8,2,rim);
                    continue;
                }
                if (i == Guard)
                {
                    for(int y=2;y<21;y++)
                    {
                        int x=1+(y-2)/4;
                        Row(x,y,3,ink); Row(13-x,y,3,ink);
                        Row(x+1,y,1,rim); Row(14-x,y,1,oak);
                        if(y>=9 && y<=15)
                        {
                            int width=y==9 ? 1 : y==10 ? 3 : 4;
                            Row(8-width,y,2*width,ink);
                            Row(9-width,y,2*width-2,y==14 ? sun : bark);
                            Row(7,y,1,steel);
                        }
                    }
                    Row(0,17,16,ink); Row(1,18,14,rim); Row(3,19,9,ink);
                    Row(5,16,6,oak); Row(7,12,2,silver);
                    continue;
                }
                if (i >= Vapor)
                {
                    // Independent curls disappear from the outside as the
                    // actual cloud loses density. The gas owns its tint.
                    for(int puff=0;puff<=i-Vapor;puff++)
                    {
                        int x=puff switch { 0=>6, 1=>2, 2=>9, _=>4 };
                        int y=6+3*puff;
                        Row(x-1,y,5,0xb1b1b1); Row(x+4,y+1,2,0xffffff);
                        Row(x+5,y+2,1,0xffffff); Row(x+1,y+3,4,0xcfcfcf);
                        Row(x,y+2,1,0xffffff); Row(x+1,y+1,2,0x9f9f9f);
                    }
                    continue;
                }
                if (i == Beam || i == OnSled)
                {
                    if (i == OnSled)
                    {
                        Row(0,1,15,ink); Row(1,2,14,rim); Row(1,3,14,bark);
                        Row(13,4,3,oak); Row(14,5,2,rim);
                    }
                    int h0=i==Beam ? 2 : 4;
                    for(int k=0;k<13;k++)
                    {
                        int y=h0+k/4;
                        for(int j=0;j<7;j++) Row(k,y+j,1,j==0 || j==6 ? ink :
                            k==4 || k==9 ? steel : j==5 ? rim : j==1 || j==3 ? bark : oak);
                    }
                    Row(12,h0+4,3,ink); Row(12,h0+5,3,rim); Row(12,h0+6,3,oak);
                    Row(12,h0+7,3,rim); Row(12,h0+8,3,ink);
                    continue;
                }
                if (i == Felt)
                {
                    for(int y=1;y<=7;y++)
                    {
                        Row(0,y,16,ink);
                        if(y==1 || y==7) continue;
                        Row(1,y,14,y%2==0 ? 0x43415a : 0x292638);
                        for(int x=2;x<=13;x+=11) Row(x,y,1,y%2==0 ? silver : steel);
                    }
                    continue;
                }
                if (i == Spring)
                {
                    Row(2,1,12,ink); Row(0,2,16,ink); Row(1,3,14,steel); Row(2,4,12,ink);
                    Row(5,4,6,oak); Row(6,5,4,rim);
                    for(int x=1;x<16;x+=3)
                    {
                        Row(x,4,2,steel); Row(x,5,1,silver); Row(x,6,1,ink);
                    }
                    continue;
                }
                if (i == Lamp)
                {
                    for(int y=1;y<7;y++)
                    {
                        int d=y==1 ? 2 : y==2 ? 1 : 0;
                        Row(3+d,y,10-d*2,ink);
                        if(y>1) Row(4+d,y,8-d*2,y==6 ? sun : y==5 ? 0xbee881 : bark);
                    }
                    Row(6,7,4,0x74b074); Row(7,8,2,0xdefaac); Row(8,9,1,sun);
                    continue;
                }
                if (i == Quartz)
                {
                    Row(3,1,10,ink);
                    for(int x=3;x<=12;x+=4)
                    {
                        int peak=x==7?9:6;
                        for(int y=2;y<peak;y++)
                        {
                            int dx=x+y/4;
                            Row(dx-1,y,y==peak-1 ? 2 : 4,0x397496);
                            Row(dx,y,1,y==peak-1 ? 0xfafff4 : 0x91f5ef);
                        }
                    }
                    continue;
                }
                if (i == Bench || i == Trough)
                {
                    bool low = i == Trough;
                    int surface = low ? TroughRim : BenchTop;
                    for (int y=1; y<surface-1; y++)
                    {
                        int inset = low ? 2 : 1+y/4;
                        Row(inset,y,3,ink); Row(13-inset,y,3,ink);
                        if (y==1) continue;
                        Row(inset+1,y,1,oak); Row(14-inset,y,1,bark);
                    }
                    if (low)
                    {
                        // Tarred interior behind the stave facing and two iron bands.
                        for (int y=3; y<=surface+2; ++y)
                        {
                            int d = y==3 || y==surface+2 ? 2 : y==4 || y==surface+1 ? 1 : 0;
                            Row(d,y,16-2*d,ink);
                            Row(d+1,y,14-2*d,y>=surface-1 ? bark : y%2==0 ? oak : 0x743b2b);
                            if(y<=surface-1) { Row(3,y,2,ink); Row(11,y,2,ink); Row(3,y,1,0x73909e); Row(11,y,1,0x73909e); }
                        }
                        Row(2,surface+2,12,rim); Row(2,surface+1,12,ink); Row(1,surface,14,ink);
                        Row(1,surface-1,14,rim); Row(2,surface-1,4,sun);
                    }
                    else
                    {
                        Row(4,4,8,ink); Row(4,5,8,oak); Row(4,6,8,ink);
                        for(int y=surface-4; y<=surface; ++y) Row(0,y,16,ink);
                        Row(1,surface-3,14,bark); Row(1,surface-2,14,oak); Row(1,surface-1,14,rim);
                        Row(2,surface-1,4,sun); Row(2,surface-3,1,sun); Row(13,surface-3,1,sun);
                        Row(11,surface-2,2,ink); Row(10,surface-1,4,0x63737d); Row(10,surface,4,0xbac8c5);
                    }
                    continue;
                }
                if (i == Pot)
                {
                    // Copper kettle, arch and receiving cup. The fixed throat
                    // and drip point are the anchors used by DistillAt.
                    Row(0,1,16,ink); Row(1,2,14,oak); Row(0,3,16,ink);
                    for(int y=4; y<=11; ++y)
                    {
                        int d = y==4 || y==11 ? 2 : y==5 || y==10 ? 1 : 0;
                        Row(d,y,11-2*d,ink); Row(d+1,y,9-2*d,bark);
                        Row(d+1,y,7-2*d,y==9 ? rim : oak); Row(d+2,y,1,y==9 ? sun : rim);
                    }
                    for(int y=11;y<18;y++) { Row(4,y,4,ink); Row(5,y,2,oak); Row(5,y,1,rim); }
                    Row(3,StillMouth-1,6,ink); Row(3,StillMouth,6,sun);
                    for(int y=StillMouth;y<18;y++) { Row(12,y,3,ink); Row(13,y,1,rim); }
                    Row(5,18,10,ink); Row(6,19,8,ink); Row(5,17,9,oak); Row(6,18,7,rim);
                    for(int x=7;x<13;x+=2) {Row(x,16,1,oak); Row(x,18,1,sun);}
                    for(int y=4;y<8;y++){Row(11,y,5,ink);Row(12,y,3,0x456172);}
                    Row(11,7,5,0xc6d6c5); Row(13,StillMouth,1,sun);
                    continue;
                }
                if (i == Intake)
                {
                    // Two bank stakes, a cross-brace, and a steel pipe socket.
                    for (int x = 2; x <= 11; x += 9)
                    {
                        Row(x-1,1,5,ink);
                        for (int y=2; y<11; y++)
                        {
                            Row(x,y,3,ink);
                            Row(x+1,y,1,y==9 ? sun : oak);
                        }
                        Row(x,11,3,ink);
                    }
                    Row(0,4,16,ink); Row(0,5,16,bark); Row(0,6,16,rim); Row(0,7,16,ink);
                    Row(3,5,1,sun); Row(12,5,1,sun);
                    Row(5,3,6,ink); Row(4,4,8,ink); Row(5,4,6,0x546471);
                    Row(4,5,8,ink); Row(5,5,6,0x98b5b9); Row(6,5,4,ink);
                    Row(4,6,8,ink); Row(5,6,6,0x98b5b9); Row(6,6,4,0x284153);
                    Row(5,7,6,ink); Row(6,7,4,0xc5dace);
                    continue;
                }
                bool cloth=i>=Frame;
                int h=cloth?ClothHeight:PanHeight;
                for(int side=0;side<2;side++)
                {
                    int leg=side==0?2:11;
                    Row(leg-1,1,5,ink);
                    for(int y=2;y<=(cloth?19:h);y++)
                    {
                        Row(leg,y,3,ink);
                        Row(leg+1,y,1,y%5==0?rim:oak);
                    }
                    if(cloth) { Row(leg,18,3,rim); Row(leg,17,3,bark); }
                }
                if(cloth)
                {
                    bool rain=i>=Frame+2;
                    Row(1,16,14,ink); Row(2,16,12,rim);
                    Row(3,15,10,rain?0x5499a8:0xc87943);
                    Row(4,14,8,rain?0x396185:0x914234);
                    Row(5,13,6,rain?0x183951:bark);
                    Row(2,6,12,ink); Row(3,6,10,oak);
                    if (i==Frame+1) { Row(4,15,8,sun); Row(5,14,5,rim); }
                    if (i==Frame+2) { Row(6,14,4,0xacf5f3); Row(8,13,1,0x49cffb); }
                }
                Row(1,h-3,14,ink); Row(0,h-2,16,ink); Row(0,h-1,16,ink);
                Row(0,h,16,ink); Row(1,h+1,14,ink);
                Row(2,h-2,12,oak); Row(1,h-1,14,rim); Row(1,h,14,bark);
                Row(2,h+1,12,cloth?oak:rim);
                Row(2,h-1,3,sun); Row(12,h-2,1,bark);
                if(!cloth && i>Tray)
                {
                    Row(4,h,8,0xd39744); Row(6,h+1,4,sun); Row(8,h+2,1,0xfff2b0);
                    if(i==Tray+2) { Row(3,h+1,3,sun); Row(11,h+1,2,sun); }
                }
            }
        }
    }
}
