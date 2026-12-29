// Run with Node and ImageMagick 7 from the repository root.
// Pack one whole silhouette per cell. Keep sheet gutters out of small
// features such as the grub's antenna and the rays of the effigy's halo.
const {execFileSync}=require('node:child_process');
const path='ArtSource/Live16x24/RaisedPlatforms/Pastoral/Forms/';
const output='Assets/Resources/Sprites/Live16x24/raised-platforms-forms.png';
const sheets=[
  ['garden', [17,0,749,506], [775,1,1517,500], [3,508,760,1010], [768,570,1535,998]],
  ['relics', [16,3,755,457], [782,6,1518,456], [16,457,750,1017], [820,443,1442,1022]],
  ['waters', [6,9,764,556], [775,9,1530,556], [6,653,764,961], [773,663,1530,943]],
  ['crossings', [14,4,614,553], [674,55,1209,524], [12,607,619,1207], [818,536,1063,1242]]
];
const args=[];
for (const [file,...boxes] of sheets) {
  args.push('(');
  for (const [x,y,end,bottom] of boxes) {
    args.push('(',path+file+'.png','-crop',(end-x)+'x'+(bottom-y)+'+'+x+'+'+y,
      '+repage','-filter','Box','-resize','512x384!',')');
  }
  args.push('+append',')');
}
execFileSync('magick',[...args,'-append','-depth','8','-strip','PNG32:'+output]);

