from pathlib import Path
from collections import Counter
import re,subprocess
from textwrap import dedent,indent
r=Path(__file__).resolve().parent
root=r/'work-in-progress-comparison'
for d in root.iterdir():
    local=(d/'local').read_bytes()
    if d.name!='CookablePart.cs':
        merge=subprocess.run(['git','merge-file','-p',str(d/'local'),str(d/'base'),str(d/'incoming')],capture_output=True)
        assert merge.returncode==0
        (d/'merged').write_bytes(merge.stdout)
        continue
    local=local.decode(); base=(d/'base').read_text(); new=(d/'incoming').read_text()
    merged=local.replace('IDescribeUse, IInventoryActionReceiptOwner','IDescribeUse, IDescribeUseRows, IInventoryActionReceiptOwner')
    def replace_section(text,start,end,with_):
        i=text.index(start);j=text.index(end,i)
        return text[:i]+with_+text[j:]
    salt='            if (SaltCuring.Accepts'
    ready='            guide.ReadyText'
    merged=replace_section(merged,salt,ready,new[new.index(salt):new.index(ready)])
    begin='                string title = MaterialProcessActions.Label'
    end='            }\n            if (e.ID != "InventoryAction")'
    contents=merged[merged.index(begin):merged.index(end,merged.index(begin))]
    assert contents.count('                return true;')==1
    contents=contents.replace('                return true;\n','').replace('                var zone = actor.SpatialZone;\n','')
    merged=replace_section(merged,begin,end,'                AddUseRows(actor, actor.SpatialZone, actions);\n                return true;\n')
    method='        public void AddUseRows(Entity actor, Zone zone, InventoryActionList actions)'
    prefix=new[new.index(method):new.index('            string title = MaterialProcessActions.Label')]
    target='        private static string CookOverLabel'
    merged=merged.replace(target,prefix+indent(dedent(contents),'            ')+'        }\n\n'+target)
    # Every line unique to the prior working change still exists, including quantity variants and time receipts.
    tokens=lambda s:Counter(l.strip() for l in s.splitlines() if l.strip())
    assert not (tokens(local)-tokens(base)-tokens(merged))
    assert not (tokens(new)-tokens(base)-tokens(merged))
    assert 'var zone = actor.SpatialZone;' not in merged and merged.count('void AddUseRows(')==1
    (d/'merged').write_text(merged)
print('Prepared 3 reconciled files alongside untouched originals')
