import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';

const root = new URL('../', import.meta.url);
const walk = readFileSync(new URL('unity/Assets/BAIby/Character/CatMotion/CatWalk.cs', root), 'utf8');
const sha = bytes => createHash('sha256').update(bytes).digest('hex');

// The 2x packed motion art (PackedFrames): the game reads its catalog from Resources and fetches the pages from the
// commit that delivered them (pinned in CatWalk.cs). The pages stay on the art branch; art/<kind>-motion-hd keeps that
// commit's catalog, so the shipped catalog, that copy and the commit have to agree.
for (const [kind, name, budget] of [['cat', 'CatMotion', 48], ['dog', 'DogMotion', 16]]) {
  const art = new URL(`art/${kind}-motion-hd/`, root);
  const shipped = readFileSync(new URL(`unity/Assets/Resources/BAIby/${name}/hd.json`, root), 'utf8');
  const catalog = JSON.parse(shipped);
  const pinned = walk.match(new RegExp(`BAIBy/([0-9a-f]{40})/art/${kind}-motion-hd/`));
  const at = file => {
    try {
      return execFileSync('git', ['show', `${pinned[1]}:art/${kind}-motion-hd/${file}`], { cwd: root, maxBuffer: 1 << 27 });
    } catch {
      return null; // A shallow clone without that commit.
    }
  };

  test(`the game ships the ${kind} HD catalog unchanged, as scale 2 trimmed-parts-v1`, () => {
    assert.equal(shipped, readFileSync(new URL('catalog.json', art), 'utf8'));
    assert.equal(catalog.scale, 2);
    assert.equal(catalog.format, 'trimmed-parts-v1');
  });

  test(`every ${kind} HD page fits 2048 and every look the ${budget} MiB budget`, () => {
    for (const entry of catalog.entries) {
      let bytes = 0;
      for (const page of entry.pages) {
        assert.ok(page.width <= 2048 && page.height <= 2048, page.file);
        assert.match(page.sha256, /^[0-9a-f]{64}$/, page.file);
        assert.match(page.mapSha256, /^[0-9a-f]{64}$/, page.map);
        bytes += page.width * page.height * 4;
      }
      assert.ok(bytes <= budget * 1024 * 1024, `${entry.id} ${entry.stage} ${entry.fur}: ${bytes} bytes`);
    }
  });

  test(`every ${kind} look has 2x art and 1x sheets to fall back on`, () => {
    const one = JSON.parse(readFileSync(new URL(`unity/Assets/Resources/BAIby/${name}/catalog.json`, root), 'utf8'));
    const key = e => `${e.id}|${e.stage}|${e.fur}`;
    const ids = new Set(one.entries.map(key));
    const hd = new Set(catalog.entries.map(key));
    for (const entry of catalog.entries)
      assert.ok(ids.has(key(entry)), `${key(entry)} has no 1x sheets`);
    for (const entry of one.entries)
      assert.ok(hd.has(key(entry)), `${key(entry)} has no 2x art`);
  });

  test(`the game fetches the ${kind} HD pages from a commit that has them unchanged`, () => {
    assert.ok(pinned, `no pinned ${kind}-motion-hd base in CatWalk.cs`);
    const there = at('catalog.json');
    if (there === null)
      return;
    assert.equal(there.toString('utf8'), shipped);
    // A sample of looks (every page and map of the first, middle and last); a full sweep is slow.
    const entries = catalog.entries;
    for (const entry of [entries[0], entries[entries.length >> 1], entries[entries.length - 1]])
      for (const page of entry.pages) {
        const png = at(page.file);
        assert.ok(png, page.file);
        assert.equal(sha(png), page.sha256, page.file);
        assert.deepEqual([png.readUInt32BE(16), png.readUInt32BE(20)], [page.width, page.height], page.file);
        assert.equal(sha(at(page.map)), page.mapSha256, page.map);
      }
  });
}
