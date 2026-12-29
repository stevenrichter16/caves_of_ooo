from pathlib import Path
import re,uuid
r=Path('/Users/steven/caves-of-ooo')
def write(rel,s,meta):
 p=r/rel;p.write_text(s)
 if not p.with_suffix(p.suffix+'.meta').exists():p.with_suffix(p.suffix+'.meta').write_text(re.sub(r'guid: [0-9a-f]+','guid: '+uuid.uuid4().hex,(r/meta).read_text()))
families=['ground','path','wall','desk','counter','registrar','wayboard']
s=(r/'Assets/Scripts/Presentation/Rendering/LastCounterVoxelKitLibrary.cs').read_text().replace('LastCounter','Gantry').replace('lastcounter','gantry')
s=s.replace('{ "ground", "wall", "sign", "envoy" }','{ '+', '.join('"'+x+'"' for x in families)+' }').replace('variants of 4 families','variants of 7 families')
s=s.replace('bool isGround = e.Id.StartsWith("gantry-ground-", StringComparison.Ordinal);','bool isGround = e.Id.StartsWith("gantry-ground-", StringComparison.Ordinal)||e.Id.StartsWith("gantry-path-", StringComparison.Ordinal);')
a=s.index('                case "ground": offset');b=s.index('                default:',a)
s=s[:a]+''.join('                case "'+f+'": offset = '+str(i*4)+'; break;\n' for i,f in enumerate(families))+s[b:]
a=s.index('            switch (blueprint)');s=s[:a]+'''            switch (blueprint)
            {
                case "Floor":case "Grass":return "ground";case "RoadStone":return "path";
                case "GantryTimberWall":return "wall";case "GantryRegistryDesk":return "desk";
                case "GantryExchangeCounter":return "counter";case "GantryRegistrar":return "registrar";
                case "GantryWayboard":return "wayboard";default:return null;
            }
        }
    }
}
'''
write('Assets/Scripts/Presentation/Rendering/GantryVoxelKitLibrary.cs',s,'Assets/Scripts/Presentation/Rendering/LastCounterVoxelKitLibrary.cs.meta')
s=(r/'Assets/Editor/Scenarios/LastCounterVoxelKitBuilder.cs').read_text().replace('LastCounter','Gantry').replace('lastcounter','gantry')
s=s.replace('{ "ground", "wall", "sign", "envoy" }','{ '+', '.join('"'+x+'"' for x in families)+' }').replace('Entry>(16)','Entry>(28)')
s=s.replace('kind = family == "ground" ?','kind = family == "ground" || family == "path" ?')
a=s.index('        private static void BuildFamily');b=s.index('        private static void Box',a)
s=s[:a]+r'''        private static void BuildFamily(string family,int variant)
        {
            switch(family)
            {
                case "ground":case "path":
                    float thickness=.07f+variant*.008f;
                    Box(new Vector3(0,-thickness*.5f,0),new Vector3(1,thickness,1),family=="ground"?111:64);break;
                case "wall":
                    // One broad board plane, two uprights. The native single-cell
                    // wall owns solidity and burning; no tiny alternating bricks.
                    Box(new Vector3(0,.48f,0),new Vector3(1,.96f,.58f),102);
                    float post=.13f+variant*.015f;
                    Box(new Vector3(-.40f,.53f,0),new Vector3(post,1.06f,.68f),12);
                    Box(new Vector3(.40f,.53f,0),new Vector3(post,1.06f,.68f),12);break;
                case "desk":
                    Box(new Vector3(0,.66f,0),new Vector3(.96f,.15f,.76f),102);
                    Box(new Vector3(-.32f,.30f,0),new Vector3(.16f,.60f,.60f),102);
                    Box(new Vector3(.32f,.30f,0),new Vector3(.16f,.60f,.60f),102);
                    Box(new Vector3(-.08f+variant*.04f,.755f,.06f),new Vector3(.40f,.04f,.32f),108);break;
                case "counter":
                    Box(new Vector3(0,.38f,0),new Vector3(.90f,.76f,.78f),102);
                    Box(new Vector3(0,.82f,0),new Vector3(1,.14f,.92f),32);
                    Box(new Vector3(-.27f+variant*.04f,.96f,.12f),new Vector3(.29f,.14f,.30f),32);break;
                case "registrar":
                    Box(new Vector3(-.12f,.245f,0),new Vector3(.17f,.49f,.23f),12);
                    Box(new Vector3(.12f,.245f,0),new Vector3(.17f,.49f,.23f),12);
                    Box(new Vector3(0,.77f,0),new Vector3(.44f+variant*.012f,.65f,.33f),35);
                    Box(new Vector3(0,1.29f,.035f),new Vector3(.30f,.32f,.28f),35);
                    Box(new Vector3(0,1.46f,.025f),new Vector3(.35f,.07f,.31f),12);
                    Box(new Vector3(-.29f,.89f,.12f),new Vector3(.13f,.26f,.22f),35);
                    Box(new Vector3(.29f,.89f,.12f),new Vector3(.13f,.26f,.22f),35);
                    Box(new Vector3(0,.92f,.26f),new Vector3(.40f,.30f,.09f),12);
                    Box(new Vector3(-.08f,1.32f,.19f),new Vector3(.04f,.04f,.03f),12);
                    Box(new Vector3(.08f,1.32f,.19f),new Vector3(.04f,.04f,.03f),12);break;
                case "wayboard":
                    Box(new Vector3(0,.80f,0),new Vector3(.16f,1.60f,.18f),12);
                    Box(new Vector3(-.12f,1.60f+variant*.025f,0),new Vector3(.76f,.21f,.19f),32);
                    Box(new Vector3(.12f,1.25f+variant*.02f,0),new Vector3(.76f,.21f,.19f),32);
                    Box(new Vector3(-.10f,.93f,0),new Vector3(.70f,.18f,.19f),32);break;
                default:throw new ArgumentException("Unknown Gantry family",nameof(family));
            }
        }

''' + s[b:]
write('Assets/Editor/Scenarios/GantryVoxelKitBuilder.cs',s,'Assets/Editor/Scenarios/LastCounterVoxelKitBuilder.cs.meta')
