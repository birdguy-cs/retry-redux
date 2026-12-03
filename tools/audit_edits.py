#!/usr/bin/env python3
"""Maintainer check: list any inserted text in edits.json that also occurs in the original exported
source (i.e. something that could be original code rather than text written for the port)."""
import json, sys, pathlib, collections
data = json.load(open(sys.argv[1])); src = pathlib.Path(sys.argv[2])
orig_lines = set()
for f in src.rglob('*.cs'):
    for l in f.read_text(encoding='latin-1').splitlines():
        l = l.strip()
        if len(l) >= 16: orig_lines.add(l)
hits = collections.Counter(); longest = []
for f in data['files']:
    for s, e, t in f['edits']:
        for l in t.splitlines():
            l2 = l.strip()
            if len(l2) >= 16 and l2 in orig_lines: hits[l2] += 1
        longest.append((len(t), f['path'], t))
print('inserted lines (>=16 chars) also found verbatim in the original source:', sum(hits.values()))
for l, n in hits.most_common(40): print('  %3dx  %s' % (n, l[:150]))
print('largest inserts:')
for n, p, t in sorted(longest, reverse=True)[:5]: print('  %5d chars  %s: %r' % (n, p.split('/')[-1], t[:120]))
