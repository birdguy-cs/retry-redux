#!/usr/bin/env python3
"""Maintainer tool: record how the port changes the exported source files as position-only edits.

For each changed text file the output holds the SHA-256 of the exported (original) file and of the result,
plus a list of [start, end, text]: "replace characters start..end of the original with text". Removed
original text is never stored, and unchanged text is never stored (no diff context lines), so
edits.json contains only text written for the port.

usage: make_edits.py <AssetRipper ExportedProject> <ported project> <out edits.json> <path>...
"""
import difflib, hashlib, json, sys, pathlib

def sha(b): return hashlib.sha256(b).hexdigest()

def char_edits(a, b):
    """Minimal edits turning a into b: line-level match first, then character-level inside changed blocks."""
    al, bl = a.splitlines(keepends=True), b.splitlines(keepends=True)
    aoff = [0]
    for l in al: aoff.append(aoff[-1] + len(l))
    boff = [0]
    for l in bl: boff.append(boff[-1] + len(l))
    out = []
    for tag, i1, i2, j1, j2 in difflib.SequenceMatcher(None, al, bl, autojunk=False).get_opcodes():
        if tag == 'equal': continue
        A, B = a[aoff[i1]:aoff[i2]], b[boff[j1]:boff[j2]]
        base = aoff[i1]
        for t, x1, x2, y1, y2 in difflib.SequenceMatcher(None, A, B, autojunk=False).get_opcodes():
            if t != 'equal': out.append([base + x1, base + x2, B[y1:y2]])
    # merge edits separated by nothing
    merged = []
    for e in out:
        if merged and merged[-1][1] == e[0]: merged[-1][1] = e[1]; merged[-1][2] += e[2]
        else: merged.append(e)
    return merged

def token_edits(a, b):
    """Same, but matching word/whitespace/symbol tokens over the whole file (better for moved branches)."""
    import re
    tok = re.compile(r'\w+|\s+|.', re.S)
    at, bt = tok.findall(a), tok.findall(b)
    aoff = [0]
    for t in at: aoff.append(aoff[-1] + len(t))
    out = []
    for tag, i1, i2, j1, j2 in difflib.SequenceMatcher(None, at, bt, autojunk=False).get_opcodes():
        if tag != 'equal': out.append([aoff[i1], aoff[i2], ''.join(bt[j1:j2])])
    return out

TOK = __import__('re').compile(r'\w+|\s+|.', __import__('re').S)

def lcs_edits(A, B, base):
    """Exact token LCS (dynamic programming) of two small segments -> edits offset by base."""
    at, bt = TOK.findall(A), TOK.findall(B)
    n, m = len(at), len(bt)
    L = [[0] * (m + 1) for _ in range(n + 1)]
    for i in range(n - 1, -1, -1):
        Li, Li1, ai = L[i], L[i + 1], at[i]
        for j in range(m - 1, -1, -1):
            Li[j] = Li1[j + 1] + len(ai) if ai == bt[j] else max(Li1[j], Li[j + 1])
    out, i, j, pa = [], 0, 0, base
    cur = None
    while i < n or j < m:
        if i < n and j < m and at[i] == bt[j]:
            if cur: out.append(cur); cur = None
            pa += len(at[i]); i += 1; j += 1
        elif j < m and (i == n or L[i][j + 1] >= L[i + 1][j]):
            cur = cur or [pa, pa, '']; cur[2] += bt[j]; j += 1
        else:
            cur = cur or [pa, pa, '']; pa += len(at[i]); cur[1] = pa; i += 1
    if cur: out.append(cur)
    return out

def refine(a, edits, gap=600, min_insert=80, max_tokens=2500):
    """Re-diff clusters of nearby edits that insert a lot of text with an exact LCS (greedy matching can
    re-insert a whole moved block instead of keeping it)."""
    clusters, cur = [], []
    for e in edits:
        if cur and e[0] - cur[-1][1] > gap: clusters.append(cur); cur = []
        cur.append(e)
    if cur: clusters.append(cur)
    out = []
    for c in clusters:
        if sum(len(e[2]) for e in c) >= min_insert:
            s0, e0 = max(0, c[0][0] - gap), min(len(a), c[-1][1] + gap)
            A = a[s0:e0]; parts, pos = [], s0
            for s, e, t in c: parts.append(a[pos:s]); parts.append(t); pos = e
            parts.append(a[pos:e0]); B = ''.join(parts)
            if len(TOK.findall(A)) * len(TOK.findall(B)) <= max_tokens ** 2:
                r = lcs_edits(A, B, s0)
                if sum(len(x[2]) for x in r) < sum(len(x[2]) for x in c): out.extend(r); continue
        out.extend(c)
    return out

def best_edits(a, b):
    cands = [char_edits(a, b)]
    if len(a) < 400000: cands.append(token_edits(a, b))
    cands = [refine(a, ed) for ed in cands]
    return min(cands, key=lambda ed: (sum(len(e[2]) for e in ed), len(ed)))

def apply(a, edits):
    res, pos = [], 0
    for s, e, t in edits: res.append(a[pos:s]); res.append(t); pos = e
    res.append(a[pos:]); return ''.join(res)

src, dst, outp = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]), sys.argv[3]
files = []
for rel in sys.argv[4:]:
    ab, bb = (src / rel).read_bytes(), (dst / rel).read_bytes()
    if ab == bb: continue
    a, b = ab.decode('latin-1'), bb.decode('latin-1')   # byte-exact round trip
    ed = best_edits(a, b)
    assert apply(a, ed) == b, rel
    files.append({"path": rel, "sha256_original": sha(ab), "sha256_result": sha(bb), "edits": ed})
json.dump({"format": "re-retry-64 position edits v1",
           "note": "edit = [start, end, text]: replace characters start..end of the original file (latin-1 decoded) with text",
           "files": files}, open(outp, 'w'), indent=1)
print(len(files), 'files,', sum(len(f['edits']) for f in files), 'edits,', sum(len(e[2]) for f in files for e in f['edits']), 'inserted chars')
