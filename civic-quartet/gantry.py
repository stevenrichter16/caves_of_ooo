from pathlib import Path
import json,re,uuid
r=Path('/Users/steven/caves-of-ooo')
def write(rel,content,meta):
 p=r/rel;p.write_text(content)
 if not p.with_suffix(p.suffix+'.meta').exists():p.with_suffix(p.suffix+'.meta').write_text(re.sub(r'guid: [0-9a-f]+','guid: '+uuid.uuid4().hex,(r/meta).read_text()))
s=(r/'Assets/Scripts/Gameplay/World/Generation/FirstTentCompositionPlan.cs').read_text()
s=s.replace('FirstTent','Gantry').replace('First Tent','Gantry').replace('Overworld.5.17.0','Overworld.7.8.0')
s=s.replace('public const string ZoneID="Overworld.7.8.0";', 'public const string ZoneID="Overworld.7.8.0";\n        public const string ProfileID="CrossroadsExchange";')
s=s.replace('        public int OathX{get;}public int OathY{get;}','')
a=s.index('        private GantryCompositionPlan(int seed)');b=s.index('        private void AddRoom',a)
s=s[:a]+r'''        private readonly Dictionary<string,(int x,int y)> serviceCells=new Dictionary<string,(int x,int y)>();
        private GantryCompositionPlan(int seed)
        {
            Rooms=rooms.AsReadOnly();Profile=profile.AsReadOnly();var rng=new Random(FormationSelector.StableIndex(ZoneID+":"+seed,int.MaxValue));
            int formation=FormationSelector.StableIndex(ZoneID+":"+seed+":formation",3);
            FormationName=formation==0?"CrossingExchange":formation==1?"CaravanForecourt":"RegistryCrossing";
            // Semantic roles change corners, facing the common crossing.
            // Width follows the activity rather than a shared lot size.
            string[][] roles={new[]{"ExchangeFloor","RegistryOffice","CaravanRest","Household"},new[]{"CaravanRest","RegistryOffice","ExchangeFloor","Household"},new[]{"RegistryOffice","ExchangeFloor","Household","CaravanRest"}};
            for(int i=0;i<4;i++)
            {
                string role=roles[formation][i];int width=role=="ExchangeFloor"?18:role=="CaravanRest"?19:role=="RegistryOffice"?14:11;
                int x=(i%2==0?8:53)+rng.Next(3),y=i<2?2:17;
                AddRoom(role,x,y,width,6+(i<2?1:0),i<2);
            }
            var office=rooms.Find(r=>r.Role=="RegistryOffice");var rest=rooms.Find(r=>r.Role=="CaravanRest");
            profile.Add(new ProfilePlacement("GantryRegistrar",office.X+3,office.Y+3));
            profile.Add(new ProfilePlacement("TentRightHost",rest.DoorX-3,rest.DoorY+(rest.Y<12?2:-2)));
            profile.Add(new ProfilePlacement("GuestClothPole",rest.DoorX+3,rest.DoorY+(rest.Y<12?2:-2)));
            profile.Add(new ProfilePlacement("GantryWayboard",34,10));
            foreach(var owner in profile)for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)if(InBounds(owner.X+dx,owner.Y+dy))reserved[owner.X+dx,owner.Y+dy]=true;
            // The native main well arrives at (40,12). Leave a generous open
            // gathering apron without paving a line through the well itself.
            for(int y=10;y<=14;y++)for(int x=37;x<=43;x++)reserved[x,y]=court[x,y]=true;
            Chain(new[]{(0,12),(6,12),(28,13),(36,14),(44,14),(50,12),(76,12),(79,12)});
            Chain(new[]{(40,0),(43,4),(44,9),(44,14),(43,20),(40,24)});
            foreach(var room in rooms)JoinPublicRoute(room.DoorX,room.DoorY);
            foreach(var owner in profile)JoinOwnerFrontage(owner);
            SetService("Merchant","ExchangeFloor",7,3);SetService("Quartermaster","ExchangeFloor",11,3);
            SetService("Scribe","RegistryOffice",9,3);SetService("Innkeeper","CaravanRest",13,3);
            DressShoulders(rng);
        }
        private void SetService(string blueprint,string role,int dx,int dy)
        {
            var room=rooms.Find(r=>r.Role==role);int x=room.X+dx,y=room.Y+dy;
            if(objects[x,y]!=null||reserved[x,y]||!interiors[x,y])throw new InvalidOperationException("Gantry service anchor is occupied: "+blueprint);
            serviceCells.Add(blueprint,(x,y));
            // A reserved standing neighbor belongs to access, not the actor.
            for(int yy=y-1;yy<=y+1;yy++)for(int xx=x-1;xx<=x+1;xx++)
                if((xx!=x||yy!=y)&&objects[xx,yy]==null&&interiors[xx,yy])reserved[xx,yy]=true;
        }
        /// <summary>Preferred native service owner position. Consumers must still
        /// validate the current graph; these coordinates never recreate an actor.</summary>
        public bool TryGetServiceCell(string blueprint,out int x,out int y)
        {if(blueprint!=null&&serviceCells.TryGetValue(blueprint,out var at)){x=at.x;y=at.y;return true;}x=y=-1;return false;}
''' + s[b:]
a=s.index('            // Concentrated activity');b=s.index('        private void Put',a)
s=s[:a]+r'''            if(role=="CaravanRest")
            {Put(x+2,y+2,"Bed");Put(x+5,y+2,"Bed");Put(x+8,y+2,"Bed");Put(x+w-3,y+h-2,"Chair");}
            else if(role=="ExchangeFloor")
            {Put(x+3,y+2,"GantryExchangeCounter");Put(x+4,y+2,"GantryExchangeCounter");Put(x+3,y+h-3,"Crate");Put(x+w-3,y+2,"Crate");}
            else if(role=="RegistryOffice")
            {Put(x+3,y+2,"GantryRegistryDesk");Put(x+w-3,y+2,"Crate");Put(x+2,y+h-2,"Chair");}
            else{Put(x+2,y+2,"Bed");Put(x+5,y+2,"Bed");Put(x+w-3,y+h-2,"Chair");}
        }
''' + s[b:]
s=s.replace('(role=="GuestThreshold"?2:1)','(role=="ExchangeFloor"?2:1)').replace('(r.Role=="GuestThreshold"?2:1)','(r.Role=="ExchangeFloor"?2:1)')
s=s.replace('objects[xx,yy]="TentWall"','objects[xx,yy]=role=="CaravanRest"?"TentWall":"GantryTimberWall"')
s=s.replace('if(!CanRoute(x,y)||interiors[x,y])continue;','if(!CanRoute(x,y))continue;')
s=s.replace('"DryBrush"','"Bush"').replace('objects[x+dx,y+dy]=="TentWall"','objects[x+dx,y+dy]=="GantryTimberWall"')
a=s.index('        private void ReflectNorthSouth');b=s.index('        public string GroundAt',a);s=s[:a]+s[b:]
s=s.replace('court[x,y]?"Sand":approaches[x,y]?"RoadStone":"Sand"','approaches[x,y]?"RoadStone":"Grass"')
s=s.replace('        public bool IsOathCourt(int x,int y)=>InBounds(x,y)&&court[x,y];\n','')
s=s.replace("    /// <summary>Gantry's open oath court and four unequal functional shelters.\n    /// Only logical native cells: an oath is claimed in conversation, never from\n    /// geometry or entering this court. Scope is the exact fresh surface address.</summary>","    /// <summary>Gantry's exchange, records office, caravan rest and homes.\n    /// Native cells and role relationships precede geometry. Three seeded\n    /// formations share public crossings without duplicating a hard-coded town.</summary>")
write('Assets/Scripts/Gameplay/World/Generation/GantryCompositionPlan.cs',s,'Assets/Scripts/Gameplay/World/Generation/FirstTentCompositionPlan.cs.meta')
s=(r/'Assets/Scripts/Gameplay/World/Generation/Builders/FirstTentCompositionBuilder.cs').read_text().replace('FirstTent','Gantry').replace('first-tent','gantry').replace('first-oath','crossroads')
a=s.index('            bool actor=');b=s.index('        private bool Reject',a)
s=s[:a]+r'''            bool actor=bp=="TentRightHost"||bp=="GantryRegistrar";
            bool solid=actor||bp=="GantryTimberWall"||bp=="TentWall"||bp=="GantryRegistryDesk"||bp=="GantryExchangeCounter"||bp=="GantryWayboard"||bp=="Crate"||bp=="Rock";
            if(physics.Solid!=solid||physics.Takeable||(!solid&&e.HasTag("Solid")))return false;
            if(actor)
                return e.HasTag("Creature")&&e.HasPart<BrainPart>()&&e.HasPart<InventoryPart>()&&e.GetStatValue("Hitpoints")>0
                    &&e.GetPart<ConversationPart>()?.ConversationID==bp+"_1"&&e.HasPart<AISelfPreservationPart>()&&!e.HasPart<TraderPart>()
                    &&e.GetTag("Faction")== (bp=="TentRightHost"?"TentRight":"PaleCuration");
            if(e.HasTag("Creature")||e.HasPart<BrainPart>()||e.HasPart<LiquidPoolPart>()||e.HasPart<TileStateSourcePart>())return false;
            switch(bp)
            {
                case "Grass":case "StoneFloor":case "RoadStone":return e.HasTag("Terrain");
                case "GantryTimberWall":return e.HasTag("Wall")&&e.GetPart<MaterialPart>()?.MaterialID=="Wood"&&e.HasPart<ThermalPart>()&&Healthy(e);
                case "TentWall":return e.HasTag("Wall")&&e.GetPart<MaterialPart>()?.MaterialID=="Cloth"&&e.HasPart<ThermalPart>()&&Healthy(e);
                case "Bush":return e.HasTag("Vegetation")&&e.GetPart<MaterialPart>()?.MaterialID=="Plant"&&e.HasPart<ThermalPart>()&&Healthy(e);
                case "Rock":return e.GetPart<MaterialPart>()?.MaterialID=="Stone"&&e.HasPart<ThermalPart>();
                case "Crate":case "GantryExchangeCounter":return e.GetPart<ContainerPart>()?.MaxItems==8&&e.GetPart<MaterialPart>()?.MaterialID=="Wood"&&Healthy(e);
                case "GantryRegistryDesk":case "GantryWayboard":return e.GetPart<MaterialPart>()?.MaterialID=="Wood"&&Healthy(e)&&!e.HasPart<ContainerPart>();
                case "Bed":return e.HasPart<BedPart>();case "Chair":return e.HasPart<ChairPart>();
                case "GuestClothPole":return e.HasTag("Furniture")&&!e.HasPart<DestructiblePart>()&&!e.HasPart<ConversationPart>();default:return false;
            }
        }
        private static bool Healthy(Entity e){var d=e.GetPart<DestructiblePart>();return d!=null&&d.HP>0&&!d.Gone&&!d.Indestructible;}
        private static string Glyph(string bp)
        {
            switch(bp){case "Grass":case "StoneFloor":return ".";case "RoadStone":case "Bed":case "GantryRegistryDesk":case "GantryExchangeCounter":return "=";
                case "GantryTimberWall":case "TentWall":return "#";case "Chair":return "h";case "Crate":return "0";case "Bush":return ";";case "Rock":return "o";
                case "GantryWayboard":case "GuestClothPole":return "|";case "TentRightHost":case "GantryRegistrar":return "@";default:return null;}
        }
        public bool TryGetServiceCell(string blueprint,out int x,out int y)
        {if(Plan!=null)return Plan.TryGetServiceCell(blueprint,out x,out y);x=y=-1;return false;}
''' + s[b:]
s=s.replace('Place the nine current native first-oath owners once. All nine','Place the four native crossroads owners once. All four')
write('Assets/Scripts/Gameplay/World/Generation/Builders/GantryCompositionBuilder.cs',s,'Assets/Scripts/Gameplay/World/Generation/Builders/FirstTentCompositionBuilder.cs.meta')
# Author only NEW JSON objects; never rewrite the existing pack.
def part(name,**params):return {'Name':name,'Params':[{'Key':k,'Value':str(v)} for k,v in params.items()]}
def physical(name,label,glyph,description,wall=False,container=False):
 parts=[part('Render',DisplayName=label,RenderString=glyph,ColorString='&y',RenderLayer='1'),part('Physics',Solid='true',Takeable='false'),part('Material',MaterialID='Wood',Combustibility='0.7',MaterialTagsRaw='Solid,Organic,Combustible'),part('Thermal',FlameTemperature='400',HeatCapacity='1.5',AmbientDecayRate='0.05'),part('Destructible',HP='24' if wall else '12',MaxHP='24' if wall else '12',Hardness='1',WreckageBlueprint=''),part('Examinable',Description=description)]
 if container:parts.append(part('Container',MaxItems='8'))
 return {'Name':name,'Inherits':'Wall' if wall else 'PhysicalObject','Parts':parts,'Tags':[{'Key':'Furniture','Value':''}] if not wall else []}
