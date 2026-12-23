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

// On the recording Mac, exercise only the checked-in template with the local
// card data. Never run executable markup from the evidence directory.
const interruptedB=process.argv.includes("--starter-b-index");
if (process.argv.includes("--stop-index") || interruptedB) {
  const study=interruptedB?"c2-b":"c2-a";
  const root = path.join(require("node:os").homedir(), "coo-verification");
  for(const mode of ["visible","joined"]) {
    const file = path.join(root, study+"-review", mode+".html");
    const body = fs.readFileSync(file, "utf8");
    const records = JSON.parse(body.split('<script id="dataset" type="application/json">')[1].split("</script>")[0]);
    const visible = mode==="visible";
    assert.equal(Object.keys(records).length,interruptedB?2:(visible?14:15));
    if(interruptedB){
      assert.deepEqual(Object.values(records).map(cards=>cards.length).sort((a,b)=>a-b),[70,100]);
      if(!visible) assert.equal(records["w1-limited"][69].detail.fault,"auth-unavailable");
    }
    ui.dataset.textContent=JSON.stringify(records);
    location.hash="";
    ui.origin.replaceChildren();
    vm.runInNewContext(source,{document:page,window,location,history},{timeout:1000});
    let steps=0, images=0;
    for (const [id, cards] of Object.entries(records)) {
      if (visible) assert.match(id,/^R[A-F0-9]{8}$/);
      for(const [index,card] of cards.entries()) {
        location.hash="#"+id+"/"+(index+1);
        window.hashchange();
        assert.equal(ui.step.value,index+1);
        assert.equal(ui.state.textContent,card.caption);
        assert.equal(ui.extra.hidden,visible);
        assert.equal(ui.prev.disabled,index===0);
        assert.equal(ui.next.disabled,index===cards.length-1);
        assert.equal(ui.gallery.children.length,card.images.length);
        for (const pic of ui.gallery.children) {
          const src=pic.children[1].src;
          const target=path.resolve(path.dirname(file),src);
          assert.ok(target.startsWith(path.join(root,study)+path.sep));
          if (visible && interruptedB) assert.equal(path.dirname(target),path.join(root,study,"blobs"));
          assert.equal(fs.realpathSync(target),target);
          assert.ok(src.endsWith(".png") && fs.statSync(target).isFile());
          images++;
        }
        steps++;
      }
      location.hash="#"+id+"/"+(cards.length+1);
      window.hashchange();
      assert.equal(ui.gallery.children.length,0);
      assert.equal(ui.detail.textContent,"");
    }
    assert.equal(steps,interruptedB?170:(visible?82:83));
    console.log(mode, steps, "steps and", images, "private image links passed");
  }
}
