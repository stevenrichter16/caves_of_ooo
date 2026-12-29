from pathlib import Path
d=Path(__file__).parent
a,b,m,j=map(Path,(d/'owned').read_text().splitlines())
s=a.read_text()
key='        protected override void OnTrigger('
assert s.count(key)==1
s=s.replace('PricklebrowNestPart : TriggerOnStepPart\n','PricklebrowNestPart : TriggerOnStepPart, IDescribeQuickWorldState, IMenuStatus\n')
a.write_text(s.replace(key,(d/'reader.txt').read_text()+key))
old='Sixteen pale eggs share a hollow under the leaf litter. Blue-black brows watch from the surrounding cracks. A foot in that hollow would have many answers.'
new='Sixteen pale eggs share a hollow under the leaf litter. Narrow cracks run through the rock around it.'
s=j.read_text();assert s.count(old)==1;j.write_text(s.replace(old,new))
key='            if (owner?.BlueprintName == "Cistern"'
s=m.read_text();assert s.count(key)==1
m.write_text(s.replace(key,'''            // Older nests saved a prediction that stayed on screen even after the defenders emerged.
            if (owner?.BlueprintName == "PricklebrowNest" && owner.GetPart<ExaminablePart>() == this
                && owner.GetPart<PricklebrowNestPart>()?.ParentEntity == owner
                && Text == "'''+old+'''")
                return "'''+new+'''";
'''+key))
