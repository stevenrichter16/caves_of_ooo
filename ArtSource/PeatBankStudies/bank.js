// The Sodden. The cell map belongs to the scene, independently of the paint.
(() => {
  "use strict";
  const $ = (id) => document.getElementById(id),
    screen = $("bank"),
    view = screen.getContext("2d");
  const W = 400,
    H = 264,
    X = (i) => 16 * i + 8,
    Y = (j) => 24 * j + 21,
    clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const shore = [22, 20, 19, 17, 16, 17, 18, 16, 17, 19, 20],
    pier = (x, y) => y === 5 && x >= 16 && x <= 22;
  const inside = (x, y) => x >= 0 && y >= 0 && x < 25 && y < 11;
  const earth = (i, j) => i < shore[clamp(j, 0, 10)];
  const points = [
    [4, 3, "door"],
    [2, 3, "chest"],
    [6, 3, "chest"],
    [3, 1, "bench"],
    [4, 1, "bench"],
    [6, 1, "still"],
    [3, 5, "cutter"],
    [10, 8, "snake"],
    [19, 7, "frog"],
    [9, 3, "rack"],
    [10, 3, "rack"],
    [10, 2, "tree"],
    [11, 2, "tree"],
    [1, 9, "tree"],
    [2, 9, "tree"],
    [15, 10, "tree"],
    [16, 10, "tree"],
    [13, 2, "rock"],
    [1, 4, "rock"],
    [8, 7, "rock"],
    [13, 10, "rock"],
    [0, 10, "rock"],
    [3, 10, "log"],
    [4, 10, "log"],
    [5, 10, "log"],
  ];
  const feature = (i, j) => points.find(([x, y]) => x === i && y === j)?.[2];
  let door = false;
  const opened = new Set();
  function allowed(i, j) {
    if (!inside(i, j) || (!earth(i, j) && !pier(i, j))) return false;
    if (i >= 1 && i <= 7 && j <= 3 && (i === 1 || i === 7 || j === 0 || j === 3))
      return i === 4 && j === 3 && door;
    return !feature(i, j);
  }
  let mode = 1,
    night = false,
    flat = false,
    clock = 0,
    grid = false,
    showArt = false;
  let motion = !matchMedia("(prefers-reduced-motion: reduce)").matches;
  const hero = { i: 12, j: 5, step: 0, last: -1000 };
  const actor = new Image(),
    frog = new Image();
  actor.src = "../../Assets/Resources/Sprites/Live16x24/opening-motion.png";
  frog.src = "../../Assets/Resources/Sprites/Live16x24/reedfrog.png";
  const layer = document.createElement("canvas");
  layer.width = W;
  layer.height = H;
  let c = view,
    seed = 1;
  function roll(n) {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    return Math.floor((seed / 4294967296) * n);
  }
  function box(x, y, w, h, color) {
    c.fillStyle = color;
    c.fillRect(Math.round(x), Math.round(y), Math.round(w), Math.round(h));
  }
  const dot = (x, y, color) => box(x, y, 1, 1, color);
  function oval(x, y, rx, ry, color) {
    for (let d = -ry; d <= ry; d++) {
      const w = Math.floor((rx + 0.4) * Math.sqrt(1 - (d * d) / ((ry + 0.3) * (ry + 0.3))));
      box(x - w, y + d, 2 * w + 1, 1, color);
    }
  }
  function line(x, y, u, v, color, width = 1) {
    const steps = Math.max(Math.abs(x - u), Math.abs(y - v), 1);
    for (let k = 0; k <= steps; k++)
      box(x + ((u - x) * k) / steps, y + ((v - y) * k) / steps, width, width, color);
  }
  function sprite(x, y, rows, inks) {
    rows.forEach((row, dy) => {
      for (let dx = 0; dx < row.length; dx++) if (inks[row[dx]]) dot(x + dx, y + dy, inks[row[dx]]);
    });
  }
  // Dark to light. Twilight is painted with its own ramps, with warm light confined to the shop.
  const palettes = [
    {
      grass: "287250 408f4c 5da858 82bf54 91ca58 abdb61 dcea81",
      water: "124954 14645b 12846d 189b77 44cc93 99f6bf",
      soil: "4f3340 764044 b86549 d98550 f9bd76",
      leaf: "102f39 17513a 25743d 409944 74c542 c1ee59",
      rock: "332844 5e5466 91838a c2afa4 e2ce99",
    },
    {
      grass: "1f4137 365834 506e3c 728842 819346 99a64d cacc68",
      water: "07242b 073536 0b4b4c 125e5a 2b817c 7cc6b4",
      soil: "402b2e 714937 935f40 b07b4f daab69",
      leaf: "142f31 244330 42602d 6c842d a2ae36 dcdc5d",
      rock: "212835 474653 756c68 9d9180 d2bd8e",
    },
    {
      grass: "072430 0d3739 105049 196054 216858 3a835c 86a960",
      water: "061d2d 063141 074555 095568 178087 63bec0",
      soil: "2b2133 433140 67444b 946358 c58b65",
      leaf: "061624 0b2c34 11423f 276151 588448 f4963d",
      rock: "0e182c 312b44 504861 7e6b76 d78157",
    },
  ];
  let g, w, s, l, r;
  const ink = "#171923",
    yellow = "#ffdf86",
    brass = "#d4933d",
    rope = "#62c1a3";
  function shadow(x, y, rx, ry, alpha = 0.45) {
    c.save();
    c.globalAlpha *= alpha;
    oval(x, y, rx, ry, night ? "#010b1c" : "#112829");
    c.restore();
  }
  function light(x, y, radius, power, rgb) {
    const lamp = c.createRadialGradient(x, y, 0, x, y, radius);
    lamp.addColorStop(0, "rgba(" + rgb + "," + power + ")");
    lamp.addColorStop(0.45, "rgba(" + rgb + "," + power * 0.42 + ")");
    lamp.addColorStop(1, "rgba(" + rgb + ",0)");
    c.save();
    c.globalCompositeOperation = "lighter";
    c.fillStyle = lamp;
    c.fillRect(x - radius, y - radius, radius * 2, radius * 2);
    c.restore();
  }
  function leaves(x, y, n, height, highlight = false) {
    for (let k = 0; k < n; k++) {
      const ox = x + roll(n * 2) - n,
        dx = roll(7) - 3,
        h = 2 + roll(height);
      line(ox, y, ox + dx, y - h, g[roll(2)]);
      line(ox - 1, y - 1, ox + dx - 1, y - h, g[roll(2) + 2]);
      line(ox + dx - 1, y - h, ox + dx - 1, y - h + Math.floor(h / 3), highlight ? g[6] : g[5]);
    }
  }
  function flowers(x, y, count) {
    shadow(x, y, 6, 1, 0.35);
    leaves(x, y, 6, 6, true);
    for (let i = 0; i < count; i++) {
      const u = x - 6 + i * 4 + roll(2),
        v = y - 6 - roll(8);
      line(u, y - 2, u + (u < x ? -1 : 1), v, g[5]);
      const living = night && x > 220;
      box(u - 1, v - 1, 3, 2, living ? "#7ae4cf" : night ? "#a8968a" : "#e8cf88");
      box(u, v - 2, 1, 2, "#fffad2");
      if (living) light(u, v, 6, 0.22, "28,153,153");
    }
  }
  function stone(x, y, size) {
    shadow(x + 4, y, size + 2, 3);
    oval(x, y - 3, size, 5, r[0]);
    oval(x - 1, y - 4, size - 1, 5, r[1]);
    oval(x - 2, y - 6, size - 3, 4, r[2]);
    oval(x - 4, y - 8, Math.max(size - 6, 2), 2, r[3]);
    box(x - 4, y - 10, 4, 1, r[4]);
    line(x - 2, y - 6, x - 5, y - 3, r[1]);
    box(x + 3, y - 5, 3, 2, r[1]);
    dot(x + 3, y - 8, r[4]);
    dot(x - 5, y - 8, g[6]);
    for (let i = 0; i < 5; i++) box(x - 7 + roll(9), y - 9 + roll(4), roll(3) + 1, 1, roll(2) ? g[5] : g[6]);
  }
  function trail(y) {
    const bends = [
      [0, 72],
      [96, 72],
      [109, 76],
      [123, 96],
      [144, 141],
      [153, 158],
      [166, 172],
      [185, 181],
      [207, 169],
      [229, 148],
      [264, 122],
    ];
    const t = bends.findIndex(([h]) => h > y);
    const [a, b] = bends[t - 1],
      [m, n] = bends[t];
    return Math.round(b + ((n - b) * (y - a)) / (m - a));
  }
  function ground() {
    seed = 82;
    box(0, 0, W, H, g[3]);
    for (let k = 0; k < (flat ? 60 : 330); k++) {
      const x = roll(349),
        y = roll(H),
        shade = roll(4) ? g[4] : g[2];
      c.globalAlpha = flat ? 0.25 : 0.44;
      for (let m = 0; m < 8; m++) oval(x + roll(19) - 9, y + roll(10) - 5, 3 + roll(12), roll(4), shade);
    }
    c.globalAlpha = 1;
    for (let y = 83; y < H; y++) {
      let x = trail(y),
        width = 8 + Math.floor(Math.sin(y / 16) * 2) + roll(3);
      box(x - width, y, 2 * width, 1, s[3]);
      if (!flat) {
        box(x - width + roll(5), y, 4 + roll(10), 1, s[2]);
        box(x + width - 3 + roll(4), y, roll(5), 1, s[2]);
        for (let k = 0; k < 6; k++)
          box(x - 13 + roll(24), y, 1 + roll(4), 1, roll(3) === 0 ? g[4] : s[2 + roll(3)]);
      } else if (roll(7) === 0) box(x + roll(9) - 5, y, 5, 2, s[4]);
    }
    for (let i = 0; i < (flat ? 135 : 850); i++) {
      let x = roll(340),
        y = roll(H);
      if (y > 85 && Math.abs(x - trail(y)) < 9) continue;
      if (flat) {
        if (i % 2 === 0) leaves(x, y, 3, 3);
        continue;
      }
      const color = roll(4) === 0 ? g[2] : g[5];
      for (let k = 0; k < 4; k++) {
        const u = x + roll(7),
          v = y + roll(4);
        box(u, v, roll(3) + 1, 1, color);
        if (roll(2)) dot(u + 1, v - 1, color);
      }
      if (roll(6) === 0) leaves(x, y, 4, 3);
    }
    for (const [x, y] of [
      [10, 116],
      [18, 157],
      [125, 102],
      [158, 74],
      [243, 112],
      [120, 224],
      [240, 175],
      [35, 248],
      [298, 244],
      [244, 30],
      [231, 73],
      [265, 158],
      [284, 13],
      [207, 252],
    ])
      flowers(x, y, 3);
    for (const [x, y] of [
      [12, 85],
      [3, 64],
      [160, 72],
      [249, 102],
      [151, 51],
      [10, 150],
      [227, 242],
      [97, 253],
      [263, 250],
      [292, 245],
      [297, 19],
      [239, 42],
      [19, 223],
      [66, 214],
      [193, 73],
    ])
      leaves(x, y, 10, 16, true);
  }
  // The edge is rounded within a short distance of each grid corner.
  // Feet in the dry cell remain on top of the lip. Only the pier bridges water.
  function bankX(y) {
    const yi = Math.floor(y / 24),
      row = clamp(yi, 0, 10),
      dx = shore[row] * 16,
      near = y - yi * 24;
    let edge = dx;
    if (near < 4 && row > 0) edge += ((shore[row - 1] * 16 - dx) * (4 - near)) / 9;
    if (near > 21 && row < 10) edge += ((shore[row + 1] * 16 - dx) * (near - 21)) / 6;
    return Math.round(edge + Math.sin(y * 0.167) * 2 + Math.sin(y * 0.059) * 2);
  }
  const wetEdge = [];
  function shoreline() {
    seed = 118;
    const peat = night
      ? ["#0d1425", "#211e33", "#39283f", "#573650", "#995854"]
      : ["#181c23", "#372526", "#58342c", "#76503b", "#b48853"];
    for (let y = 0; y < H; y++) {
      let x = bankX(y),
        end = x;
      if (!flat) for (let a = 1; a < 17; a++) end = Math.max(end, bankX(y - a));
      end += flat ? 1 : 6;
      wetEdge[y] = end;
      box(x, y, W - x, 1, w[2]);
      box(x, y, end - x + 8 + roll(4), 1, w[1]);
      box(x, y, end - x + 4, 1, w[0]);
      if (!flat) {
        for (let u = x; u < end; u++) {
          let d = 0;
          while (d < 16 && u >= bankX(y - d)) d++;
          if (d === 16) d = 10 + (u - x);
          const seam = Math.floor(d + Math.sin(u * 0.24) * 1.5 + Math.sin(u * 0.65));
          let band = seam < 4 ? 0 : seam < 7 ? 1 : seam < 10 ? 2 : seam < 12 ? 1 : seam < 15 ? 2 : 0;
          if ((u * 7) % 13 < 2) band = Math.max(0, band - 1);
          dot(u, y, peat[Math.min(3, band + (roll(6) === 0 ? 1 : 0))]);
        }
      }
      if (flat || roll(3) === 0) box(end + 2, y, flat ? 3 : 1 + roll(6), 1, w[4]);
      if (!flat && end - x > 12 && roll(3) === 0) box(end - 1, y, 2, 1, w[5]);
    }
    for (let y = 0; y < H; y++) {
      const x = bankX(y),
        next = bankX(y + 1);
      const start = Math.min(x, next);
      for (let u = start; u <= x; u++) {
        if (!flat && roll(6) === 0) {
          const len = 4 + roll(11);
          line(u, y, u + 1, y + len, peat[3]);
          line(u, y, u - 1, y + Math.floor(len * 0.6), night ? "#e68445" : "#c18a44");
          if (len > 8) line(u, y + 4, u - 2, y + 8, peat[4]);
        }
        box(u - 3, y, 4, 1, g[5]);
        if (!flat && roll(3) === 0) box(u - 2, y - 2, 2, 3 + roll(3), g[4]);
        if (roll(3) === 0) box(u - 3, y - 1, 3, 1, g[6]);
        if (roll(9) === 0) leaves(u - 5, y, 4, 4, true);
      }
    }
    if (!flat)
      for (let y = 0; y < H; y++) {
        const x = wetEdge[y] + 12 + roll(7);
        // Broken bands of reflected sky, separated from the silhouette of the bank.
        const u = 364 + Math.round(Math.sin(y / 21) * 11 + Math.sin(y / 42) * 15);
        if (u > x) {
          c.globalAlpha = 0.52;
          box(Math.max(x, u - 25 - roll(12)), y, 55 + roll(14), 1, w[3]);
          if (roll(5) === 0) box(u - 14 + roll(16), y, 5 + roll(18), 1, w[4]);
          c.globalAlpha = 1;
        }
      }
    for (let i = 0; i < 95; i++) {
      const x = 259 + roll(141),
        y = roll(H);
      if (x > wetEdge[y] + 12) box(x, y, roll(10) + 1, 1, w[3]);
    }
  }
  function lily(x, y, n) {
    oval(x + 1, y + 2, n, Math.ceil(n * 0.5), w[0]);
    oval(x, y + 1, n, Math.ceil(n * 0.5), l[2]);
    oval(x, y, n, Math.ceil(n * 0.5), night ? g[5] : l[4]);
    box(x - n + 1, y - 1, n - 1, 1, night ? g[6] : l[5]);
    for (let j = 0; j < 3; j++) box(x + j + 1, y + j, n - j, 1, w[2]);
  }
  function reed(x, y, shift) {
    seed = x;
    oval(x, y, 10, 2, w[1]);
    box(x - 8, y + 2, 16, 1, w[4]);
    for (let k = 0; k < 9; k++) {
      const u = x + roll(19) - 9,
        t = (u < x ? -1 : 1) * (roll(5) + 1) + shift,
        v = y - 8 - roll(17);
      line(u, y, u + t, v, l[1], 2);
      line(u, y, u + t, v, g[5]);
      line(u + t, v, u + t, v + 3, g[6]);
      if (k % 3 === 0) {
        box(u + t - 1, v - 5, 2, 6, s[2]);
        box(u + t - 1, v - 5, 1, 4, brass);
      }
      box(u + roll(3), y + 3, 1, roll(8), w[1]);
    }
  }
  function post(x, y, h) {
    box(x - 4, y - h, 9, h, ink);
    box(x - 3, y - h, 7, h - 1, "#643b29");
    box(x - 2, y - h + 1, 2, h - 3, "#ab6937");
    box(x + 1, y - h, 1, h - 1, "#92532d");
    box(x - 4, y - h, 9, 3, ink);
    box(x - 3, y - h, 7, 2, "#edbb79");
    box(x - 1, y - h + 1, 3, 1, "#ae713e");
    box(x - 4, y - h + 5, 9, 3, ink);
    box(x - 4, y - h + 5, 7, 1, rope);
    box(x - 3, y - h + 6, 5, 1, "#2b796f");
  }
  function landing() {
    seed = 11;
    shadow(325, 144, 48, 6, 0.57);
    box(267, 125, 98, 19, ink);
    box(270, 132, 94, 10, "#513231");
    if (!flat)
      for (let i = 0; i < 13; i++) {
        box(285 + 6 * i, 142, 5, 1, s[1]);
        box(285 + 6 * i, 145 + roll(3), 3, 1, w[0]);
        box(285 + 6 * i, 151 + roll(6), 2 + roll(3), 1, w[1]);
      }
    for (let i = 0; i < 13; i++) {
      const x = 284 + 6 * i,
        y = 126 + roll(2);
      box(x, y, 5, 14, s[3]);
      box(x, y, 1, 13, s[4]);
      box(x + 3, y + 2, 1, roll(10), s[2]);
      dot(x + 2, y + 11, ink);
      if (i % 4 === 0) box(x + 1, y, 3, 10, s[2]);
      box(x + 1, y + roll(7), 1, 6, s[4]);
      box(x + roll(3), y + 13, 3, 1, s[2]);
    }
    for (let i = 0; i < 4; i++) {
      box(266 + i * 5, 122 + i, 6, 17, ink);
      box(266 + i * 5, 122 + i, 4, 15, s[3]);
      box(266 + i * 5, 122 + i, 1, 15, s[4]);
    }
    for (const x of [290, 363]) {
      post(x, 127, 10);
      post(x, 153, 15);
      for (let j = 0; j < 6; j++) box(x - 3 + roll(3), 154 + j * 2, 3 + roll(4), 1, j === 0 ? w[5] : w[1]);
    }
  }

  // The ochre seam on the cut face repeats on the cakes and in the basket.
  function peat(x, y, n, fresh) {
    box(x, y, n, 5, ink);
    box(x + 1, y + 1, n - 2, 3, fresh ? "#402633" : "#683733");
    box(x + 1, y, n - 2, 1, fresh ? "#83483a" : "#a66743");
    box(x + 2, y + 2, n - 5, 1, fresh ? "#6f3a2f" : "#89442f");
    dot(x + 2, y, "#ce8d4e");
    dot(x + n - 3, y + 2, "#3e252a");
  }
  function peatWorks() {
    // The cut is confined to the edge of the high ground. The last dry cell stays clear.
    if (!flat) {
      for (let u = 276; u < 300; u++) {
        const t = 71 + Math.floor(Math.sin(u * 1.1));
        box(u, t - 3, 1, 4, night ? "#4a303a" : "#624030");
        box(u, t, 1, 1, night ? "#b35939" : "#b77841");
        box(u, t + 1, 1, 2, ink);
        if (u % 8 === 0) box(u, t - 2, 1, 6, ink);
      }
      for (let i = 0; i < 3; i++) {
        box(276 + i * 8, 75, 7, 4, night ? "#311e32" : "#412834");
        box(277 + i * 8, 76, 5, 1, night ? "#874039" : "#995435");
        dot(279 + i * 8, 79, night ? "#906256" : "#e3944d");
      }
    }
    shadow(163, 94, 18, 3, 0.53);
    for (const x of [147, 170]) {
      line(x, 85, x - 2, 91, ink, 3);
      line(x, 85, x + 3, 91, ink, 3);
      line(x, 85, x - 2, 91, s[3]);
      line(x, 85, x + 3, 91, s[2]);
    }
    box(144, 82, 31, 6, ink);
    box(145, 83, 29, 2, "#c5864d");
    box(145, 86, 29, 1, "#80452d");
    for (const x of [146, 170]) box(x, 84, 3, 2, rope);
    for (let i = 0; i < 3; i++) peat(145 + i * 10, 79, 10, i === 2);
    peat(147, 75, 10, false);
    peat(157, 75, 10, true);
    peat(151, 71, 10, false);
    line(176, 78, 180, 91, ink, 2);
    line(176, 78, 180, 91, "#e2a45a");
    box(173, 74, 6, 5, ink);
    box(174, 75, 4, 1, yellow);
    box(177, 88, 7, 5, ink);
    box(178, 89, 5, 4, "#90a393");
    box(179, 93, 3, 1, "#c6d1ad");
  }

  // Bent bog alders. Multiple crowns, lit bark seams and exposed roots share two trunk cells.
  const trees = [
    [177, 68, 1],
    [28, 236, 1],
    [253, 260, -1],
  ];
  const alders = [];
  function limb(x, y, dx, dy, width) {
    const bark = night
      ? ["#100f24", "#3b2332", "#774449", "#c37254", "#f3b965"]
      : ["#222028", "#483732", "#8a6346", "#c79f69", "#f9da90"];
    const n = Math.max(Math.abs(dx), Math.abs(dy), 1);
    for (let a = 0; a <= n; a++) {
      const u = x + Math.round((dx * a) / n),
        v = y + Math.round((dy * a) / n);
      oval(u, v, width, width, bark[0]);
    }
    for (let a = 0; a <= n; a++) {
      const u = x + Math.round((dx * a) / n),
        v = y + Math.round((dy * a) / n);
      oval(u, v, width - 1, width - 1, bark[1]);
      oval(u - 1, v - 1, Math.max(0, width - 2), Math.max(0, width - 2), bark[2]);
      if (roll(4)) box(u - Math.max(1, width - 1), v - 1, Math.max(1, Math.floor(width / 2)), 1, bark[3]);
      if (roll(5) === 0) dot(u - width + 1, v - 1, bark[4]);
    }
  }
  function crown(x, y, rx, ry, lit) {
    let blobs = [];
    for (let i = 0; i < 22; i++) {
      const xoff = roll(2 * rx) - rx;
      const h = Math.round(Math.sqrt(1 - (xoff * xoff) / (rx * rx)) * ry);
      blobs.push([x + xoff, y + roll(h + 1) - h, 3 + roll(6), 2 + roll(5)]);
    }
    blobs.push([x, y - 2, rx - 2, ry - 1]);
    for (let [u, v, a, b] of blobs) oval(u + 1, v + 3, a + 1, b + 1, l[0]);
    for (let [u, v, a, b] of blobs) oval(u, v + 1, a, b, l[1]);
    for (let [u, v, a, b] of blobs) {
      if (v < y || roll(3) === 0) oval(u - 1, v - 1, a - 1, b - 1, l[2]);
      if (v < y - ry / 3 && u < x + rx * 0.77) oval(u - 2, v - 2, a - 1, b - 1, l[3]);
    }
    // Small shelves of light at the top, deep grooved gaps along the lower contour.
    for (let [u, v, a, b] of blobs) {
      if (v > y - ry / 2 || u > x + rx * 0.78) continue;
      if (lit) {
        oval(u - 2, v - 3, a - 2, Math.max(1, b - 2), l[4]);
        if (u < x + rx * 0.45 && v < y - ry * 0.54) {
          oval(u - 3, v - 4, a - 2, Math.max(1, b - 3), l[5]);
          if (night) box(u - a, v - b - 1, 4, 1, "#ffca5e");
        }
      }
      for (let k = 0; k < 4; k++) {
        const p = u + roll(a * 2) - a - 2,
          q = v + roll(b) - b - 1;
        box(p, q, 1 + roll(3), 1, l[lit ? 3 + roll(3) : 2 + roll(2)]);
      }
    }
    for (let k = 0; k < 13; k++) {
      const p = x + roll(rx * 2) - rx,
        q = y + roll(4);
      box(p, q, 2 + roll(4), 2, l[roll(3)]);
      dot(p + 1, q - 1, l[2]);
      if (!flat && roll(6) === 0) {
        box(p + 1, q + 1, 1, 3 + roll(4), l[1]);
        dot(p + 2, q + 3, l[2]);
      }
    }
    if (!flat && lit) {
      // Rim light in small broken terraces across the windward side.
      for (let j = -rx + 2; j < rx - 2; j++) {
        let v = y - ry + Math.round((j * j * ry) / (rx * rx)) + Math.floor(Math.sin(j / 3) * 1.8) + roll(3);
        const height = 2 + roll(4);
        box(x + j, v, 1, height, l[4]);
        if (j < rx * 0.52 && roll(5)) box(x + j, v, 1, 1 + roll(3), l[5]);
        if (roll(3) === 0) box(x + j, v + height + roll(5), 2, 1, l[3 + roll(2)]);
      }
    }
  }
  function tree(x, y, side) {
    seed = x + 81;
    c.save();
    c.translate(x, y);
    c.scale(side, 1);
    const branches = [
      [-10, 0, -2, -16, 4],
      [-12, -2, -9, 2, 2],
      [-6, -2, 7, 4, 2],
      [5, 0, 9, -15, 4],
      [6, -3, 14, 4, 2],
      [-12, -16, -5, -11, 4],
      [-17, -27, 2, -17, 3],
      [-15, -29, -14, -6, 2],
      [-29, -35, -7, -10, 2],
      [-14, -40, 12, -9, 2],
      [14, -15, 0, -9, 4],
      [14, -23, 14, -9, 3],
      [26, -32, 11, -12, 2],
      [26, -32, 17, 1, 2],
      [43, -31, 9, -7, 2],
      [14, -21, -4, -16, 3],
      [10, -37, 6, -10, 2],
      [10, -36, -10, -7, 2],
    ];
    if (flat) c.translate(0, 4);
    const old = x === 28,
      young = x === 253;
    if (old)
      branches.push([31, -34, 14, 8, 2], [45, -26, 9, -3, 1], [-9, -7, -14, -8, 2], [16, -18, 13, -2, 2]);
    if (young) branches.push([-12, -18, -13, -2, 2], [-25, -20, -6, -7, 1], [5, -12, -5, -10, 2]);
    for (const [a, b, u, v, h] of branches) limb(a, b, u, v, h);
    if (!flat) {
      const stripe = night ? "#b36c55" : "#dcc18c";
      for (const [a, b, u, v] of [
        [-14, -6, -13, -15],
        [-14, -15, -19, -25],
        [8, -3, 12, -17],
        [11, -17, 10, -28],
        [12, -23, 26, -32],
        [26, -32, 37, -43],
        [-16, -27, -30, -34],
        [-18, -28, -16, -39],
      ]) {
        line(a, b, u, v, stripe);
        for (let j = 0; j < 10; j++) {
          const q = Math.floor(a + ((u - a) * j) / 10),
            t = Math.floor(b + ((v - b) * j) / 10);
          if (roll(2)) box(q, t, 2 + roll(2), 1, roll(3) ? stripe : ink);
          if (roll(3) === 0) dot(q, t - 1, night ? "#f7a64f" : "#faeac2");
        }
      }
      for (const [a, b] of [
        [-18, -28],
        [-13, -12],
        [10, -21],
        [23, -31],
        [32, -34],
        [3, -4],
        [-14, -7],
      ]) {
        box(a, b, 4, 3, l[3]);
        box(a, b, 3, 1, l[5]);
        box(a + 1, b + 2, 1, roll(6) + 1, l[4]);
      }
    }
    if (old) {
      crown(-28, -53, 19, 11, false);
      crown(-9, -57, 18, 12, true);
      crown(12, -51, 12, 9, true);
      crown(35, -43, 11, 7, false);
      crown(51, -30, 12, 6, true);
      crown(30, -22, 8, 5, false);
      crown(40, -47, 11, 6, true);
    } else if (young) {
      crown(-31, -29, 10, 6, false);
      crown(-16, -45, 14, 10, false);
      crown(-25, -48, 9, 6, true);
      crown(44, -37, 12, 8, true);
      crown(28, -45, 14, 7, false);
      crown(11, -54, 16, 11, true);
      crown(-6, -53, 14, 7, true);
    } else {
      crown(-32, -45, 10, 6, false);
      crown(-15, -51, 16, 10, true);
      crown(43, -39, 14, 6, false);
      crown(56, -40, 10, 5, true);
      crown(35, -49, 14, 9, true);
      crown(10, -48, 14, 8, false);
      crown(10, -57, 13, 7, true);
    }
    leaves(-13, 2, 4, 7, true);
    leaves(11, 3, 5, 8, true);
    c.restore();
  }
  function log() {
    seed = 417;
    shadow(73, 259, 29, 4);
    limb(49, 259, 44, -10, 5);
    limb(80, 251, 7, -10, 2);
    limb(92, 249, 9, 1, 2);
    oval(48, 259, 4, 5, ink);
    oval(48, 259, 3, 4, s[4]);
    oval(48, 259, 2, 3, s[2]);
    for (let i = 0; i < 45; i++) {
      const u = 55 + roll(31),
        v = 253 - Math.floor((u - 55) / 4) + roll(4);
      box(u, v, 3, 1 + roll(3), g[2 + roll(4)]);
    }
    leaves(88, 261, 6, 7, true);
  }
  function drawChest(i, active) {
    const x = X(i) - 8,
      y = 80;
    shadow(x + 10, 94, 10, 2);
    const wood =
      i === 6 ? ["#643e2d", "#b5763e", "#e7a851", "#f6cd76"] : ["#492e2d", "#84452e", "#bf7342", "#da9a5e"];
    box(x, y, 16, 14, ink);
    box(x + 1, y + 1, 14, 11, wood[0]);
    for (const t of [7, 10]) {
      box(x + 1, y + t, 14, 2, wood[1]);
      box(x + 1, y + t, 5, 1, wood[2]);
    }
    const ly = y - (active ? 5 : 0);
    if (active) {
      box(x, y, 16, 7, ink);
      box(x + 1, y + 2, 14, 2, "#372729");
      box(x + 2, y + 4, 12, 1, wood[3]);
    }
    box(x, ly, 16, 6, ink);
    box(x + 1, ly + 1, 14, 4, wood[2]);
    box(x + 1, ly + 1, 14, 1, wood[3]);
    box(x + 1, ly + 3, 14, 1, wood[1]);
    for (let offset of [2, 12]) {
      box(x + offset, ly + 1, 2, 5, "#382d34");
      box(x + offset, y + 7, 2, 6, "#382d34");
      dot(x + offset, ly + 1, "#adb2a0");
      dot(x + offset, y + 11, "#ad9c72");
    }
    box(x + 6, y + 5, 4, 5, ink);
    box(x + 7, y + 6, 2, 3, i === 6 ? yellow : "#adc0ac");
    dot(x + 8, y + 7, ink);
  }
  function bench() {
    const x = 48,
      y = 34;
    shadow(x + 17, y + 10, 19, 4, 0.7);
    for (const a of [0, 27]) {
      box(x + a, y + 2, 5, 10, ink);
      box(x + a + 1, y + 2, 2, 9, "#855033");
      box(x + a + 1, y + 6, 1, 4, "#c98442");
    }
    box(x, y + 5, 31, 3, "#533129");
    box(x + 7, y + 5, 14, 2, "#1c534e");
    box(x + 9, y + 5, 9, 1, rope);
    box(x - 1, y - 5, 34, 10, ink);
    for (const a of [-4, -1, 2]) {
      box(x, y + a, 32, 2, "#b57035");
      box(x, y + a, 31, 1, a > 0 ? "#dc9041" : "#f0b55e");
    }
    box(x + 2, y - 7, 10, 6, ink);
    box(x + 2, y - 7, 10, 2, "#9d744a");
    box(x + 3, y - 5, 6, 3, "#704232");
    box(x + 21, y - 9, 5, 7, ink);
    box(x + 21, y - 8, 4, 4, "#d0a36c");
    box(x + 20, y - 9, 6, 2, "#efc386");
    line(x + 24, y - 9, x + 27, y - 15, ink, 2);
    for (const a of [4, 12, 22]) box(x + a, 11, 2, 12, "#ce8848");
    box(x + 2, 9, 6, 2, "#edb55e");
    box(x + 2, 19, 6, 5, "#8f9590");
    box(x + 2, 19, 2, 4, "#e3d5aa");
    box(x + 3, 24, 4, 1, "#708481");
    line(x + 12, 12, x + 15, 10, "#b9b8a3", 2);
    line(x + 15, 10, x + 19, 13, "#b9b8a3");
    dot(x + 19, 14, "#e4d3b6");
    box(x + 20, 10, 7, 4, ink);
    box(x + 21, 10, 6, 3, "#ae7549");
    box(x + 21, 10, 6, 1, "#ecac59");
  }
  function still() {
    const x = X(6);
    shadow(x + 3, 45, 13, 3, 0.7);
    box(x - 11, 37, 22, 10, ink);
    for (let i = 0; i < 3; i++) {
      box(x - 10 + 7 * i, 38, 6, 4, r[2]);
      box(x - 10 + 7 * i, 38, 6, 1, r[3]);
    }
    for (let i = 0; i < 2; i++) box(x - 10 + 14 * i, 43, 6, 3, r[1]);
    for (const [dx, dy, a, b] of [
      [-2, 12, 5, 9],
      [-1, 9, 17, 5],
      [12, 10, 4, 7],
    ]) {
      box(x + dx - 1, dy - 1, a + 2, b + 2, ink);
      box(x + dx, dy, a, b, "#a04a29");
      box(x + dx, dy, a > 7 ? a : 1, b > 7 ? b : 1, "#e98b41");
    }
    box(x - 2, 9, 3, 12, "#bf612c");
    box(x - 1, 10, 1, 11, "#ffb848");
    box(x, 10, 14, 1, "#ffb848");
    oval(x, 30, 10, 10, ink);
    oval(x, 30, 9, 9, "#7e3728");
    oval(x - 2, 29, 7, 9, "#ba592c");
    oval(x - 3, 27, 5, 7, "#df7732");
    oval(x, 23, 7, 5, ink);
    oval(x, 23, 6, 4, "#c56a31");
    oval(x - 2, 22, 4, 3, "#ffac44");
    box(x - 3, 17, 7, 3, ink);
    box(x - 3, 17, 6, 1, "#f3a342");
    box(x - 8, 25, 17, 1, "#702e24");
    box(x - 7, 24, 13, 1, "#f7b654");
    box(x - 6, 28, 2, 4, "#ffcf75");
    dot(x - 4, 29, "#ffe8a3");
    oval(x + 4, 32, 3, 3, ink);
    oval(x + 4, 32, 2, 2, "#ef9b40");
    oval(x + 4, 32, 1, 1, "#59242b");
  }
  function shop() {
    seed = 183;
    const boards = night
      ? ["#291d2a", "#503034", "#83412f", "#ba6335", "#ef9950"]
      : ["#392629", "#624030", "#96603e", "#bb8250", "#dbac69"];
    if (!flat) {
      box(22, 11, 113, 88, g[1]);
      box(134, 19, 5, 77, g[2]);
    }
    box(16, 1, 112, 94, ink);
    for (let y = 25; y <= 90; y += 5) {
      box(18, y, 108, 4, boards[2]);
      box(18, y, 108, 1, boards[3]);
      for (let k = 0; k < 9; k++) box(24 + roll(80), y + roll(4), 3 + roll(10), 1, boards[roll(2) + 2]);
      for (let x = 28 + roll(32); x < 114; x += 34) {
        box(x, y, 1, 4, boards[1]);
        dot(x + 2, y + 1, boards[1]);
      }
    }
    for (let x = 20; x < 123; x += 8) {
      box(x, 4, 7, 23, boards[0]);
      box(x, 5, 6, 17, boards[1]);
      box(x, 6, 1, 15, boards[2]);
      box(x + 3, 6, 1, 12, boards[0]);
    }
    for (const x of [17, 118]) {
      box(x, 5, 9, 76, ink);
      for (let y = 7; y < 82; y += 9) {
        box(x, y, 8, 8, boards[1]);
        box(x, y, 4, 8, boards[2]);
        box(x, y, 7, 2, l[3]);
        box(x + roll(4), y, 4, 1, l[5]);
      }
    }
    for (const [x, len, y] of [
      [18, 107, 1],
      [17, 46, 75],
      [81, 45, 75],
    ]) {
      box(x, y, len, 7, ink);
      box(x, y, len, 4, boards[2]);
      for (let v = 0; v < len; v++) {
        if (roll(7) === 0) continue;
        box(x + v, y, 1, 2 + roll(4), l[3]);
        box(x + v, y, 1, 1 + roll(2), l[5]);
      }
      if (y === 75) {
        box(x, y + 5, len, 13, ink);
        for (let n = 0; n < 3; n++)
          for (let z = 0; z < len - 2; z += 10) {
            box(x + z, y + 5 + n * 4, 9, 3, boards[1]);
            box(x + z, y + 5 + n * 4, 8, 1, boards[2]);
          }
      }
    }
    for (const x of [21, 122]) {
      post(x, 24, 22);
      post(x, 89, 21);
    }
    for (const x of [60, 84]) post(x, 94, 23);
    bench();
    still();
    box(34, 4, 1, 12, ink);
    box(30, 14, 9, 13, ink);
    box(31, 15, 7, 10, "#95512e");
    box(32, 17, 5, 7, "#ffc243");
    box(33, 18, 3, 5, "#ffffb1");
    if (night) {
      light(44, 28, 68, 0.58, "255,113,20");
      light(79, 34, 50, 0.44, "255,132,44");
    }
  }
  function shopState() {
    if (door) {
      // The open door swings against the jamb. The outside path crosses the threshold.
      box(64, 74, 16, 21, s[2]);
      for (let y = 75; y < 86; y += 5) {
        box(64, y, 16, 4, "#b47a43");
        box(64, y, 16, 1, "#daa05c");
        box(64, y + 4, 16, 1, "#623629");
      }
      box(64, 85, 16, 2, "#e4a555");
      box(64, 87, 16, 1, ink);
      for (let j = 0; j < 11; j++) {
        const spread = 4 + Math.floor(j / 3);
        box(72 - spread, 88 + j, spread * 2, 1, s[3]);
        box(68 + (j % 5), 88 + j, 2, 1, s[j % 2 ? 2 : 4]);
      }
      box(64, 73, 3, 14, ink);
      box(65, 75, 1, 10, "#895238");
      dot(66, 83, yellow);
      if (night) light(72, 88, 31, 0.65, "255,131,40");
    } else {
      box(64, 72, 16, 23, ink);
      for (let u = 65; u < 80; u += 3) {
        box(u, 73, 2, 20, "#a06036");
        box(u, 73, 1, 20, "#c1894b");
      }
      for (const y of [75, 88]) {
        box(65, y, 14, 3, ink);
        box(65, y, 11, 1, "#997244");
      }
      box(75, 81, 4, 5, ink);
      box(75, 81, 3, 3, yellow);
    }
    drawChest(2, opened.has(2));
    drawChest(6, opened.has(6));
    const f = [0, 1, 2, 1][Math.floor(clock / 190) % 4];
    light(34, 20, 20 + f, 0.43, "255,153,22");
    oval(104, 44, 3, 2, "#f14e1f");
    box(102, 42 - f, 2, 3 + f, "#ffa024");
    box(104, 43, 2, 2, "#fff39a");
    light(104, 44, 15 + f, 0.44, "247,83,11");
  }

  function wildlife() {
    const x = X(10) - 8,
      y = Y(8) - 13;
    shadow(x + 10, y + 12, 10, 2, 0.63);
    sprite(
      x,
      y,
      [
        "........#######.",
        ".......#rroooor#",
        ".......#rooy#yr#",
        ".......#drrrrrr#",
        "........#wyyy##.",
        ".........#rd#...",
        "..#######wr#....",
        ".#oryyrror##....",
        "#oyrddrrdd#####.",
        "#yrd######oryyo#",
        "#wrr##....##orr#",
        "#doyyrrooyyrrdd#",
        ".#dwwrrrdwwdd##.",
        "..###########...",
      ],
      { "#": "#1a1220", o: "#ff8633", r: "#b53e19", y: "#fff1b2", w: "#f6bb70", d: "#722125" },
    );
    if (clock % 2400 < 520) {
      box(x + 16, y + 3, 3, 1, ink);
      dot(x + 19, y + 2, ink);
      dot(x + 19, y + 4, ink);
    }
    if (frog.naturalWidth > 0)
      c.drawImage(frog, 0, 0, 16, 24, X(19) - 8, Y(7) - 30 + (clock % 2500 < 400 ? 1 : 0), 16, 24);
  }
  function cutter() {
    shadow(58, 141, 10, 2, 0.6);
    sprite(
      44,
      118,
      [
        ".........######.....",
        "........#uuaaau#....",
        ".......#uaarrrru#...",
        "...###.#aruuuuuu#...",
        "..#dmd#aru#######...",
        ".##dddar##yyy#yt#...",
        "#mmmdmar#tyyy#yt#...",
        "#dmmmm#r#tttttt#....",
        "#hbhbh#ur######.....",
        "#bmbmb#uuoaaru##....",
        "#hbhbh#raur#ruat#...",
        "#bmbm#rao#t#rr#t#...",
        "#hbhb#ra#tty#r##....",
        "#bmbm#rrr#####u#....",
        ".#####uarrrrrru#....",
        "......#aaarruur#....",
        "......#ruuurruu#....",
        ".......########.....",
        ".......#dmd##md#....",
        ".......#dmd##md#....",
        ".......#dmm##dmm#...",
        ".......#####.####...",
      ],
      {
        "#": ink,
        u: "#672937",
        a: "#d66334",
        o: "#f39446",
        r: "#98392c",
        t: "#ce8250",
        y: "#f7ce80",
        d: "#342531",
        m: "#6a4333",
        b: "#bb7940",
        h: "#efbd64",
      },
    );
    peat(45, 120, 7, true);
    box(44, 125, 7, 1, "#ffba57");
    box(45, 130, 5, 1, rope);
  }
  function base() {
    flat = mode === 0;
    night = mode === 2;
    [g, w, s, l, r] = Object.values(palettes[mode]).map((p) => p.split(" ").map((a) => "#" + a));
    c = layer.getContext("2d");
    c.imageSmoothingEnabled = false;
    ground();
    shoreline();
    for (const [x, y] of trees) {
      shadow(x, y, 24, 4, 0.43);
      if (flat) continue;
      for (const [u, v, a, b] of [
        [22, -4, 31, 9],
        [43, -13, 21, 8],
        [4, -18, 26, 9],
        [27, -22, 18, 7],
        [57, -4, 13, 6],
      ])
        shadow(x + u, y + v, a, b, 0.33);
    }
    shop();
    landing();
    log();
    for (let [i, j, type] of points) if (type === "rock") stone(X(i), Y(j), 11);
    for (const [x, y, n] of [
      [324, 57, 8],
      [337, 50, 7],
      [343, 57, 5],
      [378, 100, 8],
      [369, 94, 5],
      [344, 205, 8],
      [353, 211, 6],
      [371, 243, 9],
      [384, 234, 5],
    ])
      lily(x, y, n);
    stone(X(19), Y(7), 13);
    box(X(19) - 10, Y(7) + 2, 20, 1, w[4]);
    cutter();
    peatWorks();
    // Cache each crown as a single layer so overlapping leaves fade together.
    alders.length = 0;
    for (const [x, y, dir] of trees) {
      const sprite = document.createElement("canvas");
      sprite.width = 148;
      sprite.height = 92;
      c = sprite.getContext("2d");
      c.translate(74 - x, 81 - y);
      tree(x, y, dir);
      // Use opaque pixels for occlusion, so walking beside the tree doesn't dim it.
      const data = c.getImageData(0, 0, 148, 92).data;
      const covers = (px, py) => {
        const a = px - x + 74,
          b = py - y + 81;
        for (let row = Math.max(0, b - 20); row <= Math.min(91, b); row++)
          for (let col = Math.max(0, a - 5); col <= Math.min(147, a + 5); col++)
            if (data[(148 * row + col) * 4 + 3]) return true;
        return false;
      };
      alders.push({ sprite, x, y, covers });
    }
    c = view;
    c.imageSmoothingEnabled = false;
  }
  function ripples() {
    seed = 1132;
    for (let k = 0; k < 65; k++) {
      const y = roll(H),
        phase = (clock + roll(5400)) % 5400;
      const x = roll(W - 255) + 255 + Math.round(phase / 900);
      const width = Math.round((4 + roll(14)) * Math.sin((Math.PI * phase) / 5400));
      if (
        x < wetEdge[y] + 5 ||
        (x < 368 && y > 114 && y < 158) ||
        (Math.abs(x - X(19)) < 16 && Math.abs(y - Y(7)) < 13)
      )
        continue;
      box(x, y, width, 1, w[4]);
      if (width > 6) box(x + 4, y + 2, width - 4, 1, w[5]);
      if (flat && k % 4 === 0 && width > 6) box(x + 2, y - 2, width - 4, 1, w[5]);
    }
    // The planks answer a footfall. Keep this small and entirely on the water.
    const elapsed = clock - hero.last;
    if (motion && hero.j === 5 && hero.i >= 18 && elapsed >= 0 && elapsed < 880) {
      const x = X(hero.i),
        radius = 3 + Math.floor(elapsed / 60);
      const y = 158 + Math.floor(elapsed / 200);
      c.globalAlpha = 1 - elapsed / 880;
      for (const side of [-1, 1]) {
        box(x + side * radius - 1, y, 3, 1, w[5]);
        box(x + side * (radius - 2) - 1, y + 1, 3, 1, w[4]);
        box(x + side * (radius - 3) - 1, y - 1, 3, 1, w[4]);
      }
      box(x - Math.floor(radius / 3), y + 2, 1 + 2 * Math.floor(radius / 3), 1, w[5]);
      c.globalAlpha = 1;
    }
    for (const [x, y] of [
      [382, 40],
      [300, 95],
      [386, 188],
      [339, 259],
    ])
      reed(x, y, Math.round(Math.sin(clock / 880 + x)));
    if (night) {
      for (const [x, y] of [
        [376, 39],
        [295, 91],
        [385, 182],
        [340, 250],
      ]) {
        for (let i = 0; i < 3; i++) {
          const u = x + 3 * i,
            v = y - 6 - i * 2;
          box(u, v, 2, 2, "#aaffec");
          light(u, v, 8, 0.31, "0,181,165");
        }
      }
      for (let i = 0; i < 18; i++) {
        const x = 327 + Math.round(Math.sin(clock / 4900 + i * 0.2) * 37),
          y = 48 + (i % 6) + Math.floor(i / 6) * 72;
        c.globalAlpha = 0.11;
        box(x, y, 14 + ((i * 7) % 34), 1, w[5]);
        c.globalAlpha = 1;
      }
      for (let i = 0; i < 11; i++) {
        const x = Math.round(20 + ((i * 67) % 283) + 7 * Math.sin(clock / 1800 + i * 13)),
          y = Math.round(53 + ((i * 113) % 201) + 4 * Math.cos(clock / 960 + i));
        const p = 0.5 + 0.5 * Math.sin(clock / 650 + i * 2);
        if (p < 0.3) continue;
        dot(x, y, "#ffe687");
        light(x, y, 5, 0.48 * p, "221,196,56");
      }
    }
  }
  function paint() {
    c.drawImage(layer, 0, 0);
    ripples();
    shopState();
    wildlife();
    const x = X(hero.i),
      y = Y(hero.j);
    for (const { sprite, x: tx, y: ty, covers } of alders) {
      c.save();
      if (y <= ty + 9 && covers(x, y)) {
        c.globalAlpha = 0.3;
        c.drawImage(sprite, 0, 0, 148, 70, tx - 74, ty - 81, 148, 70);
        c.globalAlpha = 1;
        c.drawImage(sprite, 0, 70, 148, 22, tx - 74, ty - 11, 148, 22);
      } else c.drawImage(sprite, tx - 74, ty - 81);
      c.restore();
    }
    if (grid) {
      for (let j = 0; j < 11; j++)
        for (let i = 0; i < 25; i++) {
          c.strokeStyle = allowed(i, j) ? "#b4ffeb55" : "#ff976a99";
          c.strokeRect(i * 16 + 0.5, j * 24 + 0.5, 15, 23);
        }
      c.strokeStyle = "#fff6bd";
      c.strokeRect(hero.i * 16 + 0.5, hero.j * 24 + 0.5, 15, 23);
    }
    shadow(x + (flat ? 0 : 4), y, flat ? 6 : 9, 2, 0.65);
    const frame = motion && clock - hero.last < 180 ? 1 + (hero.step % 2) : 0;
    if (actor.naturalWidth > 0) {
      c.save();
      c.shadowColor = "#161824";
      for (const [u, v] of [
        [-1, 0],
        [0, -1],
        [1, 0],
        [0, 1],
      ]) {
        c.shadowOffsetX = u;
        c.shadowOffsetY = v;
        c.drawImage(actor, 16 * frame, 0, 16, 24, x - 8, y - 21, 16, 24);
      }
      c.restore();
    }
  }
  const plates = ["01-traditional.png", "02-relief.png", "03-dusk.png"];
  const notes = [
    "The traditional study keeps the silhouettes bold and the ground quiet. At this scale a dark latch matters more than a dozen lines of wood grain.",
    "The daytime direction. The dark cut of peat puts the path above the water. A break in the bank and a run of wooden steps lead the eye onto the pier.",
    "At dusk the last sun catches the alder crowns. The open workshop spills amber onto the path, and small lights gather at the reeds. The traveler and the snake keep their colors.",
  ];
  const status = (msg) => {
    $("status").textContent = msg;
  };
  const pressed = (element, value) => element.setAttribute("aria-pressed", String(value));
  let journey = [];
  function change(m, art = showArt) {
    mode = m;
    showArt = art;
    for (const b of document.querySelectorAll("[data-mode]")) pressed(b, +b.dataset.mode === mode);
    pressed($("play"), !art);
    pressed($("plate"), art);
    pressed($("grid"), grid);
    pressed($("motion"), motion);
    $("note").textContent = notes[mode];
    $("controls").hidden = screen.hidden = art;
    $("original").hidden = $("scene").hidden = !art;
    if (art) {
      journey = [];
      $("scene").src = $("original").href = plates[mode];
      status("Concept painting · art direction reference");
      $("hint").textContent = "1 / 2 / 3 to compare";
    } else {
      $("hint").textContent = matchMedia("(pointer: coarse)").matches
        ? "Tap to walk or inspect"
        : "Click to walk · Arrows to step · C to use";
      base();
      paint();
      describeCell(hero.i, hero.j);
    }
  }
  const labels = {
    rack: "Peat cakes drying above the wet ground.",
    chest: "Chest",
    door: "Workshop door",
    cutter: "Peat cutter with a basket of cut peat.",
    still: "Copper still above a small fire.",
    bench: "Worktop with a peat block and hand tools.",
    tree: "Bog alder. Walk behind its crown.",
    rock: "Stone with patches of lichen.",
    log: "Fallen log.",
    snake: "A banded snake on the path.",
    frog: "Reed frog on a stone.",
  };
  function inspect(i, j) {
    const f = feature(i, j);
    if (f === "door") {
      if (hero.i === i && hero.j === j) {
        status("Step out of the doorway to close it.");
        return;
      }
      door = !door;
      status(door ? "The door opens. Walk inside." : "The workshop door closes.");
    } else if (f === "chest") {
      if (opened.has(i)) opened.delete(i);
      else opened.add(i);
      status((i === 2 ? "The dark chest " : "The light chest ") + (opened.has(i) ? "opens." : "closes."));
    } else status(labels[f] || (!earth(i, j) ? "Mire water below the bank." : "Peat wall."));
    paint();
  }
  function step(i, j) {
    if (!inside(i, j)) return;
    if (!allowed(i, j)) {
      status(
        feature(i, j) === "door" || feature(i, j) === "chest"
          ? labels[feature(i, j)] + " · Press C to use."
          : labels[feature(i, j)] || (!earth(i, j) ? "Mire water below the bank." : "Peat wall."),
      );
      return;
    }
    hero.i = i;
    hero.j = j;
    hero.step++;
    hero.last = clock;
    describeCell(i, j);
    paint();
  }
  function describeCell(i, j) {
    if (i === 22 && j === 5) status("End of the timber pier.");
    else if (pier(i, j)) status("Timber pier · Water on both sides.");
    else if (i >= 2 && i <= 6 && j <= 2) status("Inside the peat cutter’s workshop.");
    else if (i === 4 && j === 4) status("C · " + (door ? "Close" : "Open") + " the workshop door.");
    else if ((i === 2 || i === 6) && j === 4)
      status("C · " + (opened.has(i) ? "Close" : "Open") + " the chest.");
    else if (alders.some((a) => Y(j) <= a.y + 9 && a.covers(X(i), Y(j)))) status("Beneath the alders.");
    else if (hero.i === 12 && hero.j === 5) status("Walk to the pier or try the workshop door.");
    else status("The peat bank · " + (grid ? "Cell " + i + ", " + j : "Select a nearby object to inspect it."));
  }
  function use() {
    const next = points.filter(([i, j]) => Math.abs(i - hero.i) + Math.abs(j - hero.j) === 1);
    const focus = next.find((p) => p[2] === "door" || p[2] === "chest") || next[0];
    if (focus) inspect(focus[0], focus[1]);
    else status("Walk next to the door, a chest, or another object.");
  }
  function walk(i, j) {
    journey = [];
    if (!inside(i, j)) return;
    if (!allowed(i, j) && Math.abs(i - hero.i) + Math.abs(j - hero.j) === 1) {
      inspect(i, j);
      return;
    }
    const target = allowed(i, j) ? 0 : 1,
      seen = new Set(),
      queue = [[hero.i, hero.j, []]];
    while (queue.length) {
      const [a, b, path] = queue.shift();
      if (Math.abs(a - i) + Math.abs(b - j) === target) {
        if (target) path.push([i, j, true]);
        journey = path;
        return;
      }
      for (const [u, v] of [
        [a + 1, b],
        [a - 1, b],
        [a, b + 1],
        [a, b - 1],
      ]) {
        const key = v * 25 + u;
        if (!allowed(u, v) || seen.has(key)) continue;
        seen.add(key);
        queue.push([u, v, [...path, [u, v]]]);
      }
    }
    status(!earth(i, j) ? "The water is below the bank. Try the pier." : "Try opening the workshop door.");
  }
  function reset() {
    journey = [];
    hero.i = 12;
    hero.j = 5;
    hero.step = 0;
    hero.last = -1000;
    door = true;
    opened.clear();
    clock = 0;
    change(mode, false);
  }
  for (const b of document.querySelectorAll("[data-mode]")) b.onclick = () => change(+b.dataset.mode);
  $("plate").onclick = () => change(mode, true);
  $("play").onclick = () => change(mode, false);
  $("grid").onclick = () => {
    grid = !grid;
    pressed($("grid"), grid);
    paint();
    status(grid ? "Pale cells are walkable. Rust edges mark blocked cells." : "Grid off.");
  };
  $("motion").onclick = () => {
    motion = !motion;
    pressed($("motion"), motion);
    paint();
  };
  $("reset").onclick = reset;
  screen.addEventListener("click", (e) => {
    const a = screen.getBoundingClientRect();
    walk(Math.floor(((e.clientX - a.left) * 25) / a.width), Math.floor(((e.clientY - a.top) * 11) / a.height));
  });
  window.addEventListener("keydown", (e) => {
    if (e.metaKey || e.ctrlKey || e.altKey) return;
    const k = e.key.toLowerCase();
    if (["1", "2", "3"].includes(k)) {
      change(+k - 1);
      return;
    }
    if (showArt) return;
    const dirs = {
      arrowright: [1, 0],
      d: [1, 0],
      arrowleft: [-1, 0],
      a: [-1, 0],
      w: [0, -1],
      arrowup: [0, -1],
      s: [0, 1],
      arrowdown: [0, 1],
    };
    if (Object.hasOwn(dirs, k)) {
      e.preventDefault();
      journey = [];
      const [a, b] = dirs[k];
      step(hero.i + a, hero.j + b);
    } else if (k === "c" && !e.repeat) {
      journey = [];
      use();
    } else if (k === "g" && !e.repeat) $("grid").click();
    else if (k === "r") reset();
  });
  actor.onload = frog.onload = () => {
    if (g) paint();
  };
  reset();
  let prev = performance.now(),
    lastWalk = 0;
  function loop(now) {
    if (now - prev >= 80 && !showArt && !document.hidden) {
      if (motion) clock += Math.min(160, now - prev);
      prev = now;
      if (journey.length && now - lastWalk >= 95) {
        lastWalk = now;
        const [i, j, look] = journey.shift();
        if (look) inspect(i, j);
        else step(i, j);
      } else if (motion) paint();
    }
    requestAnimationFrame(loop);
  }
  requestAnimationFrame(loop);
})();
