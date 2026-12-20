# Lighting and export tools

This directory contains the renderer for the everyday sprites. Use the exact [v8 input artwork](https://github.com/khoryik96-creator/BAIBy/tree/9fbb8485c53cd795e6997671a02229f93a1540cb/art/cat-motion) and an extracted copy of [the reaction source](../../cat-reactions/Cat-Reactions-Source.zip?raw=true). The lighting pass expects the original indexed frames as inputs. Running it on the v9 exports would apply the shading twice. It checks the SHA-256 of every source and preserves all alpha values.

## Example

Use Node 24, a C++17 compiler and Sharp 0.35.5. Unpack the reaction renderer next to this directory as reaction-source and put the original artwork in v8. Compile inside this directory, then render the grown cream British Shorthair into a new output folder.

```sh
npm install --no-save sharp@0.35.5
g++ -std=c++17 -O3 light.cpp -o light
mkdir export
cd export
node ../render.cjs ../../v8 ../../reaction-source 26
```

Pass any list of zero-based roster indices. The order is defined by the reaction source's roster.json. Each export produces four atlases, the resting still and an updated catalog entry in checks. Keep the unchanged seated still from v8. Use the new entry to update the matching ID, stage and fur record. Do not rely on catalog sort order when matching it.

## Verify the release

From art/cat-full-color in a checkout of this branch with both sibling art folders present, run `node Source/verify.cjs`. The check uses unzip and Node's standard library. It validates the two catalogs, archive checksums, member paths, sheet hashes, RGBA format, grid sizes, identical portrait inputs and combined index. The offline reaction viewers live in their individual ZIPs.
