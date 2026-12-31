// Study additions to the original silhouette slate. Source here is grayscale only.
// Run shapes.mjs with argument 'wells' for a one-row study.
export default function wells(draw) {
draw(0,[0,3,4],(j,b,box)=>{
  // A shallow bowl in a fan of roots, a bitten-out leaf, a drooping
  // cluster, a split basin, a root spring and a bright geyser.
  const basin=(x,y,r,g)=>{
    for(let k=-r;k<=r;k++){
      const h=Math.round(g*Math.sqrt(1-k*k/r/r));
      box(1,x+k,y-h,1,2*h+1)
      if(h>1)box(2,x+k,y-h+2,1,h)
      if(h>4)box(Math.abs(k)<4?3:2,x+k,y+1,1,h-3)
    }
  }
  if(j===0){for(let i=-2;i<=2;i++)b(1,53+i*4,33,2,50+i*6,12,0);basin(54,30,13,8)}
  if(j===1){b(2,44,7,0,46,27,8,57,34,10,69,31,1);b(0,50,16,5,58,27,2)}
  if(j===2){basin(51,18,9,8);b(1,47,15,1,50,29,2,54,44,1);basin(59,32,7,5)}
  if(j===3){basin(47,29,9,6);basin(60,33,8,6);b(1,51,34,2,56,23,1,58,16,0);b(3,46,29,1,56,31,.1)}
  if(j===4){b(1,38,35,2,45,21,4,51,22,3,51,9,1,59,6,0);b(2,42,27,2,48,18,1,49,12,0);basin(55,31,14,9);b(1,63,34,3,68,22,2,73,21,0);b(3,48,26,1,55,24,0);b(3,60,33,.7,65,32,1)}
  if(j===5){basin(54,37,14,6);b(1,54,34,3,54,12,3,59,8,1);b(1,60,18,1,63,26,1)}
})
}
