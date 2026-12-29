const vm=require('vm'),fs=require('fs'),assert=require('node:assert/strict'), cp=require('node:child_process');
function load(old){
 let text=['fixes','notes','dec16'].map(key=>{const p='dist/'+key+'.js';return old?cp.execFileSync('git',['show','HEAD:'+p],{encoding:'utf8'}):fs.readFileSync(p,'utf8')}).join('\n')
 return JSON.parse(vm.runInNewContext(text+'\nJSON.stringify({fixes,notes})',{}))
}
let old=load(true),cur=load(false),h=fs.readFileSync('dist/index.html','utf8')
for (const [k,d] of Object.entries(cur)){
 assert.equal(d.length,160)
 assert.deepEqual(d.slice(0,157),old[k])
}
let p=new Set()
for(let [i,f] of cur.fixes.entries()) {
 assert.equal(i+1,f.id)
 assert.ok(f.pics[f.lead||0] && f.example && f.before && f.fix && f.title)
 for(let [src,cap] of f.pics) {
  assert.ok(cap.trim() && src.startsWith('screens/') && !src.includes('..'))
  const bytes=fs.readFileSync('dist/'+src)
  assert.ok(bytes.length>500)
  p.add(src)
  if(i>=157)assert.ok(cur.notes[i].includes('data-src="'+src+'"'))
 }
}
const today=cur.fixes.slice(102)
assert.equal(p.size,674)
assert.equal(today.flatMap(f=>f.pics).length,274)
assert.equal(today.filter(f=>f.build==='new').length,6)
for(let x of [160,674,58,102])assert.ok(h.includes('<span>'+x+'</span>'))
console.log(cur.fixes.length,p.size,today.length,cur.fixes.slice(-3).map(f=>f.ref+' '+f.time),'Earlier data unchanged')
