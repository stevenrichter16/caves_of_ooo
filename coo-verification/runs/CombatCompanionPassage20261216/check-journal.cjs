const fs = require('fs'),assert=require('assert'),vm=require('vm');
function read(p){return fs.readFileSync(p,'utf8')}
function rows(base) {
 const parsed = vm.runInNewContext(read('fixes.js')+'\n'+read('notes.js')+'\n'+read(base+'dec16.js')+'\nJSON.stringify({fixes, notes})')
 return JSON.parse(parsed)
}
const old=rows(__dirname+'/journal-input/'),now=rows('');
assert.equal(old.fixes.length,153)
assert.equal(now.fixes.length,157)
assert.equal(now.notes.length,157)
assert.deepStrictEqual(old.notes,now.notes.slice(0,153))
assert.deepStrictEqual(old.fixes.map(f=>({...f,build:'mac'})),now.fixes.slice(0,153))
const files=new Set();
for(let [i,f] of now.fixes.entries()){
 assert.equal(f.id,i+1)
 assert([f.title, f.before,f.fix,f.example,f.ref].every(s=>s && s.length>1))
 assert(f.pics.length && f.pics[f.lead||0])
 for(const [name,alt] of f.pics) {
  assert(name.startsWith('screens/')&&!name.includes('..'))
  let buf = fs.readFileSync(name);assert(buf.length>250);
  if(f.id>153){assert.equal(buf.toString('ascii',1,4),'PNG');assert(now.notes[i].includes('href="'+name+'"'));assert(alt.length>18)}
  files.add(name);
 }
}
const images=now.fixes.flatMap(f=>f.pics);
const html=read('index.html')
for(const count of [157,102,55,images.length])assert(html.includes('>'+count+'</span>'),count)
for(const p of ['app.js','dec16.js','fixes.js','notes.js','icon.svg','style.css'])assert(html.includes(p))
console.log('Entries',now.fixes.length,'Images',images.length,'unique files',files.size,'Dec 16',now.fixes.slice(102).length,'Dec 16 included in Mac',now.fixes.slice(102).filter(f=>f.build=='mac').length,'Dec 16 images',now.fixes.slice(102).flatMap(f=>f.pics).length)
