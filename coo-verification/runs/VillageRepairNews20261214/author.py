from pathlib import Path
import json
root=Path.cwd()
out=Path(__file__).resolve().parent/'candidate'
out.mkdir(exist_ok=True)
def source(file):return (root/file).read_text()
def write(file,s):
 p=out/file;p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s)
def change(s,a,b):
 assert s.count(a)==1, a
 return s.replace(a,b)
pending='Fouled|TemporarilyPurified'
pred='IfLocalSettlementSiteStage'
f='Assets/Scripts/Gameplay/Conversations/ConversationPredicates.cs'
s=source(f);i=s.index('            Register("IfSettlementSiteStage"')
s=s[:i]+'''            // Ask about publicly observable work in the speaker's own settlement.
            Register("IfLocalSettlementSiteStage", (speaker, listener, arg) =>
            {
                var zone = speaker?.SpatialZone;
                if (zone == null || listener?.SpatialZone != zone || ResolveSettlementId(speaker) != zone.ZoneID
                    || string.IsNullOrEmpty(arg)) return false;
                var world = WorldLocationContext.For(zone);
                if (world?.ActiveZone != zone) return false;
                int separator = arg.IndexOf(':');
                if (separator <= 0 || !world.SettlementManager.TryGetExistingSite(zone.ZoneID,
                    arg.Substring(0, separator), out var site)) return false;
                foreach (string name in arg.Substring(separator + 1).Split('|'))
                    if (Enum.TryParse<RepairStage>(name, out var stage) && stage == site.Stage) return true;
                return false;
            });

'''+s[i:];write(f,s)
f='Assets/Resources/Content/Conversations/Villagers.json'
s=source(f);i=s.index('      "ID": "Elder_Well_1"');j=s.find('\n    },\n    {\n      "ID":',i)
if j<0:j=len(s)
e=s[i:j]
e=change(e,'Live and drink, wanderer. Our village endures, though the well has made that harder of late. What do you need?','Live and drink, wanderer. What would you like to know about our village?')
first=e.index('            {\n              "Text": "Tell me about the bitter well."')
last=e.index('            {\n              "Text": "Do you have any records about repairing the well?"',first)
e=e[:first]+e[last:]
m=e.index('            {\n              "Text": "Do you have any records about repairing the well?"')
tail=e.index('            {\n              "Text": "Do you still have those well records?"',m)
e=e[:m]+'''            {
              "Text": "Do you have any records about repairing the well?",
              "Target": "GiveManual",
              "Predicates": [
                { "Key": "IfLocalSettlementSiteStage", "Value": "MainWell:Fouled|TemporarilyPurified" },
                { "Key": "IfNotSpeakerHaveProperty", "Value": "ElderGaveWellManual" }
              ]
            },
'''+e[tail:]
e=e.replace('"IfSettlementSiteStage"', '"'+pred+'"')
for topic,site,flag in [('well','MainWell','ElderGaveWellManual'),('oven','VillageOven','ElderGaveOvenGuide'),('lantern','VillageLantern','ElderGaveLanternRecipe')]:
 a='{ "Key": "IfSpeakerHaveProperty", "Value": "'+flag+'" }'
 e=change(e,'"Predicates": ['+a+']','"Predicates": [\n                '+a+',\n                { "Key": "'+pred+'", "Value": "'+site+':'+pending+'" }\n              ]')
for site in ['VillageOven','VillageLantern']:
 e=change(e,'"Value": "'+site+':Fouled"', '"Value": "'+site+':'+pending+'"')
