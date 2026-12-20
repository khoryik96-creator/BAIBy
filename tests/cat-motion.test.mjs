import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';

const art = new URL('../art/cat-motion/', import.meta.url);
const shipped = new URL('../unity/Assets/Resources/BAIby/CatMotion/catalog.json', import.meta.url);

test('the game ships the cat motion catalog unchanged', () => {
  assert.equal(readFileSync(shipped, 'utf8'), readFileSync(new URL('catalog.json', art), 'utf8'));
});

test('every cat motion sheet in the catalog is in the collection', () => {
  const catalog = JSON.parse(readFileSync(shipped, 'utf8'));
  const missing = [];
  for (const entry of catalog.entries)
    for (const file of [entry.file, entry.actionFile, entry.momentFile, entry.stepFile])
      if (file && !existsSync(new URL(file, art))) missing.push(file);
  assert.deepEqual(missing, []);
});

test('every breed cat has neat motion sheets for both stages', () => {
  const catalog = JSON.parse(readFileSync(shipped, 'utf8'));
  const ids = new Set(catalog.entries.map(e => `${e.id}|${e.stage}|${e.fur}`));
  const breeds = ['DomesticShorthair', 'Tabby', 'Tuxedo', 'Siamese', 'Calico', 'Ragdoll', 'MaineCoon', 'Bengal',
    'BritishShorthair', 'RussianBlue', 'Sphynx'];
  for (const breed of breeds)
    assert.ok([...ids].some(id => id.startsWith(breed + '/') && id.endsWith('|Young|Neat')) &&
      [...ids].some(id => id.startsWith(breed + '/') && id.endsWith('|Grown|Neat')), breed);
});

test('every street cat has motion sheets with moments for both stages', () => {
  const catalog = JSON.parse(readFileSync(shipped, 'utf8'));
  for (const name of ['Oyen', 'OyenLean', 'Biskut', 'Susu', 'Bara'])
    for (const stage of ['Young', 'Grown'])
      assert.ok(catalog.entries.some(e => e.id === `Street/${name}` && e.stage === stage && e.fur === 'Neat' && e.momentFile),
        `${name} ${stage}`);
});

test('the props the cat moments, the yarn play and the angry swat use ship in Resources', () => {
  for (const name of ['Mouse', 'Quilt', 'Open', 'Folded', 'Yarn', 'Swat']) {
    const file = new URL(`../unity/Assets/Resources/BAIby/CatMotion/Props/${name}.bytes`, import.meta.url);
    assert.ok(existsSync(file) && existsSync(new URL(`${name}.bytes.meta`, file)), name);
    assert.equal(readFileSync(file).subarray(1, 4).toString(), 'PNG', name);
    if (name === 'Swat') {
      // The swat paw is read at 192 by 192 RGBA (PetVisuals.PreparePaw).
      const png = readFileSync(file);
      assert.deepEqual([png.readUInt32BE(16), png.readUInt32BE(20), png[25]], [192, 192, 6]);
    }
  }
});

test('every cat walk has its in-between steps sheet (32 cells, six by six at 340 by 240)', () => {
  const catalog = JSON.parse(readFileSync(shipped, 'utf8'));
  const art = new URL('../art/cat-motion/', import.meta.url);
  for (const entry of catalog.entries) {
    assert.ok(entry.stepFile, entry.id);
    const png = readFileSync(new URL(entry.stepFile, art));
    assert.deepEqual([png.readUInt32BE(16), png.readUInt32BE(20)], [2040, 1440], entry.stepFile);
  }
});

test('the game fetches the motion art from the commit its catalog came from', () => {
  const walk = readFileSync(new URL('../unity/Assets/BAIby/Character/CatMotion/CatWalk.cs', import.meta.url), 'utf8');
  const pinned = walk.match(/BAIBy\/([0-9a-f]{40})\/art\/cat-motion\//);
  assert.ok(pinned, 'RemoteBase names a commit');
  assert.equal(pinned[1], '99bc352eabd7166195d8640cc0edca9c725c4223');
});
