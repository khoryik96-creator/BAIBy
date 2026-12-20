// Run from the HD directory using Node and sharp. Optionally pass the sibling 1x directory.
const fs=require('fs'),sharp=require('sharp'),crypto=require('crypto'),assert=require('node:assert/strict'),path=require('path')
sharp.cache(false);sharp.concurrency(1)
const cat=fs.existsSync('Moments.html'),sd=process.argv[2],meta=require('./catalog.json')
const keys=cat?['stridePx','pawX','pawY','landingX','cheekX','curlEdge']:['sniffEdge','sleepEdge']
const hash=b=>crypto.createHash('sha256').update(b).digest('hex')
const read=(f,h)=>{const b=fs.readFileSync(f);assert.equal(hash(b),h,f);return b}
const rgba=async(b,w,h)=>{const z=await sharp(b).ensureAlpha().raw().toBuffer({resolveWithObject:true});assert.equal(z.info.width,w);assert.equal(z.info.height,h);assert.equal(z.info.channels,4);return z.data}
const spec=cat?{Sheets:[44,6,8],Steps:[32,6,6],Actions:[9,3,3],Moments:[16,4,4]}:{Sheets:[32,4,8]}
async function check(){
assert.deepEqual([meta.scale,meta.frameWidth,meta.frameHeight,meta.floorFromBottom],[2,680,480,54])
assert(meta.entries.length && meta.format==='trimmed-parts-v1' && meta.padding===2)
const selected=process.argv[3]?JSON.parse(fs.readFileSync(process.argv[3])):meta.entries
const ids=new Set(selected.map(e=>[e.id,e.stage,e.fur].join('/')))
assert.equal(new Set(meta.entries.map(e=>[e.id,e.stage,e.fur].join('/'))).size,meta.entries.length)
const old=sd&&JSON.parse(fs.readFileSync(path.join(sd,'catalog.json')))
const results=[]
let total=0
for(const prop of meta.props){
 const b=read(prop.file,prop.sha256)
 await rgba(b,prop.width,prop.height)
 if(sd){if(!fs.existsSync(path.join(sd,prop.file)))continue;const ref=await sharp(path.join(sd,prop.file)).metadata();assert.equal(prop.width,2*ref.width);assert.equal(prop.height,2*ref.height)}
}
for(const e of meta.entries){
 const id=e.id+'/'+e.stage+'/'+e.fur
 if(!ids.has(id))continue
 if(old){
 let ref=old.entries.find(a=>a.id===e.id&&a.stage===e.stage&&a.fur===e.fur)
 if(!ref){let p=path.join(sd,'catalog.'+e.id.replace('/','.')+'.json');if(fs.existsSync(p))ref=JSON.parse(fs.readFileSync(p)).entries.find(a=>a.id===e.id&&a.stage===e.stage&&a.fur===e.fur)}
 assert(ref,id);for(let k of keys)assert.equal(e[k],ref[k])
 }
 let bytes=0,frames={},pages=[],coverage={},maxShift=0,minOverlap=1,peak=0,maxRGB=0
 for(let [j,p] of e.pages.entries()){
 let {width:w,height:h}=p
 assert(w<=2048&&h<=2048)
 let data=await rgba(read(p.file,p.sha256),w,h),map=JSON.parse(read(p.map,p.mapSha256))
 assert.deepEqual([map.page,map.file,map.width,map.height],[j,p.file,w,h])
 bytes+=w*h*4
 let mask=Buffer.alloc(w*h)
 for(let f of map.frames){
 const {x,y,w:rw,h:rh,offsetX:u,offsetY:v,atlas,frame}=f
 assert([x,y,rw,rh,u,v,frame].every(Number.isInteger)&&rw>0&&rh>0)
 assert(e.atlasPages[atlas].includes(j)&&frame>=0&&frame<spec[atlas][0])
 assert(x>=2&&y>=2&&x+rw+2<=w&&y+rh+2<=h&&u>=0&&v>=0&&u+rw<=680&&v+rh<=480)
 for(let dy=-2;dy<rh+2;dy++){
 let i=(y+dy)*w+x-2
 for(let dx=-2;dx<rw+2;dx++,i++){
 if(mask[i]++)throw Error('Overlapping rectangles')
 if((dx<0||dx>=rw||dy<0||dy>=rh)&&data[i*4+3])throw Error('Padding')
 }}
 ;((frames[atlas]??=[])[frame]??=[]).push({...f,j})
 }
 pages.push(data)
 }
 assert.equal(bytes,e.decodedBytes);assert(bytes<=(cat?48:16)*1048576)
 for(let [atlas,[count,cols,rows]]of Object.entries(spec)){
 let src=e.source[atlas],data=sd&&await rgba(read(path.join(sd,src.file),src.sha256),cols*340,rows*240)
 let field=atlas==='Sheets'?'file':({Actions:'actionFile',Moments:'momentFile',Steps:'stepFile'})[atlas]
 assert.equal(e[field],e.pages[e.atlasPages[atlas][0]].file)
 assert.equal(e[field==='file'?'sha256':field.replace('File','Sha256')],e.pages[e.atlasPages[atlas][0]].sha256)
 assert.equal(frames[atlas].length,count)
 for(let n=0;n<count;n++){
 let dest=Buffer.alloc(680*480*4)
 let pieces=frames[atlas][n];peak=Math.max(peak,pieces.length)
 for(let {x,y,w,h,offsetX,offsetY,j} of pieces){
 for(let dy=0;dy<h;dy++){
 let k=((y+dy)*e.pages[j].width+x)*4
 pages[j].copy(dest,((offsetY+dy)*680+offsetX)*4,k,k+w*4)
 }}
 assert.equal(hash(dest),e.frameRgbaSha256[atlas][n],id+atlas+n)
 if(atlas==='Sheets'){
 const key=cat?(n===34?'seated':n===37?'sleep':''):(n===20?'awake':n===13?'sleep':'')
 if(key)assert(dest.equals(await rgba(read(e[key+'File'],e[key+'Sha256']),680,480)))
 }
 if(data){
 let count=0,error=0,box=cat&&((atlas==="Sheets"&&n<=32)||atlas==="Steps")&&e.bellyBounds1x
 let is=0,un=0,s=0,x1=0,y1=0,t=0,x2=0,y2=0
 for(let y=0;y<240;y++)for(let x=0;x<340;x++){
 let k=4*(y*1360+x*2)+3,a=data[4*((Math.floor(n/cols)*240+y)*340*cols+n%cols*340+x)+3],b=(dest[k]+dest[k+4]+dest[k+2720]+dest[k+2724])/4
 if(!a&&!b)continue
 if(box&&x>=box[0]&&x<box[2]&&y>=box[1]&&y<box[3])continue
 if(a>=200&&b>=200){
 const l=4*((Math.floor(n/cols)*240+y)*340*cols+n%cols*340+x)
 for(let h=0;h<3;h++){let m=k-3+h;error+=Math.abs(data[l+h]-(dest[m]+dest[m+4]+dest[m+2720]+dest[m+2724])*.25)}
 count+=3
 }
 is+=Math.min(a,b);un+=Math.max(a,b);s+=a;x1+=a*x;y1+=a*y;t+=b;x2+=b*x;y2+=b*y
 }
 let dist=Math.hypot(x1/s-x2/t,y1/s-y2/t)
 minOverlap=Math.min(minOverlap,is/un);maxShift=Math.max(maxShift,dist)
 maxRGB=Math.max(maxRGB,error/count);assert(is/un>=.99&&error/count<6,id+atlas+n+' '+dist+' '+is/un+' '+error/count)
 }
 total++
 }}
 results.push({id,pages:e.pages.length,MiB:+(bytes/1048576).toFixed(4),peakParts:peak,...(sd?{maxCentroidShift1xPx:+maxShift.toFixed(4),minAlphaIoU:+minOverlap.toFixed(6),maxMeanRGB:+maxRGB.toFixed(4)}:{})})
}
assert.equal(new Set(results.map(t=>t.id)).size,ids.size)
console.log(JSON.stringify({total,results},null,2))
}
check().catch(e=>{console.error(e);process.exitCode=1})