e=change(e,'Do you still have those well records?','What did the well manual say we would need?')
e=change(e,'The watch lantern is out. Do you know how to relight it?','Do you have a recipe for the watch lantern oil?')
topics=[
 ('How is the well holding up?','MainWell',[
  ('Fouled','WellTrouble',None),
  ('TemporarilyPurified','WellTemporary','The water comes up clean for now. The old ring is still cracked. The well-keeper can use the maintenance manual and a pouch of silver sand to mend it.'),
  ('StableRepair','WellRepaired','The ring is repaired. We can draw clean water again, even when the bucket runs deep.'),
  ('ImprovedWithCaretaker','WellMaintained','The water is clean. The well-keeper knows how to maintain the ring now.')]),
 ('How is the village oven holding up?','VillageOven',[
  ('Fouled','OvenCold','The firebox is cracked. The oven loses too much heat to bake a loaf.'),
  ('TemporarilyPurified','OvenTemporary','It holds enough heat to bake for now. The firebox still needs a lasting repair.'),
  ('StableRepair','OvenRepaired','The firebox is rebuilt. It holds its heat through a whole bake again.'),
  ('ImprovedWithCaretaker','OvenMaintained','The oven holds its heat, and the farmer knows how to maintain the firebox.')]),
 ('How is the watch lantern holding up?','VillageLantern',[
  ('Fouled','LanternFouled','The watch lantern is guttering. Its flame keeps going out.'),
  ('TemporarilyPurified','LanternTemporary','It burns for now. Until the housing is repaired, the flame can gutter out again.'),
  ('StableRepair','LanternRepaired','The watch lantern burns steady again. You can see the road by it.'),
  ('ImprovedWithCaretaker','LanternMaintained','The light is steady. The warden knows how to maintain the lantern and trim its wick.')])]
choices=[];nodes=[]
for label,site,states in topics:
 for stage,key,reply in states:
  choices.append('''            {
              "Text": "%s",
              "Target": "%s",
              "Predicates": [{ "Key": "%s", "Value": "%s:%s" }]
            },'''%(label,key,pred,site,stage))
  if reply:nodes.append('''        {
          "ID": "%s",
          "Text": "%s",
          "Choices": [{ "Text": "Thank you.", "Target": "Start" }]
        },'''%(key,reply))
e=change(e,'            {\n              "Text": "Tell me about this place."','\n'.join(choices)+'\n            {\n              "Text": "Tell me about this place."')
e=change(e,'        {\n          "ID": "OvenHint",','\n'.join(nodes)+'\n        {\n          "ID": "OvenHint",')
write(f,s[:i]+e+s[j:])
f='Assets/Resources/Content/Conversations/FriendlyNPCs.json';s=source(f)
s=change(s,"I keep the village well, or try to. These days it keeps its own bitterness better than I do. Can I help you?","I keep the village well. What did you want to ask me?")
s=change(s,"The water is clear for now. How bad was it before?","How is the well water today?")
s=change(s,"Clean enough to drink, thanks to you, but I can still hear the ring grinding when the bucket runs deep. The bitterness will come back if we leave it like this.","Clean enough to drink for now, but I can still hear the ring grinding when the bucket runs deep. It needs a lasting repair.")
s=change(s,"If you're here about the fields, speak plain. The watervines haven't liked the well water for weeks.","If you're here about the fields, speak plain. What do you need?")
s=change(s,'"Text": "What changed in the fields?",','"Text": "What did the bitter water do to the fields?",')
s=change(s,"Do you know what's wrong with the well?","What made the well turn bitter?")
s=change(s,"Worst of it is uphill, where the ground near the old cistern stays spongy even after dry days. Something from up there is getting into the draw.","Worst of it was uphill, where the ground near the old cistern stayed spongy even after dry days. That's where I first noticed it.")
s=change(s,"The keeper thinks it's the ring. I think it's that old cistern above the fields leaking filth downhill into the shaft. Could be both. Usually is, with village work.","The keeper blamed the ring. I suspected that old cistern above the fields was leaking filth downhill into the shaft. Could have been both.")
a='"Target": "OvenRebuild",\n              "Predicates": ['
s=change(s,a,a+'\n                { "Key": "IfLocalSettlementSiteStage", "Value": "VillageOven:Fouled|TemporarilyPurified" },')
write(f,s)
for f in out.rglob('*.json'):json.loads(f.read_text())
