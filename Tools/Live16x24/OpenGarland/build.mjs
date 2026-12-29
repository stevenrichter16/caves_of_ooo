// Run "node Tools/Live16x24/OpenGarland/build.mjs" with Node 22.2+.
import { fileURLToPath } from 'node:url'
import { mkdirSync } from 'node:fs'
import { join } from 'node:path'
import { frame, save } from './pixels.mjs'
import { paint, figure } from './figures.mjs'
import { draw, dances } from './rites.mjs'

const file = fileURLToPath(new URL('../../../Assets/Resources/Sprites/Live16x24/open-garland.png', import.meta.url))
for (let i=0; i<dances.length; ++i) {
  for (let j=0; j<48; ++j) {
    frame(j%12*48, (i*4+Math.floor(j/12))*40, 48,40)
    draw(i,j/47)
  }
}
// The standard 16x24 body frames are independent of the duet. The engine
// can use them for pathfinding, combat poses, wounds and demise.
for (let second of [false,true]) {
  for (let i=0; i<5; ++i) {
    frame((i+(second?5:0))*16,1600,16,24)
    const a=figure(second,8,1,0)
    a.f=1
    if (i===1) { a.raise=2; a.lean=1; a.near=a.at(-3,9) }
    if (i===2) { a.rear=2; a.lean=.5; a.near=a.at(2,9) }
    if (i===3) { a.near=a.at(6,12); a.lean=1; a.drop=1 }
    if (i===4) { a.near=a.at(2,11); a.lean=-1; a.drop=1.2; a.blink=true }
    paint(a)
  }
}
// Optionally export a transparent 12 × 4 sheet per choreography.
const folder = process.argv[2]
if (!folder) save(file)
else {
  mkdirSync(folder, {recursive:true})
  save(join(folder,'open-garland.png'))
  dances.forEach((dance,i) => save(join(folder, String(i+1).padStart(2, '0') + '-' + dance.name + '.png'), i * 160, 160))
}
