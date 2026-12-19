import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, readdirSync } from 'node:fs';

const art = new URL('../art/dog-motion/', import.meta.url);
const shipped = new URL('../unity/Assets/Resources/BAIby/DogMotion/catalog.json', import.meta.url);

test('the game ships the dog motion catalog unchanged', () => {
  assert.equal(readFileSync(shipped, 'utf8'), readFileSync(new URL('catalog.json', art), 'utf8'));
});

test('every dog motion sheet in the catalog is in the pack, 1360 by 1920', () => {
  const catalog = JSON.parse(readFileSync(shipped, 'utf8'));
  for (const entry of catalog.entries) {
    const png = readFileSync(new URL(entry.file, art));
    assert.deepEqual([png.readUInt32BE(16), png.readUInt32BE(20)], [1360, 1920], entry.file);
  }
});

test('every dog breed and coat the game draws has neat sheets for both ages', () => {
  const catalog = JSON.parse(readFileSync(shipped, 'utf8'));
  const ids = new Set(catalog.entries.map(e => `${e.id}|${e.stage}|${e.fur}`));
  const dogs = new URL('../unity/Assets/Resources/BAIby/PetArt/Dog/', import.meta.url);
  for (const breed of readdirSync(dogs).filter(n => !n.endsWith('.meta')))
    for (const coat of readdirSync(new URL(`${breed}/`, dogs)).filter(n => !n.endsWith('.meta') && n !== 'Wear'))
      for (const stage of ['Young', 'Grown'])
        assert.ok(ids.has(`${breed}/${coat}|${stage}|Neat`), `${breed}/${coat} ${stage}`);
});

test('the ball for fetch ships with the props, and the game fetches the pack from its catalog commit', () => {
  const ball = new URL('../unity/Assets/Resources/BAIby/CatMotion/Props/Ball.bytes', import.meta.url);
  assert.ok(existsSync(ball) && existsSync(new URL('Ball.bytes.meta', ball)));
  assert.equal(readFileSync(ball).subarray(1, 4).toString(), 'PNG');
  const walk = readFileSync(new URL('../unity/Assets/BAIby/Character/CatMotion/CatWalk.cs', import.meta.url), 'utf8');
  assert.match(walk, /BAIBy\/b50c4561dc74eea1eba12b1c1cb8828cb6e646ba\/art\/dog-motion\//);
});
