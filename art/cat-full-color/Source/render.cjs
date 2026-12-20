// Run in the output directory. Inputs are the motion v8 folder and the reactions source ZIP extracted.
const fs=require('fs'),path=require('path'),sharp=require('sharp'),cp=require('child_process'),crypto=require('crypto'),assert=require('assert/strict')
sharp.cache(false);sharp.concurrency(1)
const [src,source,...numbers]=process.argv.slice(2)
const read=(dir,file)=>fs.readFileSync(path.join(dir,file))
const write=(file,b)=>{fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,b)}
const hash=b=>crypto.createHash('sha256').update(b).digest('hex')
const ref=JSON.parse(read(source,'roster.json')),cat=JSON.parse(read(src,'catalog.json'))
const coats=read(source,'coats').toString().trim().split('\n').map(line=>line.split(' '))
const override={1:['f5a447','763214'],4:['e6c293','ac8062'],12:['e5e1e6','d8c8bf'],13:['af6145','522a24'],14:['e57532','94401e'],26:['f7d4b9','63352a']}
const groups=[['file','sha256',6,8,44,0],['stepFile','stepSha256',6,6,32,69],['actionFile','actionSha256',3,3,9,44],['momentFile','momentSha256',4,4,16,53]]
const raw=b=>sharp(b).ensureAlpha().raw().toBuffer()
const encode=(data,width,height)=>sharp(data,{raw:{width,height,channels:4}}).png({palette:false,compressionLevel:6,adaptiveFiltering:false}).toBuffer()
const get=(b,n)=>sharp(b).extract({left:n%6*340,top:Math.floor(n/6)*240,width:340,height:240}).ensureAlpha().raw().toBuffer()
async function build(n){
 const {id,key,young}=ref[n]
 const e=cat.entries.find(e=>[e.id,e.fur,e.stage].join('/')===key)
 assert(e,key)
 const [base,mark]=override[id]||coats[id]
 const still=read(src,e.seatedFile)
 assert.equal(hash(still),e.seatedSha256)
 assert.equal(hash(still),hash(read(source,'Portraits/'+key+'.png')),key)
 let changed=0,bytes=0,poses=0
 for(let [file,sha,cols,rows,count,offset] of groups){
  const b=read(src,e[file]);assert.equal(hash(b),e[sha])
  const w=cols*340,h=rows*240,rgba=await raw(b)
  assert.equal(rgba.length,w*h*4)
  const proc=cp.spawnSync(path.join(__dirname,'light'),[cols,rows,count,offset,id,+young,base,mark],{input:rgba,maxBuffer:32e6})
  if(proc.status!==0)throw Error(e[file]+' '+proc.error+' '+proc.stderr)
  let out=proc.stdout
  assert.equal(out.length,rgba.length)
  const delta=new Uint32Array(cols*rows),area=new Uint32Array(cols*rows)
  for(let y=0;y<h;y++)for(let x=0,x0=y*w*4;x<w;x++,x0+=4){
   if(out[x0+3]!==rgba[x0+3])throw Error('alpha '+e[file])
   if(out[x0+3]===0)continue
   let k=((y/240)|0)*cols+((x/340)|0)
   area[k]++
   if(out[x0]!==rgba[x0]||out[x0+1]!==rgba[x0+1]||out[x0+2]!==rgba[x0+2])delta[k]++
  }
  for(let i=0;i<count;i++){
   assert(area[i]>500,e[file]+': blank '+i)
   if(i+offset===34)assert.equal(delta[i],0)
   else{assert(delta[i]>200,e[file]+': frozen '+i);changed++}
   poses++
  }
  const png=await encode(out,w,h)
  assert.equal(png[25],6)
  assert(out.equals(await raw(png)),e[file])
  if(offset===0){
    assert((await get(png,34)).equals(await raw(still)),key+' seat')
    const sleep=await encode(await get(png,37),340,240)
    e.sleepSha256=hash(sleep);write(e.sleepFile,sleep)
  }
  e[sha]=hash(png);write(e[file],png);bytes+=png.length
 }
 assert.equal(poses,101);assert.equal(changed,100)
 write('checks/'+n+'.json',JSON.stringify(e))
 console.log('OK',n,key,bytes)
}
;(async()=>{for(let n of numbers){try{await build(+n)}catch(err){console.error('ERROR',n,err);process.exitCode=1}}})()
