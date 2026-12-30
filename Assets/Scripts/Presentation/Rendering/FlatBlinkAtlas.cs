using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // Draw lids only on known, exposed eyes. Frame numbers are local to the
    // displayed art, never inferred from an actor's species or hidden state.
    internal sealed class FlatBlinkAtlas : IDisposable
    {
        // Change only eyelid duration. Match the longer still portion to
        // the faster sample rate so a four-second watch stays four seconds.
        internal const int BlinkRate=4;
        private const int W=16, H=24, Columns=16;
        private const string Relief="Peat Works relief", Walking="Peat Works traveler";
        private readonly Dictionary<(string,int),int> indices=new();
        private readonly Dictionary<Sprite,int> known=new();
        private readonly Texture2D sheet;
        private readonly Sprite[] halves, closed;
        private readonly Tile[] tiles;
        private readonly Sprite clear;
        private readonly bool moving;

        // Coordinates are from the upper left of the source frame. A single
        // point has no second x. Width and height describe each eye separately.
        private readonly struct Lid
        {
            internal readonly int X, Other, Y, Color, Width, Height, RightDrop;
            internal Lid(int x,int other,int y,int color,int width=1,int height=1,int rightDrop=0)
            { X=x; Other=other; Y=y; Color=color; Width=width; Height=height; RightDrop=rightDrop; }
        }

        internal FlatBlinkAtlas(bool moving)
        {
            this.moving=moving;
            var draws=new List<Lid>();
            void Register(string source,int frame,Lid lid)
            {
                indices.Add((source,frame),draws.Count);
                draws.Add(lid);
            }
            void Face(string source,int left,int right,int y,int skin,int frame=0)
                => Register(source,frame,new Lid(left,right,y,skin));

            // The hooded traveler's two vertical glints narrow before closing.
            var traveler=new Lid(9,11,6,0x221829,1,2);
            Lid[] people={
                new(8,10,7,0x221829,1,2), new(6,9,7,0xb7754e),
                new(8,10,5,0x221829,1,2), new(8,-1,8,0xd68c58),
                new(10,-1,6,0xc87e53), new(8,11,5,0xd68c58),
                new(7,10,5,0xc87e53), new(6,9,5,0xc87e53),
                new(7,10,5,0xc87e53), new(7,10,6,0xc87e53),
                new(7,10,6,0xc87e53), new(7,10,5,0xc87e53),
                new(7,10,5,0xc87e53), new(7,10,13,0xc87e53),
                new(7,10,13,0xc87e53), new(6,9,5,0xc87e53),
                new(6,9,5,0xc87e53), new(6,9,4,0xc87e53),
                new(6,10,8,0xa76543), new(6,9,8,0xb7754e),
                new(7,10,7,0xb7754e)
            };
            Register(moving?Walking:Relief,moving?0:PeatWorksPalette.Traveler,traveler);
            if(moving) Register(Walking,PeatWorksFigures.StairRow,new Lid(6,9,6,0x221829,1,2));
            for(int i=0;i<people.Length;i++)
                Register(moving?Walking:Relief,moving?i+1:PeatWorksPalette.Residents+i,people[i]);

            // The same opening art can be a walking view or the native tile
            // retained when a motion sheet is unavailable.
            Face("opening-base",9,-1,6,0xcbac76);
            Face("opening-base",8,-1,6,0xcbac76,9);
            Face("opening-cast",11,-1,15,0xa97542,1);
            Face("opening-cast",13,-1,17,0xa97542,2);
            Face("opening-cast",12,-1,14,0xa97542,3);

            if (!moving)
            {
                // Traveling people, amphibians, side views and field workers.
                Face(Relief,6,9,6,0x996138,PeatWorksPalette.CourtGuards);
                Face(Relief,6,9,6,0x855234,PeatWorksPalette.CourtGuards+1);
                Face(Relief,10,-1,7,0x835733,PeatWorksPalette.CourtCourier);
                Face(Relief,10,-1,7,0x835733,PeatWorksPalette.YardPorter);
                Face(Relief,10,-1,10,0x772825,PeatWorksPalette.Snake);
                Face(Relief,11,-1,8,0x254637,PeatWorksPalette.Adder);
                Register(Relief,PeatWorksPalette.Toad,new Lid(5,12,11,0xb22f2c,1,2));
                Register(Relief,PeatWorksPalette.ReedFrog,new Lid(3,10,12,0x306d58,3,3));
                Register(Relief,PeatWorksPalette.Banded,new Lid(4,10,11,0x913733,3,2));
                Register(Relief,PeatWorksPalette.Gin,new Lid(3,9,11,0x397756,3,3));
                Face("The Beating",6,10,7,0x653529);
                Register("The Beating",1,traveler);
                Face("north-works",12,-1,11,0x233c32,5);
                Face("wild_magpie",11,-1,7,0x292d3e);
                Face("north-works",12,-1,13,0x385134,6);
                Face("farmer",10,-1,5,0xb97745);
                Face("east-kitchen-cook",5,-1,5,0xbf8253);
                for (int i=0;i<3;i++)
                {
                    Face("settlement-keepers",10,-1,6,0xc59c6b,i);
                    if (i<2) Face("shared-specialists",10,-1,6,0xc59c6b,i);
                }
                Face("reedback-grazer",2,-1,14,0x946235);
                Face("shambler",10,-1,7,0x805775);
                Face("maw-toad",8,12,13,0x896539);
                Register("profile_maw_toad",0,new Lid(5,12,13,0xa36240,1,2));
                Face("profile_glasspane_frog",11,-1,15,0x396144);
                Register("reedfrog",0,new Lid(4,10,12,0x527035,2,2));
                // The bandfrog faces diagonally. Its second eye is one row lower.
                Register("bandfrog",0,new Lid(9,12,12,0x252a29,2,2,1));
                Face("cascade_father_sheet",5,10,14,0x233a39);
                Face("glasspane_frog_sheet",5,10,15,0x396144);
                Face("yellowfoot_wayfarer_sheet",7,9,21,0x69643b);
                Face("wardline_sheet",6,10,21,0x3e542d);
                Face("sari_snake_sheet",6,10,21,0x50332e);
                Register("wild_sari_snake",0,new Lid(6,-1,9,0x322439,1,2));
                Register("scorpion_sand",0,new Lid(6,9,15,0x773927));
                Register("wild_scorpion",0,new Lid(5,8,15,0x5a2429));
                // Square icons are centered with four pixels above and below.
                void Square(string source,int left,int right,int y,int skin,int width=1)
                    => Register(source,0,new Lid(left,right,y+4,skin,width));
                void Pair(string source,int y,int skin) => Square(source,6,9,y,skin);
                foreach (string name in new[]{"merchant","weaponsmith","elder","apothecary","arcanist",
                    "armorer","cave_hermit","desert_hermit","jungle_hermit","provisioner","ruins_hermit","undertaker"})
                    Pair(name,3,0xaa987e);
                Pair("catacomb_warden",3,0xb9ac9b);
                Square("curation_half_set",7,9,3,0xa69e87);
                Pair("marceline",3,0x888998);
                Pair("village_child",6,0xaa987e);
                Pair("plaque_tender",5,0xb5a288);
                Square("encased_elder",5,8,5,0x635849);
                foreach (string name in new[]{"concord_factor","peat_cutter","recension_scribe","salt_master",
                    "tent_right_host","morrowfast_nemm","morrowfast_hesta","morrowfast_vennit","morrowfast_pell",
                    "morrowfast_orrit","morrowfast_sella","morrowfast_farra","morrowfast_edden"})
                    Pair(name,5,0xad8d71);
                foreach (string name in new[]{"curation_intake_filer","curation_junior_indexer","curation_sorter",
                    "filer_clerk","gantry_registrar"}) Pair(name,5,0x282a32);
                foreach (string name in new[]{"ambush_bandit","desert_bandit"}) Pair(name,4,0x724428);
                foreach (string name in new[]{"ancient_guardian","vault_sentinel","brass_husk"})
                    Square(name,7,-1,3,0x252529,2);
                Square("sodden_passage_guard",7,-1,2,0xb19169,2);
                Square("canopy_strangler",7,-1,5,0x396034);
                Square("choir_tendril",7,-1,5,0x396034);
                Pair("stone_golem",3,0x664e32);
                Square("pale_stalker",13,-1,6,0x426c72);
                Pair("obsidian_brute",3,0x462449);
                Pair("palimpsest_echo",4,0x41478c);
                Square("pricklebrow_gecko",11,-1,4,0x25334d);
                Square("wild_pricklebrow_gecko",12,-1,6,0x292760);
                Pair("sky_sari",4,0xbaaa96);
                Square("profile_sky_sari",10,-1,4,0xa7999e);
                Square("riverwarden",2,-1,10,0x344632);
                Square("wild_riverwarden",7,-1,7,0x243235,2);
                Square("bloomed_warden",5,8,2,0x9e9fae);
                Square("bloomed_hound",1,-1,10,0xa6acac);
                Square("cave_bat",7,-1,4,0x15131d);
                Register("wild_cave_bat",0,new Lid(6,9,8,0x14141b,1,2));
                Square("cave_bear",13,-1,6,0x70432a);
                Pair("cave_slime",9,0x495f3b);
                Pair("charred_husk",3,0x452b27);
                Square("desert_prowler",13,-1,6,0x77787c);
                Pair("giant_spider",7,0x395a3c);
                Pair("wild_giant_spider",9,0x171420);
                Square("wild_sima_steward",6,-1,4,0x532639);
                Pair("glowmaw",9,0xab783b);
                Square("helmwood_frog",5,10,5,0x685737);
                Square("summit_singer",5,10,5,0x5e6233);
                Square("profile_summit_singer",4,12,4,0x945733);
                Square("ice_wight",5,9,3,0x87a0ae);
                Pair("jungle_ape",3,0x396034);
                Square("jungle_stalker",13,-1,6,0x396034);
                foreach (string name in new[]{"marlback_breacher","marlback_tunnelguard","marlback_wallkeeper"})
                    Pair(name,9,0x596654);
                Pair("ruin_scavenger",4,0x17171b);
                Square("sand_wurm",6,10,4,0x74747a);
                Square("skeletal_sentry",6,8,2,0x656e79);
                Pair("sleeping_troll",3,0x495a3b);
                Square("spore_shambler",4,10,7,0x34482e);
                Pair("grib",6,0x447c42);
                Pair("mogu",6,0x344633);
                Pair("nam",6,0x4b3a27);
                Pair("pale_curator",4,0x2d3033);
                Pair("saccharine_envoy",4,0xa58444);
                Pair("sien",6,0xaba8a1);
                Pair("sopp",6,0x16161c);
                Pair("stillleaf_indexer",4,0x36414c);
                Pair("stillleaf_searcher",4,0x111726);
                Pair("dirt_gnome",6,0x573526);
                Square("furrowstalker",11,-1,8,0x251e1a);
                Square("wild_furrowstalker",11,-1,8,0x251e1a);
                Pair("soot_gremlin",7,0x17151d);
                Square("spread_latchcoil",8,-1,7,0x304831);
                Square("tatterjay",6,-1,5,0x28625e);
                Pair("mosshulk",3,0x334633);
                Pair("glass_scorpion",7,0x426c72);
                Pair("rune_cultist",4,0x32213d);
                Pair("rotling",9,0x365138);
                Square("brittle_hound",13,-1,6,0x85848b);
                Square("wild_brittle_hound",10,-1,6,0x171821);
                Pair("glassblown_drifter",4,0x682f2c);
            }

            int width=Columns*W, height=((draws.Count*2+Columns)/Columns)*H;
            var pixels=new Color32[width*height];
            for (int i=0;i<draws.Count;i++)
            {
                var lid=draws[i];
                for(int stage=0;stage<2;stage++)
                {
                    int slot=i*2+stage;
                    int offset=(slot/Columns*H+H-1-lid.Y)*width+slot%Columns*W;
                    int c=lid.Color;
                    for(int side=0;side<2;side++)
                    {
                        int left=side==0 ? lid.X : lid.Other;
                        if (left<0) continue;
                        int top=offset-(side==0 ? 0 : lid.RightDrop*width);
                        for (int y=0;y<lid.Height;y++)
                        for (int x=0;x<lid.Width;x++)
                        {
                            if(stage==0 && y*2>=lid.Height)continue;
                            int a=stage==0 && lid.Height==1 ? 126 : 255;
                            int value=lid.Height>1 && y==lid.Height-1 ? 0x211922 : c;
                            pixels[top+left+x-y*width]=new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,(byte)a);
                        }
                    }
                }
            }
            sheet=new Texture2D(width,height,TextureFormat.RGBA32,false)
            { name="Living eyelids", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave };
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            halves=new Sprite[draws.Count];
            closed=new Sprite[draws.Count];
            if(!moving)
            {
                tiles=new Tile[draws.Count];
                clear=Frame(draws.Count*2);
            }
        }

        internal int Identify(Sprite sprite)
        {
            if (!sprite) return -1;
            if (known.TryGetValue(sprite,out int found)) return found;
            var rect=sprite.rect;
            string name=sprite.texture.name;
            int id=(int)rect.x/W;
            if(name==Relief) id=PeatWorksPalette.LocalFrame(rect);
            if(name==Walking) id=id==0 ? (int)rect.y/H : -1;
            if(name=="The Beating") id=BeatingRelief.FaceOf(sprite);
            if(rect.width!=16 || (rect.height!=16 && rect.height!=24) || !indices.TryGetValue((name,id),out found))
                found=-1;
            return known[sprite]=found;
        }

        private Sprite Frame(int id)
        {
            var result=Sprite.Create(sheet,new Rect(id%Columns*W,id/Columns*H,W,H),
                new Vector2(.5f,moving ? 0f : .5f),16,0,SpriteMeshType.FullRect);
            result.hideFlags=HideFlags.HideAndDontSave;
            return result;
        }

        internal Sprite Pose(int index,bool shut)
        {
            var poses=shut ? closed : halves;
            if (!poses[index]) poses[index]=Frame(index*2+(shut?1:0));
            return poses[index];
        }

        private sealed class BlinkTile : Tile
        {
            internal Sprite[] Cycle;
            public override bool GetTileAnimationData(Vector3Int pos,ITilemap map,ref TileAnimationData data)
            {
                int seed=PeatWorksRelief.Pattern(pos.x,pos.y);
                data.animatedSprites=Cycle;
                data.animationSpeed=BlinkRate*(15f+seed*.26f);
                data.animationStartTime=seed*.09f;
                return true;
            }
        }

        internal static Sprite[] BlinkFrames(int period,Sprite open,Sprite half,Sprite shut)
        {
            var frames=new Sprite[period*BlinkRate];
            Array.Fill(frames,open);
            frames[^4]=frames[^1]=half;
            frames[^3]=frames[^2]=shut;
            return frames;
        }

        // Existing bird and grazer clips also have a head motion. Preserve
        // the exact holds of all other poses, shortening only the closed eye.
        internal static Sprite[] WithShortBlink(Sprite[] poses,int blink)
        {
            var frames=new Sprite[poses.Length*BlinkRate];
            for(int i=0;i<poses.Length;i++)
                Array.Fill(frames,i==blink ? poses[0] : poses[i],i*BlinkRate,BlinkRate);
            frames[blink*BlinkRate]=poses[blink];
            return frames;
        }

        internal Tile Cycle(int index)
        {
            if (tiles[index]) return tiles[index];
            var tile=ScriptableObject.CreateInstance<BlinkTile>();
            tile.sprite=clear;
            tile.hideFlags=HideFlags.HideAndDontSave;
            tile.flags=TileFlags.None;
            tile.colliderType=Tile.ColliderType.None;
            tile.Cycle=BlinkFrames(84,clear,Pose(index,false),Pose(index,true));
            return tiles[index]=tile;
        }

        public void Dispose()
        {
            static void Drop(Object o)
            {
                if(!o)return;
                if(Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
            }
            if(tiles!=null) foreach (var tile in tiles) Drop(tile);
            foreach(var pose in halves) Drop(pose);
            foreach(var pose in closed) Drop(pose);
            Drop(clear);
            Drop(sheet);
            known.Clear();
        }
    }
}
