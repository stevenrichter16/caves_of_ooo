from pathlib import Path
import sys
p=Path(sys.argv[1])/'Assets/Scripts/Gameplay/Preparation/MaterialProcessService.cs'
s=p.read_text().replace('bool Refuse()=>PreparationActions.Reject(plan?.Actor,plan?.Source,command,"process_unavailable");','bool Refuse([System.Runtime.CompilerServices.CallerLineNumber] int line=0){ UnityEngine.Debug.Log("Shift material refused line "+line); return PreparationActions.Reject(plan?.Actor,plan?.Source,command,"process_unavailable"); }')
s=s.replace('if(state==null || !PreparationActions.Carried(actor,resident)', 'if(state==null) UnityEngine.Debug.Log("Shift material resident "+resident.ID+" "+resident.BlueprintName+" "+string.Join(",",resident.Parts.Select(p=>p.Name))+" Props:"+string.Join(",",resident.Properties)+" Ints:"+string.Join(",",resident.IntProperties)+" Tags:"+string.Join(",",resident.Tags));\n                if(state==null || !PreparationActions.Carried(actor,resident)')
p.write_text(s)
