import { readdirSync, readFileSync, existsSync, statSync } from 'node:fs';
import test from 'node:test';
import assert from 'node:assert/strict';

const resources = new URL('../unity/Assets/Resources/', import.meta.url);
const trips = new URL('BAIby/Trips/', resources);
const stickers = new URL('BAIby/UI/Stickers/', resources);

function enumMembers(file, name) {
  const text = readFileSync(new URL(`../unity/Assets/BAIby/Simulation/Pets/${file}`, import.meta.url), 'utf8');
  return text.match(new RegExp(`enum ${name}\\s*\\{([^}]*)\\}`))[1].replace(/\/\/.*$/gm, '').split(',')
    .map(entry => entry.split('=')[0].trim()).filter(member => member && member !== 'None');
}

// A JPEG's width and height, from its frame header.
function jpegSize(bytes) {
  for (let at = 2; at < bytes.length;) {
    const marker = bytes[at + 1];
    if (marker >= 0xc0 && marker <= 0xc3) return { height: bytes.readUInt16BE(at + 5), width: bytes.readUInt16BE(at + 7) };
    at += 2 + bytes.readUInt16BE(at + 2);
  }
  return null;
}

test('every place of the pet trips has its scene and its things', () => {
  for (const name of [...enumMembers('PetTrips.cs', 'TripPlace'), 'MountainNight']) {
    const scene = readFileSync(new URL(`${name}.bytes`, trips));
    assert.ok(scene[0] === 0xff && scene[1] === 0xd8, `${name} is a packed JPEG`);
    assert.deepEqual(jpegSize(scene), { height: 840, width: 1200 }, `${name} has a postcard's shape`);
  }
  for (const name of enumMembers('PetTrips.cs', 'TripPlace'))
    assert.equal(readFileSync(new URL(`${name}Things.bytes`, trips)).toString('latin1', 1, 4), 'PNG', `${name}'s things are a packed PNG`);
  // The map shows a place as a round picture, or in the mist; the passport as a stamp. A toy leads down its own road.
  for (const name of enumMembers('PetTrips.cs', 'TripPlace')) {
    assert.deepEqual(jpegSize(readFileSync(new URL(`Spot${name}.bytes`, trips))), { height: 240, width: 240 }, `${name} is on the map`);
    assert.deepEqual(jpegSize(readFileSync(new URL(`Mist${name}.bytes`, trips))), { height: 84, width: 120 }, `${name} can be seen in the mist`);
    assert.ok(existsSync(new URL(`Trips/Stamp${name}.png`, stickers)), `${name} has a stamp`);
  }
  for (const name of enumMembers('PetTrips.cs', 'TripToy')) {
    assert.deepEqual(jpegSize(readFileSync(new URL(`Far${name}.bytes`, trips))), { height: 680, width: 1560 }, `the ${name} has a road`);
    assert.equal(readFileSync(new URL(`Near${name}.bytes`, trips)).toString('latin1', 1, 4), 'PNG', `the ${name} has a road`);
  }
  for (const name of ['Map', 'Clouds', 'BagBack', 'BagFront', 'Bed', 'Sign', 'BowlBack', 'BowlFront', 'Presents'])
    assert.ok(existsSync(new URL(`${name}.bytes`, trips)), `${name} is there`);
  for (const file of readdirSync(trips).filter(file => !file.endsWith('.meta')))
    assert.match(readFileSync(new URL(`${file}.meta`, trips), 'utf8'), /^guid: [a-f0-9]{32}$/m, `${file} has a Unity .meta file`);
});

test('everything a pet can pack, find or be given on a trip has its sticker', () => {
  // The ball is the interface's own.
  const names = [...enumMembers('PetTrips.cs', 'TripSnack'), ...enumMembers('PetTrips.cs', 'TripToy').filter(name => name !== 'Ball'),
    ...enumMembers('PetWants.cs', 'PetGift'), ...enumMembers('PetIds.cs', 'PetAccessory').slice(4)];
  assert.equal(names.length, 3 + 2 + 14 + 9, `the stickers looked for: ${names}`);
  for (const name of names)
    for (const file of [`Trips/${name}.png`, `Trips/${name}.png.meta`])
      assert.ok(existsSync(new URL(file, stickers)), `UI/Stickers/${file} is there`);
  assert.ok(existsSync(new URL('Ball.png', stickers)));
});

// Resources are loaded by their path without the ending, so two data files that differ only in it would hide each other.
test('no two data files in Resources share a name', () => {
  const seen = new Map();
  for (const entry of readdirSync(resources, { recursive: true })) {
    const [, name, ending] = entry.match(/^(.*)\.(bytes|txt|json|xml|csv)$/) ?? [];
    if (!name || !statSync(new URL(entry.split('/').map(encodeURIComponent).join('/'), resources)).isFile()) continue;
    assert.ok(!seen.has(name), `${name} is both a .${seen.get(name)} and a .${ending} file`);
    seen.set(name, ending);
  }
  assert.ok(seen.size > 500, `the data files are looked at (${seen.size})`);
});
