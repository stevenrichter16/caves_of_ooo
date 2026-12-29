const cp=require('node:child_process');
const c=cp.spawn('/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',['--headless','--disable-background-networking','--no-first-run','--no-default-browser-check','--user-data-dir='+__dirname+'/gallery-check','--disable-extensions','--disable-sync','--disable-gpu','--remote-debugging-pipe','about:blank'],{stdio:['ignore','ignore','ignore','pipe','pipe']})
let remaining='',cnt=0, cb={};
c.stdio[4].setEncoding('utf8').on('data',buf=>{
 const list=(remaining+buf).split('\0');remaining=list.pop()
 for(const item of list){const {id,result,error}=JSON.parse(item);if(id&&cb[id])cb[id](error||result)}
})
const call=(method,params={},sessionId)=>new Promise(resolve=>{cb[++cnt]=resolve;c.stdio[3].write(JSON.stringify({id:cnt,method,params,sessionId})+'\0')})
const timer=setTimeout(()=>{console.log("timeout");c.kill()},10500)
async function verify(){
 const {targetId}=await call("Target.createTarget",{url:"about:blank"})
 const {sessionId}=await call("Target.attachToTarget",{targetId,flatten:true})
 const query=async expression=>{const r=await call('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true},sessionId);return r.exceptionDetails?.text||r.result.value}
 await call('Page.navigate',{url:'file://'+__dirname+'/verify-comparison.html'},sessionId)
 for(let i=0;i<25;i++){await new Promise(r=>setTimeout(r,100));const t=await query('document.body.innerText.slice(0,120)');if(t&&t.match(/PASSED|FAILED/)){console.log(t);break}if(i===24)console.log(t)}
 await call('Page.navigate',{url:'file://'+__dirname+'/Peat-Works.html'},sessionId)
 for(const [width,height] of [[1440,900],[390,844]]){
 await call('Emulation.setDeviceMetricsOverride',{width,height,deviceScaleFactor:1,mobile:false},sessionId)
 await new Promise(r=>setTimeout(r,250))
 console.log(await query('[document.documentElement.scrollWidth,innerWidth,document.querySelectorAll("button").length,later.naturalWidth,earlier.naturalWidth,document.getElementById("seam").hidden,Math.round(view.getBoundingClientRect().width)]'))
 }
}
verify().catch(console.log).finally(async()=>{clearTimeout(timer);await call('Browser.close')})
