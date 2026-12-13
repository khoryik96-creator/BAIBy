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
    for (const file of [entry.file, entry.actionFile, entry.momentFile])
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
