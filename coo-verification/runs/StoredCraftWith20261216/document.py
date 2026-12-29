from pathlib import Path
r=Path(__file__).parent
notes={
"PLAYER-ACTION-AUDIT-PLAN":"""Open fire clay in the pack. Could a traveler see what it makes beyond the two flasks, including a tool whose ordinary action belongs to an iron spike? **Craft with** opens the relevant recipes. Use a ready action directly or see the missing items and station. Retain shortcuts and the learned list. Check the selected ingredient, other costs, source and exact location before spending. See [the Sill comparison](Verification/MachineSystems/StoredCraftWith20261216/README.md) for actual paths and limits.""",
"MACHINE-SYSTEMS-DESIGN":"""Ingredient discovery is a view over existing recipe actions and definitions. Any recipe may have a second input or receiver. Keep that identity through confirmation. Offered stock in a different box is an alternative. It cannot pay for this selection. Forge, still, anvil and frame work needs a working neighboring station. The actor's own cell does not count. Direct hand work keeps its existing costs. See [Craft with](Verification/MachineSystems/StoredCraftWith20261216/README.md).""",
"MACHINE-SYSTEMS-EXECUTION-PLAN":"""[Craft with](Verification/MachineSystems/StoredCraftWith20261216/README.md) builds on nearby-stock hints 4083da85b. The item menu opens a filtered view without writing knowledge. Keep separate the selected unit, other quoted ingredients, and any directions to use a supply box. See linked receipt for controls, private Mac, isolated save checks and remaining boundaries. Public Mac and unrelated cooking work unchanged.""",
"WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP":"""Give the player a way to discover work from a material already in hand. Fire clay leads to flasks, a nozzle, a hand pump and a condenser. Timber leads to portable hand work, shelter supplies and bench tools. Use the recipe provider's requirements and include secondary inputs. Avoid a separate unlock or a change to machine acceptance. See [the player comparison](Verification/MachineSystems/StoredCraftWith20261216/README.md)."""
}
for file,entry in notes.items():
 p=Path('Docs')/(file+'.md');t=p.read_text();a='## December 16 · Finding nearby ingredients'
 assert a in t and '## December 16 · Craft with an ingredient' not in t
 p.write_text(t.replace(a,'## December 16 · Craft with an ingredient\n\n'+entry+'\n\n'+a,1))
p=Path('Docs/MACHINE-STATIONS.md')
t=p.read_text().replace('provides `still` (presence only, reach 1).','provides `still` (strict, reach 1).').replace("`NearPresence` keeps the still's older rule bit-for-bit.","`NearPresence` remains available to presence-only providers. For crafting, skip the cell occupied by the actor. All eight neighbors are eligible.")
t=t.replace('## Evidence (native)','''## December 16 · Crafting station reach

The [ingredient menu](Verification/MachineSystems/StoredCraftWith20261216/README.md) changed two assumptions of the original parity checks below. Standing on the forge, still, anvil or seed frame does not qualify. A broken, destroyed or hauled still no longer qualifies even for simpler work. A working diagonal station remains valid. Single hand operations retain their own rules. Village ovens and open fires use the cooking service, with a specific neighboring heat source selected in Craft with.

## Original evidence (native)''')
t=t.replace('still use the weaker presence check','do not universally retain an exact station through commit')
p.write_text(t)
