// Optional interaction smoke test. Uses the source template and made-up events only.
"use strict";
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const assert = require("node:assert/strict");

const template = fs.readFileSync(path.join(__dirname, "../sixway/exhibit.html"), "utf8");
const script = template.split("<script>")[1].split("</script>")[0];
const ui = {};
function element(tag) {
  return {
    tagName: tag.toUpperCase(),
    children: [],
    replaceChildren(...xs) { this.children = xs; },
    prepend(x) { this.children.unshift(x); },
    append(x) { this.children.push(x); },
    setAttribute(k, v) { this[k] = v; },
  };
}
for (const m of template.matchAll(/<([a-z]+) [^>]*?id="([^"]+)"/g)) {
  assert.ok(!ui[m[2]], m[2]);
  ui[m[2]] = element(m[1]);
}
const document = {
  createElement: element,
  getElementById: id => ui[id],
  addEventListener: (type, callback) => { document[type] = callback; },
};
const window = {addEventListener: (name, callback) => { window[name] = callback; }};
const location = {hash: ""};
const steps = Array.from({length: 80}, (_, i) => ({
  key: i === 2 ? "pause" : "LeftCtrl+M",
  note: i % 5 === 0 ? "test note" : "",
  mode: "Normal", result: "Normal",
  before: "v" + i, after: "v" + (i + 1), pre: i === 2 ? null : "p" + (i + 1),
  timing: {changed: 0, age: 3, count: 2, inference: 1, wait: 0.01, state_changes: []},
  changed: [], effects: [], moved: i > 7, ticks: 1,
}));
const live = {
  arm: "A", code: "r01", base: "../unit/", source: "investigator/test/",
  model: "fixture", revised: false, rep: 1, cap: 80, stop: "cap", steps,
};
ui.data.textContent = JSON.stringify([
  live,
  {...live, arm: "B", steps: [], stop: "stop", terminal: 1},
  {...live, arm: "C", steps: steps.slice(0, 29), stop: "invalid", terminal: 30},
]);
vm.runInNewContext(script, {document, location, window}, {timeout: 1000});
assert.equal(ui.first.src, "../unit/v0");
assert.equal(ui.second.src, "../unit/v1");
assert.equal(ui.track.children.length, 80);
assert.equal(ui.links.children[2].href, "../unit/investigator/test/input.2");

ui.context.onclick();
assert.ok(ui.companion.hidden);
ui.forward.onclick();
assert.equal(ui.first.src, "../unit/v0");
assert.equal(ui.second.src, "../unit/v1");
ui.drift.onclick();
assert.equal(ui.second.src, "../unit/p2");
ui.forward.onclick();
assert.ok(ui.drift.disabled);
assert.equal(ui.links.children.length, 3);
assert.equal(ui.first.src, "../unit/v2");
assert.equal(ui.second.src, "../unit/v3");
ui.track.children[79].onclick();
assert.ok(ui.forward.disabled);
ui.single.onclick();
assert.ok(ui.companion.hidden);
assert.equal(ui.first.src, "../unit/v79");
document.keydown({key: " ", target: ui.review, preventDefault() {}});
assert.equal(ui.first.src, "../unit/v80");
ui.marks.onchange({target: {value: "5"}});
assert.equal(ui.note.textContent, "test note");
ui.life.onchange({target: {value: "1"}});
assert.ok(ui.review.hidden);
assert.match(ui.ending.textContent, /Voluntary stop at 1/);
ui.life.onchange({target: {value: "2"}});
assert.equal(ui.track.children.length, 29);
assert.match(ui.ending.textContent, /Invalid response at 30/);

location.hash = "#A1-27";
assert.ok(window.hashchange());
assert.equal(ui.first.src, "../unit/v26");
ui.context.onclick();
assert.equal(ui.history.textContent.split(" → ").length, 8);
assert.equal(ui.links.children[0].href, "#A1-27");
for (const hash of ["#A1-81", "#A1-3<script>", "#B1-7", "#C1-30"]) {
  location.hash = hash;
  assert.equal(window.hashchange(), false);
}
location.hash = "#C1-29";
assert.ok(window.hashchange());
assert.equal(ui.first.src, "../unit/v28");
assert.equal(ui.second.src, "../unit/v29");
console.log("Synthetic replay controls and terminal boundaries passed.");
