from pathlib import Path
import shutil
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
root=Path(__file__).parent
ref='Verification/MachineSystems/HousingCover20261217'
proof=d/ref
proof.mkdir(exist_ok=True)
entries={
 h:"Set a shade awning on the center square of a three-by-three workroom. Look at a square under the cloth to check for dive cover. Use C or Examine at a fitting to check the square where you stand. At the north door the sky was open, even while the square one step in was covered. A torn cloth still gives shade. The walls and door can stay put when you take the awning away.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"The Sill workroom, exposed threshold, moved cloth and recovered kit were checked in private play. A supplied sky-sari marked a traveler in an open yard. From the same mark, two waits ended in a lethal hit. One turn pitching the awning and one wait left all 28 HP. The traveler copy survived Continue and a resave. No public package change. Next, make it easier to place several panels without losing track of which one will be used. Corner guidance, travel, two named homes and the rest of housing remain open.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"A bench can work while the sky is open. Read the visible walls, local shade and actual overhead cover independently. Look needs a visible source before identifying a canopy at a distance. The close reading uses the same local cover test as the dive. Neither reading certifies site security or a route. Machine requirements and status stay unchanged.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"An awning protected the nine floor squares of a small rock-backed workshop. Moving it east exposed the western row. A traveler could also block a marked dive with that kind of cloth in the open. No roof flag, upkeep or shelter requirement was added. Named sites and worker visits remain open.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"A traveler checking the bench could see the walls while the roof was still in doubt. C and Examine now distinguish open sky, shade alone and dive cover where the traveler stands. Look checks the visible square under the cursor. Opening the door left the bench usable. Standing in the doorway put the traveler outside the cloth. The same panel gave the correct reading on return. Walking clear of a marked spot remains an alternative. A wider canopy can reach across a wall by distance. Travel and a placement preview remain open."
}
for f,entry in entries.items():
 s=f.read_text();mid='## December 17 · Check the walls from inside'
 assert s.count(mid)==1 and '## December 17 · What is overhead?' not in s
 if f==h:
  s=s.replace('Revisit two named homes after travel. | Planned |','Revisit two named homes after travel. | Local cover and an actual dive verified in private play. Named homes and travel remain open. |')
 link=('../' if f==h else '')+ref+'/README.md'
 s=s.replace(mid,'## December 17 · What is overhead?\n\n'+entry+' [Cover and a marked dive]('+link+').\n\n'+mid)
 f.write_text(s)
for src,name in [('lastopen/impact','exposed'),('lastcover/finish','covered'),('stone/lookdiagonal','corner'),('edge/atdoor-menu','doorway'),('ripped/damaged-menu','torn')]:
 shutil.copyfile(root/(src+'.png'),proof/(name+'.png'))
