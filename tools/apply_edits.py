#!/usr/bin/env python3
"""Apply edits.json (see make_edits.py) to a project. Every file must match its recorded original SHA-256
before, and its recorded result SHA-256 after, or nothing is written."""
import hashlib, json, sys, pathlib
root, data = pathlib.Path(sys.argv[1]), json.load(open(sys.argv[2]))
out = {}
for f in data["files"]:
    p = root / f["path"]
    b = p.read_bytes()
    if hashlib.sha256(b).hexdigest() != f["sha256_original"]:
        sys.exit("ERROR: %s is not the expected exported file (checksum mismatch)" % f["path"])
    a, res, pos = b.decode('latin-1'), [], 0
    for s, e, t in f["edits"]: res.append(a[pos:s]); res.append(t); pos = e
    res.append(a[pos:])
    nb = ''.join(res).encode('latin-1')
    if hashlib.sha256(nb).hexdigest() != f["sha256_result"]:
        sys.exit("ERROR: edit result mismatch for %s" % f["path"])
    out[p] = nb
for p, nb in out.items(): p.write_bytes(nb)
print("    edited %d files" % len(out))
