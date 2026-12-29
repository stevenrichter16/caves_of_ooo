from pathlib import Path
d=Path(__file__).resolve().parent
f=d.parent/'FloodedWood20261217'/'beam'
a=d/'watch'
b=d/'again'
c=d/'passage'
g=d/'beforeSteps'
rows=[
('Camp','The camp','The ring of stones, worn peat, rolled blanket and wicker handle separate the place to rest from the place to store supplies. The maw-toad is already in biting distance.',483,322,514,f/'camp.png',a/'camp.png'),
('Post','The landing','At dusk the post carries a boat hook and a coil of line. The little chalk slate beside the second basket can be read and taken. The basket on the left was moved during this playtest.',605,294,440,f/'post.png',b/'post.png'),
('Steps','The flooded steps','The opening is in the water. I walked down and came up again. The pale body farther out is the fallen reedfrog. The steps occupy a single cell.',537,388,428,g/'bank.png',c/'bank.png'),
('Watch','Two landmarks','From the same position at 64,12. The note and the fire are separate stops. Both views are from the real fight, before the first attack.',584,367,851,f/'moor.png',a/'arrival.png'),
('Dusk','At dusk','The same view at 67,10. Compare the old symbols with the rope and hook, chalk slate and remains. The basket beside the frog is the one I dropped after reloading.',535,376,699,f/'overview.png',b/'overview.png'),
('Move','The basket moves','Two moments in the new build. A bandfrog steps onto the five-pound basket and follows the traveler east. The basket comes back into view, with two portions of dried meat inside.',506,400,307,b/'moved.png',b/'off.png')
]
