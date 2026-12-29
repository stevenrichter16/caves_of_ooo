// Build the point-sampled material strips used by ArchwayArt.LivingBanks.
// Run from the checkout with Node and ImageMagick 7. The reference is fixed so
// exporting this sheet again never needs a model or network access.
const {execFileSync} = require('node:child_process');
const source = 'ArtSource/Live16x24/Grovelands/six-banks.png';
const output = 'Assets/Resources/Sprites/Live16x24/UpperPlatforms/living-banks.png';

// One large structure, a smaller return and two turf samples per formation.
// Keep the bright mushrooms, the water and the painted stairs off walkable cells.
const cuts = [
    ['569x127+75+187', '240x124+73+815', '353x61+300+92', '332x61+283+118'],
    ['566x124+846+184','249x120+1131+188','330x60+1050+89','320x61+1031+127'],
    ['585x128+59+504','237x120+404+510','320x61+314+407','328x61+312+463'],
    ['567x121+843+510','240x116+874+828','337x61+1066+407','333x61+1050+460']
];
const args = [];
for (const row of cuts) {
    args.push('(');
    for (let j = 0; j < 4; ++j) {
        if (!(j % 2)) args.push('(');
        const size = ['112x24!', '48x24!', '80x12!', '80x12!'][j];
        args.push('(', source, '-crop', row[j], '+repage', '-alpha', 'off', '-filter', 'Lanczos',
            '-resize', size, '-unsharp', j < 2 ? '0x0.7+1.05+0.015' : '0x0.6+0.6+0.025',
            '-dither', 'None', '-colors', j < 2 ? '32' : '8', ')');
        if (j % 2) args.push('+append', ')');
    }
    args.push('-append', ')');
}
execFileSync('magick', [...args, '-append', '-strip', '-depth', '8', 'PNG24:' + output]);
