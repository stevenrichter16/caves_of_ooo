from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
ref='Verification/MachineSystems/HousingVisits20261217'
proof=d/ref
proof.mkdir(exist_ok=True)
entries={
 h:"Use C on a camp box, then Manage box and Name this camp. Repeat to cycle names. The world map and arrival notes put each count beside its site. For two boxes at home, put a text label or color mark on each in your pack before setting them down. The name belongs to fittings that were present when you named the place. Picking up the last named piece can leave an unnamed site.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"The traveler made a second box from four timber, named a separate stop, walked north out of Sill, read the map and walked home. A partial withdrawal, a reload, packing up the second stop, carrying its contents back and labeling the two boxes worked. The nine-panel connection was checked in native tests. Next prove the small trail hut and rotated layouts with real pieces before selling one. Kit commerce and new worker services remain open.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"Map and arrival notes share the same per-site report. Each uses the existing held fittings. Counts reflect units in each box. Same-name sites get distinct local positions. Structure panels stay out of the grouping. A reserved lot is still subject to the normal rules at pickup. The report grants no access, changes no stock and starts no remote work.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"At the north exit of Sill the traveler could choose between two named stops by reading the real stocks from one area away. Taking one seed changed only Workshop. Taking up that stop moved the remaining seed with the box and removed the stop from the next map note. The walk home still led to the same enclosed room.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"Workshop was listed before Home, but the box counts appeared in the reverse order. The old summary even skipped empty boxes. Map and arrival now show Workshop with two and Home with four. After Take one, the first count fell to one. The second stayed four. Check the named and unnamed cases and two marked boxes in one room. Names still belong to the existing set of fittings. A later piece can lose the site name when the originals go.",
 d/'HOME-BASE-IMPLEMENTATION.md':"The map and arrival note use one report for each area. Where several camps need separate quantities, each name carries its own counts. An unnamed neighbor or a repeated name includes an anchor cell. When marked boxes share a room their counts or empty state stay next to their marks. The current eight-cell grouping still follows chains of installed fittings. Wall panels and doors are excluded. Reapply the camp name after changing fittings if needed."
}
for f,entry in entries.items():
 s=f.read_text();mid='## December 17 · Refit a corner'
 title='## December 17 · Which camp has supplies?'
 assert title not in s
 link=('../' if f==h else '')+ref+'/README.md'
 para=title+'\n\n'+entry+' [Two stops in Sill]('+link+').\n\n'
 if f.name=='HOME-BASE-IMPLEMENTATION.md':
  s=s.rstrip()+'\n\n'+para.rstrip()+'\n'
 else:
  assert s.count(mid)==1
  s=s.replace(mid,para+mid)
 if f==h:
  assert 'Named homes and travel remain open.' in s
  s=s.replace('Named homes and travel remain open.', 'Two named sites verified across a zone edge and fresh Continue. The first had an enclosed workshop, the second a box by the water.')
 f.write_text(s)
