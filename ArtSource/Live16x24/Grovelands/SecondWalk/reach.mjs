// Native 16 × 24 study of the first cup, before the upright face.
// Read the painter that supplied these original inks and blocks.
// git show 61521f426:Assets/Scripts/Presentation/Rendering/PeatWorksPalette.Living.cs | node reach.mjs actions | magick ppm:- -sample 600% Actions.png
// Omit "actions" for the native silhouette and color study.
import {readFileSync} from 'node:fs'
import {strict as assert} from 'node:assert'
const source=readFileSync(0,'utf8')
const art={}
for (const m of source.matchAll(/const string (\w+)=([^;]+)/g)) {
  art[m[1]]=[...m[2].matchAll(/"([^"]+)"/g)].map(k=>k[1])
  const width=['Held','Resting'].includes(m[1])?6:16
  assert(art[m[1]].every(row=>row.length===width))
}
const inks={}
for(const m of source.matchAll(/'(.)' => (?:dusk \? 0x(\w+) : )?0x(\w+),/g))
  inks[m[1]]=[parseInt(m[3],16),parseInt(m[2]||m[3],16)]

art.Bow=[
  "................",
  ".........#pp....",
  "........#p#et...",
  "......##.##ep#..",
  ".....#ipip#.t#..",
  "....#prcpj#t#e..",
  "..##gcegqjjpke..",
  ".#ipererepjkz#..",
  ".#ehggrccepkz#..",
  "..##pgercbaejz#.",
  "....#prgtibpjz#.",
  ".....#iipqojkz#."
]
function cell(){
  let body=Array.from({length:24},()=>Array(16).fill('.'))
  function dot(x,y,k){
    if(k!=='.'){assert(body[y]&&x>=0&&x<16&&inks[k],k+' @ '+x+','+y);body[y][x]=k}
  }
  function dab(name,top=0,left=0){
    art[name].forEach((row,y)=>[...row].forEach((c,x)=>dot(x+left,y+top,c)))
  }
  return {body,dot,dab}
}
function play(option,f,holding=true){
  const {body,dot,dab}=cell()
  dab('Rooted',12)
  let lift=false
  if(option===0){
    // A straight lateral sweep. Try a leading flex in the feeler at the return.
    dab('Answer',0,[0,1,1,0,-1,-1,-1,0][f])
    if(f===3||f===7)dot(f===3?14:10,1,'p')
  }else if(option===1){
    // Close and sink into a low nod. The hand stays anchored on the next pass.
    dab(['Answer','Hush','Bow','Bow','Bow','Answer','Chorus','Answer'][f])
    if(f===3)dot(6,8,'i')
  }else{
    dab(['Hush','Answer','Chorus','Chorus','Chorus','Answer','Answer','Hush'][f])
    if(f===3||f===4){
      dot(5,6,'g');dot(6,6,'p');dot(7,6,'r')
      if(f===4)dot(8,7,'e')
    }
    if(f===5||f===6){
      dot(12,1,'t');dot(13,2,'p');dot(14,3,'i')
      if(f===5)dot(14,2,'e')
    }
    lift=f>=3&&f<=5
  }
  if(holding){
    dab('Held',lift?12:13)
    if(lift)dot(4,17,'k')
  }else dab('Resting',13)
  return body
}

const actions=process.argv[2]==='actions'
const rows=actions?3:4, cols=actions?8:5
const width=cols*22,height=rows*28,out=Buffer.alloc(width*height*3)
function grey(c){
  return Math.round((c>>>16)*.213+((c>>>8)&255)*.715+(c&255)*.072)*0x10101
}
for(let j=0;j<rows;j++)for(let i=0;i<cols;i++){
  const silhouette=!actions&&j===2,value=!actions&&j===1,night=!actions&&j===3
  const blank=silhouette?0xf3e2bb:night?0x152437:0x234639
  const grid=actions?play(j,i):[art.BoleBody,art.StrawBody,play(2,0),play(2,3),play(2,4,false)][i]
  for(let y=0;y<28;y++)for(let x=0;x<22;x++){
    const ink=grid[y-2]?.[x-3]||'.'
    const tint=ink==='.'?blank:silhouette?0x191221:inks[ink][+night]
    out.writeUIntBE(value?grey(tint):tint,((j*28+y)*width+i*22+x)*3,3)
  }
}
process.stdout.write('P6\n'+width+' '+height+'\n255\n')
process.stdout.write(out)