bs=[physical('GantryTimberWall','Gantry timber partition','#','Wide weathered boards braced into a low timber wall. Local carpenters replace one section at a time.',True),physical('GantryRegistryDesk','registry desk','=','A broad writing desk, weighted against the crossing wind. This office keeps ordinary road and household records.'),physical('GantryExchangeCounter','exchange counter','=','A portable timber counter with storage beneath its broad trading surface.',container=True),physical('GantryWayboard','crossing wayboard','|','Exchange and stores; the records office; the caravan rest. Three stout arms point into the public courts of Gantry.')]
bs.append({'Name':'GantryRegistrar','Inherits':'Creature','Parts':[part('Render',DisplayName='Gantry registrar',RenderString='@',ColorString='&w',RenderLayer='10'),part('Physics',Solid='true'),part('Armor',AV='0',DV='1'),part('Brain',Wanders='false',WandersRandomly='false',Staying='true',Passive='true'),part('Conversation',ConversationID='GantryRegistrar_1'),part('AISelfPreservation',RetreatThreshold='0.8',SafeThreshold='0.95'),part('Examinable',Description='A Pale Curation clerk with wind-flattened sleeves and ordinary ink on both hands. Their work concerns the living: road accounts, tenancy and the careful spelling of names.'),part('Loadout',Equip='LeatherGloves;LeatherBoots',Carry='',Pick='')],'Stats':[{'Name':'Hitpoints','Value':20,'Min':0,'Max':20},{'Name':'Speed','Value':100}],'Tags':[{'Key':'Faction','Value':'PaleCuration'},{'Key':'Tier','Value':'1'}]})
cache=Path('/Users/steven/.cache/caves-of-ooo-validation/civic-quartet/blueprints');cache.mkdir(exist_ok=True);(cache/'Gantry.json').write_text(json.dumps({'Objects':bs},indent=2)+'\n')
conv={'Conversations':[{'ID':'GantryRegistrar_1','Nodes':[{'ID':'Start','Text':'The registrar shelters a drying page with one hand. "Names for the road ledger, household copies, disputed measurements. Gantry gets the work that follows people through a crossing."','Choices':[{'Text':'Who shares this crossing?','Target':'Crossing'},{'Text':'Is this an intake office?','Target':'Records'},{'Text':'Good day.','Target':'End'}]},{'ID':'Crossing','Text':'"The Concord exchanges goods in the open courts. Tent-Right keeps a place for arrivals to sit. We keep the records. Three different reasons to stop walking, under the same weather."','Choices':[{'Text':'Back.','Target':'Start'}]},{'ID':'Records','Text':'"Ordinary records. The body intake is at Marrowstye. If you need a grimoire copied, speak with the scribe here; mine is the less remarkable handwriting."','Choices':[{'Text':'Understood.','Target':'Start'}]}]}]}
write('Assets/Resources/Content/Conversations/Gantry.json',json.dumps(conv,indent=2)+'\n','Assets/Resources/Content/Conversations/Morrowfast.json.meta')
