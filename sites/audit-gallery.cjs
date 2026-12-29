const path=require("node:path"), fs=require("node:fs"), assert=require("node:assert"), crypto=require("node:crypto");
const base=path.join(process.cwd(),'dist');
const get=file=>fs.readFileSync(path.join(base,file),'utf8');
const sha=JSON.parse(fs.readFileSync(path.resolve('..','102-integrity.json'),'utf8'));
const entries=new Function(get('fixes.js')+'return fixes')();
const docs=new Function(get('notes.js')+'return notes')();
assert(entries.length==102&&docs.length==102&&entries.filter(f=>f.build==='mac').length===82);
for(const [i,f] of entries.entries()){
 assert(f.id===i+1&&[f.title,f.before,f.fix,f.example,docs[i]].every(t=>t.length));
 for(const [src,cap] of f.pics){assert(cap&&sha[src]===crypto.createHash('sha256').update(fs.readFileSync(path.join(base,src))).digest('hex'));delete sha[src]}
 for(const m of docs[i].matchAll(/href="([^"]+)"/g))assert(f.pics.some(p=>p[0]===m[1]));
}
assert.equal(Object.keys(sha).length,0);
assert.equal(fs.readdirSync(path.join(base,'screens')).length,400);
for(const f of ['index.html','app.js','notes.js','fixes.js','style.css']) assert(!/file:|\/Users\/|\/private\/|localhost|127\.0\.0\.1/.test(get(f)));
console.log('All 102 changes, 102 notes, 400 unmodified captures, no local dependencies.');
