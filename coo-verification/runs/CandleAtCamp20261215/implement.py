from pathlib import Path
d=Path(__file__).parent
a,b,c,u,l,e=map(Path,(d/'owned').read_text().splitlines())
def edit(f,changes):
 s=f.read_text()
 for x,y in changes:
  assert s.count(x)==1,(f,x)
  s=s.replace(x,y)
 f.write_text(s)
edit(a,[
('        internal static bool IsLightCommand','''        internal static string LightName(Entity target)
            => StorageLabels.WithMark(target, InventoryPart.GetUnitDisplayName(target));

        internal static bool IsLightCommand'''),
('string name = InventoryPart.GetUnitDisplayName(ParentEntity);','string name = LightName(ParentEntity);'),
('You cannot use a torch right now.','You cannot use this light right now.'),
('Choose one lit torch in your pack, in your hand, or on the ground beside you.','Choose one lit item in your pack, in your hand or on the ground beside you.'),
('Hold one torch or stand beside it to light it.','Hold it or stand beside it to light it.'),
('That torch cannot be used.','This light cannot be used.'),
('The torch is already lit.', 'It is already lit.'),
('The torch is already out.', 'It is already out.'),
('That torch is already being used.', 'This light is already in use.'),
('Stand beside a burning fire to light the torch.', 'Stand beside a burning fire to light it.'),
('transaction.AfterCommit(() => MessageLog.Add(lighting ? "You light the torch." : "You extinguish the torch."));','''string name = LightName(ParentEntity);
                transaction.AfterCommit(() => MessageLog.Add(lighting ? $"You light the {name}." : $"You extinguish the {name}."));''')])
edit(b,[
('MessageLog.Add("You light the torch from the lamp.");','MessageLog.Add($"You light the {TorchLightPart.LightName(target)} from the lamp.");'),
('state.Torch != null ? InventoryPart.GetUnitDisplayName(target) : "coals"', 'state.Torch != null ? TorchLightPart.LightName(target) : "coals"'),
('            foreach (var source in sources)\n            {\n                bool moss = source.BlueprintName', '''            string targetName = state.Torch != null ? TorchLightPart.LightName(target) : target.GetDisplayName();
            foreach (var source in sources)
            {
                bool moss = source.BlueprintName'''),
('+ " on the " + target.GetDisplayName();','+ " on the " + targetName;'),
('MessageLog.Add("You spend one fire-moss to light the " + (state.Torch != null ? "torch" : "coals") + ". Its own fuel keeps it burning.");','''string name = state.Torch != null ? TorchLightPart.LightName(target) : "coals";
                MessageLog.Add($"You spend one fire-moss to light the {name}. Its own fuel keeps it burning.");'''),
('state.Torch != null ? "You light the " + target.GetDisplayName() + " with " + source.GetDisplayName() + "."','state.Torch != null ? $"You light the {TorchLightPart.LightName(target)} with {source.GetDisplayName()}."')])
edit(u,[('var row = actions.AddActionWithHint("LightTorchAtWick", "light torch from the " + name, command,','''string light = TorchLightPart.LightName(torch);
                        var row = actions.AddActionWithHint("LightTorchAtWick", $"light {light} from the {name}", command,'''),
('"Your torch uses its own fuel."','"The lamp stays lit. The item uses its own fuel."')])
edit(e,[('string label = $"light torch {location} from the lamp', 'string label = $"light {TorchLightPart.LightName(torch)} {location} from the lamp'),('One action. Your torch burns its own fuel. The lamp keeps burning.', 'One action. The lamp stays lit. The item uses its own fuel.')])
