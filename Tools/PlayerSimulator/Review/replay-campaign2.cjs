// Exercise the actual viewer with no browser, game recordings or network.
"use strict";
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const assert = require("node:assert/strict");
const template = fs.readFileSync(path.join(__dirname, "../campaign2/viewer.html"), "utf8");
const source = template.split("<script>")[1].split("</script>")[0];
const ui = {};
function createElement(tag) {
  return { tag, children: [],
    replaceChildren(){this.children=[];},
    append(x){this.children.push(x);},
    classList:{toggle(){}}
  };
}
for(const tag of template.matchAll(/<([a-z]+) [^>]*id="([^"]+)"/g)) ui[tag[2]] = createElement(tag[1]);
const page={createElement,getElementById:id=>ui[id]};
const window={addEventListener:(name,fn)=>{window[name]=fn;}};
const location={hash:""};
const history={replaceState(a,b,c){location.hash=c;}};
const rows=Array.from({length:100},(_,n)=>({caption:"Step "+(n+1),
  images:[["Current","v"+n]],detail:{step:n+1}}));
ui.dataset.textContent=JSON.stringify({A:rows,B:rows.slice(0,3),C:[]});
vm.runInNewContext(source,{document:page,window,location,history},{timeout:1000});
assert.equal(ui.step.value,1);
assert.equal(ui.prev.disabled,true);
for(const n of [1,80,81,100]) {
  location.hash="#A/"+n;
  window.hashchange();
  assert.equal(ui.gallery.children[0].children[1].src,"v"+(n-1));
  assert.equal(ui.step.value,n);
}
assert.equal(ui.next.disabled,true);
ui.next.onclick();
assert.equal(ui.step.value,100);
ui.prev.onclick();
assert.equal(ui.step.value,99);
ui.origin.value="B";ui.origin.onchange();
assert.equal(ui.step.value,1);
ui.step.value="3";ui.step.onchange();
assert.equal(ui.next.disabled,true);
assert.equal(location.hash,"#B/3");
for(const hash of ["#A/101","#A/0","#B/4","#C/1","#D/1","#__proto__/1","#B/2.5"]){
  location.hash=hash;window.hashchange();
  assert.equal(ui.gallery.children.length,0);
  assert.equal(ui.detail.textContent,"");
  assert.equal(ui.extra.hidden,true);
  assert.equal(ui.next.disabled,true);
}
console.log("Campaign 2 viewer passed boundaries, empty, early exit and alternate recordings");
