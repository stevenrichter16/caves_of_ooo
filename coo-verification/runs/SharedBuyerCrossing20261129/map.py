import json
from pathlib import Path
from matplotlib import pyplot as plt
from matplotlib.patches import Rectangle
from matplotlib.lines import Line2D

root = Path(__file__).resolve().parent
rows = json.loads((root / "sample-results.json").read_text())
setup = json.loads((root / "setup.json").read_text())
grid = json.loads((root / "grid.json").read_text())
crossing = setup["crossing"]
well_home = [40, 8]
first = {case: [r for r in rows if r["sample"].startswith(case+"-") and "continued" not in r["sample"]]
         for case in ("intact", "opened")}
fig, axs = plt.subplots(1, 2, figsize=(10.2, 4.75), sharex=True, sharey=True)
bg, ink, grey, stone, frame, node = "#101916", "#eef4eb", "#a9b8ad", "#354038", "#526357", "#e1e9e3"
lightgreen, peach = "#73dfa6", "#ffba81"
fig.patch.set_facecolor(bg)
for axis, (case, samples) in zip(axs, first.items()):
    axis.set_facecolor(bg)
    axis.set_aspect("equal")
    axis.set_title("Wall intact" if case == "intact" else "Crossing opened", color=ink, fontsize=16, loc="left", pad=11)
    axis.set_xlim(24.9, 42.6)
    axis.set_ylim(22.7, 6.8)
    for x in range(25,43):
        for y in range(7,23):
            if grid[y][x] == "#" and (case == "intact" or [x,y] != crossing):
                axis.add_patch(Rectangle((x-.5, y-.5), 1, 1, color=stone, zorder=1, linewidth=0))
    axis.add_patch(Rectangle((27.51,16.51),.98,.98,fill=False,linewidth=1.6,edgecolor="#f5d177",zorder=5))
    kitchen = next((r["kitchen"]["route"] for r in reversed(samples) if r["kitchen"]["route"]), None)
    well = [r["well"]["at"] for r in samples if r["well"]["phase"] in {"Carrying","Delivered"}]
    for route, color, offset in ((kitchen,peach,-.10),(well,lightgreen,.11)):
        if not route:
            continue
        for (x1, y1), (x2, y2) in zip(route, route[1:]):
            if (x1, y1) == (x2, y2):
                continue
            gap = abs(x1-x2) + abs(y1-y2) > 1
            axis.plot([x1+offset, x2+offset], [y1+offset, y2+offset], color=color,
                      linestyle=(0, (2, 2)) if gap else "-", linewidth=2.25,
                      solid_capstyle="round", zorder=3)
        for x,y in (route[0],route[-1]):
            axis.scatter(x+offset,y+offset,marker="o",color=color,s=15,zorder=4)
    for position, title, nudge, color in (
        (well_home,"Well",(.4,-.3),lightgreen),
        (setup["receiving"],"Kitchen shelf",(.65,-.45),peach),
        (setup["loading"],"Kitchen loading point",(1.7,.0),peach),
        ((29,19),"Well sale box",(1.4,-.15),lightgreen)
    ):
        x,y = position
        axis.scatter(x,y,color=color,s=14,zorder=4,marker="s")
        axis.text(x+nudge[0],y+nudge[1],title,color=node,fontsize=9,va="center")
    axis.set_xticks([]);axis.set_yticks([])
    for spine in axis.spines.values(): spine.set_color(frame)
fig.text(.068,.92,"Two clay deliveries through Gleaners’",color=ink,fontsize=22,weight="bold")
fig.legend(handles=[
    Line2D([0],[0],color=lightgreen,linewidth=3,label="Well steward’s return (sampled)"),
    Line2D([0],[0],color=peach,linewidth=3,label="Porter to Orven’s kitchen"),
    Rectangle((0,0),1,1,fill=False,edgecolor="#f5d177",linewidth=1.8,label="Crossing"),
],loc="lower center",bbox_to_anchor=(.5,.018),ncol=3,frameon=False,fontsize=10,labelcolor=ink,
   columnspacing=1.9,handletextpad=.6)
fig.subplots_adjust(left=.06,right=.97,top=.810,bottom=.13,wspace=.14)
fig.savefig(root / "shared-crossing.png",dpi=145,facecolor=bg)
