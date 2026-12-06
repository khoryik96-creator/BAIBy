#!/usr/bin/env python3
"""Shrink the room backdrops for the test site build, in a CI checkout only.

The backdrops are imported uncompressed at full size (about 6 MB each in the build). For the test site the import size
is capped at 1024 pixels, so each takes about 2.4 MB. The image files themselves are not changed, and nothing here is
committed: the Play Store and App Store builds keep the full-size art.

Usage: python3 tools/web/shrink_for_test.py unity
"""

import re
import sys
from pathlib import Path

MAX_SIZE = 1024


def main(project):
    folder = Path(project) / "Assets" / "Resources" / "BAIby" / "Nursery"
    metas = sorted(folder.glob("Backdrop*.meta"))
    if not metas:
        raise SystemExit(f"No backdrops found in {folder}")
    for meta in metas:
        text = meta.read_text(encoding="utf-8")
        shrunk, count = re.subn(r"(maxTextureSize: )\d+", rf"\g<1>{MAX_SIZE}", text)
        if count == 0:
            raise SystemExit(f"{meta.name} has no maxTextureSize to cap")
        meta.write_text(shrunk, encoding="utf-8")
        print(f"{meta.name[:-5]}: import size capped at {MAX_SIZE} px")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    main(sys.argv[1])
