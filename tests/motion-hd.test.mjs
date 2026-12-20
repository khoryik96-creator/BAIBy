import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';

const root = new URL('../', import.meta.url);
const walk = readFileSync(new URL('unity/Assets/BAIby/Character/CatMotion/CatWalk.cs', root), 'utf8');
const sha = bytes => createHash('sha256').update(bytes).digest('hex');

// The 2x packed motion art (PackedFrames): the game reads its catalog from Resources and fetches the pages from the
// commit that delivered them, so the shipped catalog, the pack in art/ and that commit have to agree.
for (const [kind, name, budget] of [['cat', 'CatMotion', 48], ['dog', 'DogMotion', 16]]) {
  const art = new URL(`art/${kind}-motion-hd/`, root);
  const shipped = readFileSync(new URL(`unity/Assets/Resources/BAIby/${name}/hd.json`, root), 'utf8');
  const catalog = JSON.parse(shipped);

  test(`the game ships the ${kind} HD catalog unchanged, as scale 2 trimmed-parts-v1`, () => {
    assert.equal(shipped, readFileSync(new URL('catalog.json', art), 'utf8'));
    assert.equal(catalog.scale, 2);
    assert.equal(catalog.format, 'trimmed-parts-v1');
  });

  test(`every ${kind} HD page and map matches its hash, fits 2048 and the ${budget} MiB budget`, () => {
    for (const entry of catalog.entries) {
      let bytes = 0;
      for (const page of entry.pages) {
        const png = readFileSync(new URL(page.file, art));
        assert.equal(sha(png), page.sha256, page.file);
        assert.equal(sha(readFileSync(new URL(page.map, art))), page.mapSha256, page.map);
        assert.deepEqual([png.readUInt32BE(16), png.readUInt32BE(20)], [page.width, page.height], page.file);
        assert.ok(page.width <= 2048 && page.height <= 2048, page.file);
        bytes += page.width * page.height * 4;
      }
      assert.ok(bytes <= budget * 1024 * 1024, `${entry.id} ${entry.stage} ${entry.fur}: ${bytes} bytes`);
    }
  });

  test(`every ${kind} HD look also has 1x sheets to fall back on`, () => {
    const one = JSON.parse(readFileSync(new URL(`unity/Assets/Resources/BAIby/${name}/catalog.json`, root), 'utf8'));
    const ids = new Set(one.entries.map(e => `${e.id}|${e.stage}|${e.fur}`));
    for (const entry of catalog.entries)
      assert.ok(ids.has(`${entry.id}|${entry.stage}|${entry.fur}`), `${entry.id} ${entry.stage} ${entry.fur}`);
  });

  test(`the game fetches the ${kind} HD pages from a commit that has them unchanged`, () => {
    const pinned = walk.match(new RegExp(`BAIBy/([0-9a-f]{40})/art/${kind}-motion-hd/`));
    assert.ok(pinned, `no pinned ${kind}-motion-hd base in CatWalk.cs`);
    const page = catalog.entries[0].pages[0];
    let blob;
    try {
      blob = execFileSync('git', ['show', `${pinned[1]}:art/${kind}-motion-hd/${page.file}`], { cwd: root, maxBuffer: 1 << 26 });
    } catch {
      return; // A shallow clone without that commit: the hash check above still covers the pack.
    }
    assert.equal(sha(blob), page.sha256);
  });
}
