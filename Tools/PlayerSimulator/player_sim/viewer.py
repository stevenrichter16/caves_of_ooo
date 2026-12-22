"""A stand-alone file for stepping through exactly what the player saw."""

import json
from dataclasses import asdict

from .storage import checked_id, require


def blind(sequence):
    return render(
        dict(
            run="Visible sequence",
            evidence="visible review",
            exit="no notes",
            timeline=[dict(**asdict(item), observation="") for item in sequence],
        ),
        reviewed=False,
    )


def label(summary):
    if summary.get("diagnostics", {}).get("layout") == "turns":
        return "live model · experimental turn layout"
    return summary["evidence"]


def render(summary, reviewed=True):
    data = []
    for row in summary["timeline"]:
        for key in ("before", "after"):
            require(len(checked_id(row[key])) == 64, "bad frame link")
        data.append(
            {
                "step": row["step"],
                "a": row["before"],
                "b": row["after"],
                "key": " + ".join(row["action"]["keys"]) or "pause",
                "note": row["observation"],
            }
        )
    obj = dict(run=summary["run"], label=label(summary), exit=summary["exit"], steps=data)
    # Never interpolate text into executable markup or innerHTML.
    links = (
        ' · <a href="report.md">Report</a> · <a href="decisions.jsonl">Journal</a>'
        if reviewed
        else ""
    )
    help_text = (
        "Notes are retrospective. The player did not receive them."
        if reviewed
        else "Record observations before consulting other files. Intent may be unknown."
    )
    template = TEMPLATE.replace("LINKS_HERE", links).replace("HELP_HERE", help_text)
    return template.replace("DATA_JSON", json.dumps(obj, ensure_ascii=True).replace("<", "\\u003c"))


TEMPLATE = """<!doctype html>
<html lang="en">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src 'self' file:;
 style-src 'unsafe-inline'; script-src 'unsafe-inline'">
<title>Caves of Ooo · Player replay</title>
<style>
*{box-sizing:border-box}
body{margin:auto;max-width:1320px;padding:16px 22px 32px;font:16px/1.45 system-ui,sans-serif;
 background:#12191a;color:#f4f1e8}
header,nav,.row{display:flex;align-items:center;gap:12px;flex-wrap:wrap}
header{justify-content:space-between}
h1{font:normal 28px Georgia,serif;margin:0}
small,footer{color:#b5c6c0} footer{font-size:13px;overflow-wrap:anywhere;margin-top:18px}
nav{margin:14px 0}button,select,kbd{border:1px solid #45605c;font:inherit;color:inherit;
 background:#21302f;border-radius:5px;padding:6px 12px}
kbd{background:#f3cc81;color:#161e21;font-weight:700;font-family:ui-monospace,monospace}
input{flex:1;min-width:130px;accent-color:#8adcc5}
button,select,a{cursor:pointer} button:hover{border-color:#8adcc5}
button:disabled{opacity:.45}a{color:#8adcc5}
img{display:block;max-width:100%;max-height:calc(100vh - 242px);width:auto;height:auto;
 object-fit:contain;background:#000;margin:auto;image-rendering:pixelated}
figure{margin:0 auto;background:#070b0b}
.row{margin-top:12px}#note{margin:8px 0;max-width:90ch}
#status{margin-left:auto;color:#b5c6c0}
</style>
<header><h1>Caves of Ooo <small> / Player replay</small></h1><span id="label"></span></header>
<main>
<nav aria-label="Playback">
<button id="prev" aria-label="Previous step">←</button>
<output id="counter"></output>
<button id="next" aria-label="Next step">→</button>
<input type="range" min="0" value="0" id="seek" aria-label="Step">
<select id="markers" aria-label="Jump to an observation"><option value="">Observations</option></select>
</nav>
<figure><a id="full"><img id="screen" alt="Presented game frame"></a></figure>
<div class="row"><span>Input</span><kbd id="key"></kbd>
<button id="toggle"></button><span id="status"></span></div>
<p id="note" aria-live="polite"></p>
</main>
<footer><span id="id"></span>LINKS_HERE
<br>Use ← and → to step. Space switches before and after. Open a frame to see it at full size.
HELP_HERE</footer>
<script type="application/json" id="data">DATA_JSON</script>
<script>
const el=id=>document.getElementById(id);
const run=JSON.parse(el("data").textContent), steps=run.steps;
let index=0, after=false;
el("label").textContent=run.label.replace(/^./,c=>c.toUpperCase())+" · "+run.exit.replaceAll("_"," ");
el("id").textContent=run.run;
el("seek").max=Math.max(0,steps.length-1);
steps.forEach((s,i)=>{if(s.note) el("markers").add(new Option("Step "+s.step+" · "+s.key,i))});
if(el("markers").length===1)el("markers").hidden=true;
function draw(i){
 if(!steps.length){document.querySelector("main").textContent="No input was sent.";return}
 index=Math.max(0,Math.min(steps.length-1,i));
 const s=steps[index],url="views/"+(after?s.b:s.a)+".png";
 el("screen").src=url;el("full").href=url;
 el("prev").disabled=index===0;el("next").disabled=index===steps.length-1;
 el("counter").textContent="Step "+s.step+" / "+steps.at(-1).step;
 el("seek").value=index;el("key").textContent=s.key;
 el("status").textContent=after?"After input":"What the player saw";
 el("toggle").textContent=after?"Show before":"Show result";
 el("note").textContent=s.note;el("markers").value=s.note?String(index):"";
}
el("prev").onclick=()=>draw(index-1);
el("next").onclick=()=>draw(index+1);
el("toggle").onclick=()=>{after=!after;draw(index)};
el("seek").oninput=e=>draw(+e.target.value);
el("markers").onchange=e=>{if(e.target.value!=="")draw(+e.target.value)};
document.addEventListener("keydown",e=>{
 if(["INPUT","SELECT"].includes(e.target.tagName))return;
 if(e.key==="ArrowRight")draw(index+1);
 else if(e.key==="ArrowLeft")draw(index-1);
 else if(e.code==="Space"){e.preventDefault();el("toggle").click()}
});
function followAnchor(){
 const step=Number(location.hash.slice(1));
 draw(Math.max(0,steps.findIndex(s=>s.step===step)));
}
window.addEventListener("hashchange",followAnchor);
followAnchor();
</script></html>
"""
