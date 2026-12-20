// Run with node Check.mjs from any directory. No third-party dependencies.
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
const read = file => readFileSync(new URL(file,import.meta.url));
const {entries,frames,width,height,columns,rows} = JSON.parse(read('catalog.json'));
assert.deepEqual([columns,rows,width,height,frames.length],[4,8,340,240,32]);
assert.equal(new Set(frames).size,32);
const ids = new Set(entries.map(e=>e.id));
assert.equal(ids.size,36);
assert.equal(new Set([...ids].map(id=>id.split('/')[0])).size,12);
assert.equal(entries.length,216);
assert.equal(new Set(entries.map(e=>e.sha256)).size,216);
for(const id of ids) for(const stage of ['Young','Grown']) for(const fur of ['Neat','Fluffy','Overgrown']){
    const e=entries.find(v=>v.id===id && v.stage===stage && v.fur===fur);
    assert.ok(e,[id,stage,fur].join(' '));
    assert.equal(e.file,'Sheets/'+id+'/'+stage+'_'+fur+'.png');
    const png=read(e.file);
    assert.equal(png.readUInt32BE(0),0x89504e47);
    assert.equal(png.readUInt32BE(16),columns*width,e.file);
    assert.equal(png.readUInt32BE(20),rows*height,e.file);
    assert.equal(createHash('sha256').update(png).digest('hex'),e.sha256,e.file);
    assert.ok(e.sleepEdge>170 && e.sleepEdge<340 && e.sniffEdge>170 && e.sniffEdge<340,e.file);
}
for(const prop of ['Ball','Open','Folded','Bassinet'])assert.ok(read('Props/'+prop+'.png').length>0);
console.log('Verified dog motion sheets, identifiers, anchors, checksums and props.');
const stillPaths=new Set();
for(const e of entries)for(const name of ['awake','sleep']){
    const path=e[name+'File'];
    assert.equal(path,'Room/'+e.id+'/'+e.stage+'_'+e.fur+'_'+name+'.png');
    const png=read(path);
    assert.deepEqual([png.readUInt32BE(16),png.readUInt32BE(20)],[width,height],path);
    assert.equal(createHash('sha256').update(png).digest('hex'),e[name+'Sha256'],path);
    stillPaths.add(path);
}
assert.equal(stillPaths.size,432);
console.log('Verified all 432 matching room stills.');
