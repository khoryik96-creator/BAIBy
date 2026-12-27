import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

const art = 'unity/Assets/Resources/BAIby/';

// The crown a pet earns sits on its head in every side-view frame (docs/crowns.md). New motion art needs new spots:
// python3 tools/pets/crown_spots.py
test('every cat and dog look has a place for its crown in each frame', () => {
  const data = readFileSync(art + 'CatMotion/CrownSpots.bytes');
  const looks = new Map();
  for (let at = 0; at < data.length;) {
    const end = at + 1 + data[at];
    const count = data[end];
    looks.set(data.toString('ascii', at + 1, end), data.subarray(end + 1, end + 1 + count * 2));
    at = end + 1 + count * 2;
    assert.ok(at <= data.length, 'the file ends in the middle of a look');
  }

  for (const [kind, frames, bare] of [['cat', 69, [61, 62, 68]], ['dog', 32, [13, 14, 30, 31]]]) {
    const { entries } = JSON.parse(readFileSync(`${art}${kind === 'cat' ? 'Cat' : 'Dog'}Motion/catalog.json`, 'utf8'));
    assert.ok(entries.length > 0);
    for (const entry of entries) {
      const key = [kind, entry.id, entry.stage, entry.fur].join('|');
      const spots = looks.get(key);
      assert.ok(spots, key + ' has no crown spots: run tools/pets/crown_spots.py');
      assert.equal(spots.length, frames * 2, key);
      for (let frame = 0; frame < frames; frame++) {
        const [x, y] = [spots[frame * 2] * 2, spots[frame * 2 + 1]];
        if (bare.includes(frame))
          assert.ok(x === 0 && y === 0, `${key} frame ${frame} shows no crown`);
        else
          assert.ok(x > 80 && x < 330 && y > 8 && y < 200, `${key} frame ${frame}: ${x}, ${y}`);
      }
    }
  }
});
