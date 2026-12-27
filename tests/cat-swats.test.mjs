import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { readFileSync, readdirSync } from 'node:fs';

const root = new URL('../', import.meta.url);
const art = new URL('art/cat-swats/', root);
const code = readFileSync(new URL('unity/Assets/BAIby/Character/CatMotion/CatReactionPictures.cs', root), 'utf8');

// The painted swats (CatReactionPack; tests/Appearance checks what is in them) are not in the build: the game fetches them from
// the commit pinned in CatReactionPictures.cs, so that commit has to have the files of this folder.
test('the game fetches the painted swats from a commit that has them unchanged', () => {
  const pinned = code.match(/BAIBy\/([0-9a-f]{40})\/art\/cat-swats\//);
  assert.ok(pinned, 'no pinned cat-swats base in CatReactionPictures.cs');
  const packs = readdirSync(art).filter(file => file.endsWith('.bytes'));
  assert.equal(packs.length, 6);
  for (const file of packs) {
    let there;
    try {
      there = execFileSync('git', ['show', `${pinned[1]}:art/cat-swats/${file}`], { cwd: root, maxBuffer: 1 << 24, stdio: ['ignore', 'pipe', 'ignore'] });
    } catch {
      return; // A shallow clone without that commit.
    }
    assert.ok(there.equals(readFileSync(new URL(file, art))), `${file}: pin the commit that changed it`);
  }
});
