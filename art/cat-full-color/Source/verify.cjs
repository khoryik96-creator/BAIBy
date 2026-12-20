// Run from the cat-full-color directory after checking out its two sibling folders.
// Requires Node.js and unzip. No JavaScript dependencies.
const fs=require('node:fs'),crypto=require('node:crypto'),cp=require('node:child_process'),assert=require('node:assert/strict')
const daily='../cat-motion/',attacks='../cat-reactions/'
const load=p=>JSON.parse(fs.readFileSync(p))
const readZip=(p,name)=>cp.execFileSync('unzip',['-p',p,name],{maxBuffer:20e6})
const digest=b=>crypto.createHash('sha256').update(b).digest('hex')
const cat=load(daily+'catalog.json'),reactions=load(attacks+'catalog.json')
assert.equal(cat.version,9)
assert.equal(cat.fullColourSets,200)
const archive=new Map(),keys=new Set(),styles=new Set(),files=new Set(),sprites=new Set(),references=new Set()
let count=0,frames=0,totalBytes=0
for(let [name,file] of fs.readFileSync(attacks+'SHA256SUMS','utf8').trim().split('\n').map(s=>s.split(/  /))){
 const p=attacks+file
 assert.equal(digest(fs.readFileSync(p)),name,p)
 const o=JSON.parse(readZip(p,'manifest.json'))
 assert.equal(o.cellSize,176);assert.equal(o.fps,30)
 for(let v of o.entries){
   assert(!archive.has(v.key));archive.set(v.key,{file,entry:v})
 }
}
const all=[]
const check=(b,expect,w,h)=>{
 assert.equal(digest(b),expect)
 assert(!sprites.has(expect));sprites.add(expect)
 assert.equal(b.readUInt32BE(16),w);assert.equal(b.readUInt32BE(20),h)
 assert.equal(b[25],6);totalBytes+=b.length
}
for(const e of cat.entries){
 const key=[e.id,e.fur,e.stage].join('/')
 assert(!keys.has(key),key);keys.add(key);styles.add(e.id)
 const {file,entry}=archive.get(key)
 assert.deepEqual(entry,reactions.entries.find(v=>v.key===key))
 for(let [attr,sha,w,h] of [['file','sha256',6,8],['actionFile','actionSha256',3,3],['stepFile','stepSha256',6,6],['momentFile','momentSha256',4,4]]){
   check(fs.readFileSync(daily+e[attr]),e[sha],340*w,240*h)
   assert(!files.has(e[attr]));files.add(e[attr])
 }
 for(let k of ['seated','sleep']){
   const b=fs.readFileSync(daily+e[k+'File'])
   assert.equal(digest(b),e[k+'Sha256'])
   if(k==='seated')assert(b.equals(readZip(attacks+file,entry.portrait)))
   references.add(e[k+'Sha256'])
 }
 assert.equal(entry.sheets.length,4)
 for(let s of entry.sheets){
   assert.equal(s.rows*s.cols,s.frames);assert(s.margin>0)
   check(readZip(attacks+file,s.file),s.sha256,s.cols*176,s.rows*176)
   frames+=s.frames;count++
 }
 all.push({key,archive:'cat-reactions/'+file,motion:['file','stepFile','actionFile','momentFile'].map(k=>'cat-motion/'+e[k]),reactions:entry.sheets.map(s=>s.file)})
}
assert.equal(archive.size,200);assert.equal(keys.size,200);assert.equal(styles.size,44)
assert.equal(reactions.entries.length,200);assert.equal(files.size,800);assert.equal(references.size,400)
assert.equal(frames,66000);assert.equal(count,800);assert.equal(sprites.size,1600)
const result={sets:keys.size,designs:styles.size,uniqueStills:references.size,rgbaAtlases:sprites.size,unpackedPngBytes:totalBytes,dailyAtlases:files.size,dailyCells:101*keys.size,reactionAtlases:count,reactionCells:frames,occupiedCells:frames+101*keys.size,matchingPortraits:keys.size,deviceTested:false}
if(process.argv.includes('--write')){
 fs.writeFileSync('validation.json',JSON.stringify(result,null,2)+'\n')
 fs.writeFileSync('index.json',JSON.stringify({relativeTo:'art',insideArchive:'reactions',entries:all},null,2)+'\n')
}else{
 assert.deepEqual(result,load('validation.json'));assert.deepEqual(all,load('index.json').entries)
}
console.log(result)
