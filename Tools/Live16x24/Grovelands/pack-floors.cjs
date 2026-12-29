// Archive only. These whole-surface studies compete with the traveler.
// Rows 0..63 are a cutout. Below it are two 80x80 detail studies.
// Coordinates here start at the upper left of the two locked concept sheets.
const {execFileSync} = require('node:child_process');
const source = 'ArtSource/Live16x24/Grovelands/';
const dest = source + 'FullSurfaceStudy/';
require('node:fs').mkdirSync(dest, {recursive: true});
// Stay inside the binding. The recess above the first yellow tie is backdrop.
const weave = '454x176+1096+655';
const plates = [
    ['spring', '852x282+14+5',    '623x623+1+1',     '857x282+12+597'],
    ['fen',    '884x282+888+5',   '623x623+630+1',   weave],
    ['shelf',  '852x282+14+298',  '623x623+1+630',   '382x173+216+387'],
    ['loam',   '876x282+892+298', '623x623+630+630', weave],
];

function crop(file, area, size = '80x80!', mask = false) {
    return ['(', source + file + '-floors.png', '-crop', area, '+repage',
        '-alpha', 'off', ...(mask ? ['-fuzz','10%','-transparent','#001f17'] : []),
        '-filter', 'Lanczos', '-resize', size,
        '-channel','RGB','-unsharp','0x0.7+0.9+0.012','+channel',
        '-channel','A','-threshold','50%','+channel',
        '-dither', 'None', '-colors', mask ? '48' : '32', ')'];
}

for (const [name, main, field, detail] of plates) {
    execFileSync('magick', [
        ...crop('six', main, '160x64!', true),
        '(', ...crop('full', field), ...crop('six', detail, '80x80!', name === 'spring'), '+append', ')',
        '-append','-strip','-depth','8','PNG32:' + dest + 'grove-floor-' + name + '.png'
    ]);
}

// A second growth for each bank. Quadrant order matches ArchwayArt.Bank.
const pairs = [];
for (let index = 0; index < plates.length; index += 2) {
    pairs.push('(', ...crop('reclaimed', plates[index][2], '80x72!'),
        ...crop('reclaimed', plates[index + 1][2], '80x72!'), '+append', ')');
}
execFileSync('magick', [...pairs, '-append','-strip','-depth','8',
    'PNG32:' + dest + 'grove-floor-reclaimed.png']);
