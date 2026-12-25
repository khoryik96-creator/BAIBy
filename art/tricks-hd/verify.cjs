const fs=require('fs'),sharp=require('sharp'),assert=require('node:assert/strict'),crypto=require('crypto'),read=f=>fs.readFileSync(f),hash=b=>crypto.createHash('sha256').update(b).digest('hex')
;(async()=>{
let c=JSON.parse(read("catalog.json"))
assert.equal(c.format,'trimmed-parts-v1')
assert.deepEqual([c.scale,c.frameWidth,c.frameHeight,c.padding,c.floorFromBottom,c.entries.length>=1],[2,680,480,2,54,true])
let ids=new Set()
for(let e of c.entries){
let n=e.species==='Dog',s=n?'dog':'cat',id=[s,e.id,e.stage,e.fur].join('/')
assert(!ids.has(id));ids.add(id)
if(process.argv.length>2&&!process.argv.slice(2).includes(id))continue
let base=n?'Dog/'+e.id+'/'+e.stage+'_'+e.fur:'Cat/'+e.id+'/'+e.fur+'/'+e.stage
let seen=new Set(),used=new Set(),size=0
assert(e.pages.length>0&&e.pages.length<=2)
for(let [i,p] of e.pages.entries()){
 assert.equal(p.file,base+'.p'+i+'.png');assert.equal(p.map,base+'.p'+i+'.json')
 const png=read(p.file),map=read(p.map)
 assert.equal(hash(png),p.sha256);assert.equal(hash(map),p.mapSha256)
 let {data,info}=await sharp(png).raw().toBuffer({resolveWithObject:true}),m=JSON.parse(map),{width:w,height:h}=info
 assert.deepEqual([w,h,m.file,m.width,m.height,m.page,info.channels],[p.width,p.height,p.file,w,h,i,4]);assert(w<=2048&&h<=2048)
 let marked=Buffer.alloc(w*h);size+=w*h*4
 for(let {frame:f,atlas,part,x,y,w:tw,h:th,offsetX:l,offsetY:t} of m.frames){
 assert.equal(part,0);assert.equal(atlas,'Tricks');assert(!seen.has(f));seen.add(f)
 assert(x>=2&&y>=2&&x+tw+2<=w&&y+th+2<=h&&l>=0&&l+tw<=680&&t>=0&&t+th<=480&&(f===0||Math.abs(t+th-426)<=3))
 let b=Buffer.alloc(680*480*4)
 for(let j=-2;j<th+2;j++){
 for(let k=-2;k<tw+2;k++){
 let q=(j+y)*w+x+k
 if(marked[q]++)throw Error('overlap')
 if((k<0||k>=tw||j<0||j>=th)&&data[q*4+3])throw Error('padding')
 }
 if(j>=0&&j<th){let src=4*((j+y)*w+x);data.copy(b,((t+j)*680+l)*4,src,src+4*tw)}
 }
 assert.equal(hash(b),e.frameRgbaSha256.Tricks[f])
 if(!f){assert.equal(hash(b),e.seatedRgbaSha256);let j=680*480-1;while(j>=0&&b[4*j+3]<=100)j--;assert(Math.abs(Math.floor(j/680)-425)<=3)}
 }
}
assert.equal(size,e.decodedBytes)
assert.equal(seen.size,e.frameCount);assert.equal(new Set(e.frameRgbaSha256.Tricks).size,seen.size)
assert.deepEqual(Object.keys(e.tricks),['PlayDead','Spin','HighFive','Wave',n?'Dance':'SitPretty','Peekaboo'].map(a=>e.species+a))
for(let [name,tr]of Object.entries(e.tricks)){
let frames=new Set(),time=0
for(let [f,d]of tr){assert(seen.has(f)&&d>0);frames.add(f);used.add(f);time+=d}
assert.equal(tr[0][0],0);assert.equal(tr.at(-1)[0],0)
assert(frames.size>=6&&frames.size<=10&&time>=2&&time<=4)

}
assert.deepEqual(used,seen)
console.log(id,seen.size,'verified')
}
})()
