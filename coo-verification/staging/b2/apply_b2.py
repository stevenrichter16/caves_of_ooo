C='/Users/steven/coo-verification/clone'
def patch(rel, old, new, count=1):
    p=f'{C}/{rel}'; s=open(p).read(); assert s.count(old)==count, (rel, s.count(old), old[:70]); open(p,'w').write(s.replace(old,new)); print('patched', rel)
R='Assets/Scripts/Gameplay/World/MorrowfastSceneRuntime.cs'
patch(R, 'if(existing!=null){if(existing.Revision!=1)return false;MorrowfastContent.EnsureRegistered();RestoreInteriors(zone);return MorrowfastFaunaPart.EnsureHabitat(zone);}',
         'if(existing!=null){if(existing.Revision!=1)return false;MorrowfastContent.EnsureRegistered();RestoreInteriors(zone);NameTerrain(zone,MorrowfastSceneDefinition.Load());return MorrowfastFaunaPart.EnsureHabitat(zone);}')
patch(R, '                e.GetPart<RenderPart>().RenderLayer=0;\n', '                e.GetPart<RenderPart>().RenderLayer=0;NameTerrain(e,c.solid,c.opaque,c.interior);\n')
patch(R, '        private static Entity CreateProp(MorrowfastSceneDefinition.OwnerSpec o,EntityFactory factory)\n', '''        // B.2 (Docs/BREADTH-PASS.md): Morrowfast stands on the Grovelands' edge (tier 3), not on the Stump.
        // Its land cells stay TepuiStone for the voxel mapping, but they read as what they show:
        // grass outdoors, pale flagstones indoors, pale stone where a wall stands. Applied on fresh
        // install and on every upgrade of a cached zone, so older saves read the same.
        public const string GroundName="grove turf",FloorName="flagstone floor",WallName="house wall";
        public const string GroundText="Short grass over hard-packed ground, worn to bare earth along the lanes between the houses.";
        public const string FloorText="Pale flagstones, swept, a little warmer than the ground outside.";
        public const string WallText="Pale stone, laid thick against the weather.";
        private static void NameTerrain(Entity e,bool solid,bool opaque,bool interior)
        {
            if(e==null||e.BlueprintName!="TepuiStone")return;
            bool wall=solid&&opaque;
            var r=e.GetPart<RenderPart>();if(r!=null)r.DisplayName=wall?WallName:interior?FloorName:GroundName;
            var x=e.GetPart<ExaminablePart>();if(x!=null)x.Text=wall?WallText:interior?FloorText:GroundText;
        }
        /// <summary>Name every authored land cell of a Morrowfast zone; returns how many were named.</summary>
        public static int NameTerrain(Zone zone,MorrowfastSceneDefinition d)
        {
            if(zone==null||d?.cells==null)return 0;int n=0;
            foreach(var c in d.cells)
            {
                if(c.water)continue;var cell=zone.GetCell(c.x,c.y);if(cell==null)continue;
                for(int i=0;i<cell.Objects.Count;i++){var o=cell.Objects[i];if(o.HasTag(TerrainTag)&&o.BlueprintName=="TepuiStone"){NameTerrain(o,c.solid,c.opaque,c.interior);n++;}}
            }
            return n;
        }
        private static Entity CreateProp(MorrowfastSceneDefinition.OwnerSpec o,EntityFactory factory)
''')
print('B.2 applied')
