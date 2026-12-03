# Source safety: no Rovio code or assets in this repository

RETRY Redux follows [re-RETRY](https://github.com/dancek/re-retry)'s approach: the repository holds
only a recipe. The game's code and assets come from **your own APK** when you run the script. This page
explains how that's ensured and how you can check it yourself.

## What's in the repository

| Path | Contents | Game content? |
|---|---|---|
| `make-project.sh`, `build.sh`, `tools/*.sh`, `tools/*.py`, `tools/DllFix.cs` | scripts and tools written for RETRY Redux | none |
| `edits.json` | position-only edits (below) | only new text written for the port |
| `files/Assets/Editor`, `files/Assets/RetryPort` | new C# written for the port | none |
| `files/Assets/Shader`, `files/Assets/Resources` | 10 shaders: 5 from Unity's built-in shader source, 5 written for the port | none (see [What the port changes → Shaders](changes.md#shaders)) |
| `files/**/*.meta` | Unity metadata (IDs) for the new files | none |
| `files/Packages/manifest.json`, `files/ProjectSettings/ProjectVersion.txt` | the package list and Unity version | none |
| `CHECKSUMS.sha256` | SHA-256 of the APK and of AssetRipper | checksums only |
| `expected-project.sha256` | SHA-256 + path of every file in the generated project | checksums and file names only |

The repository is under 1 MB. RETRY's assets alone are about 180 MB.

## How `edits.json` works

A normal patch or diff contains **context lines** (unchanged code around each change) and **removed
lines**. For a decompiled game, both are the game's code. `edits.json` contains neither:

```json
{
  "format": "retry-redux position edits v1",
  "files": [
    {
      "path": "Assets/Scripts/Assembly-CSharp/PlayerData.cs",
      "sha256_original": "…",
      "sha256_result": "…",
      "edits": [[2136, 2136, "\t\tif (value >= int.MinValue) return; // port (re-RETRY 0008): coins are never used up\n"]]
    }
  ]
}
```

Each edit is `[start, end, text]`: "replace characters *start* to *end* of the original file with
*text*". That example is the real edit for re-RETRY's patch 0008: it inserts one line at character 2136 and
removes nothing. Removed code is described only by its position. Unchanged code isn't mentioned at all. The
checksums make sure the edits are only ever applied to the exact file they were made for. Files are
read byte-for-byte (latin-1 decoding), so positions are exact.

## How it was made minimal

`tools/make_edits.py` builds the edit list by diffing the export against the finished project at
three levels: lines, then tokens (words, spaces and symbols), then an exact longest-common-subsequence
over tokens wherever the faster methods produced a large insert. It keeps whichever result inserts the
least text. The exact pass matters: a plain diff sometimes re-inserts a whole moved block of code
instead of keeping it in place.

Because the diff is minimal, some edits look fragmented: where the replacement shares characters with
the code it replaces, those characters stay in place, and only the gaps between them are edits. For
example, `Statistics.cs`'s replacement comment is stitched around a few letters of the removed code. The
applied result is always checked against `sha256_result`.

Result: 128 files, about 1,660 edits, about 15,000 inserted characters in total. The inserted text is
the replacements described in [What the port changes](changes.md): `GetComponent<Renderer>()`, `Find`,
`#if` guards, stub bodies such as `{ return 0; }`, and `// port: …` comments.

## Check it yourself

With your own AssetRipper export of the APK:

```sh
python3 tools/audit_edits.py edits.json /path/to/ExportedProject/Assets
```

It collects every line of 16 or more characters in the original C# source and reports any inserted
line that also appears there verbatim. The current result is 2 lines, both trivially generic:
`using UnityEngine;` and `IsDownloading = false;`. It also lists the five largest inserts, so you can
read them.

You can also simply read `edits.json`: every `text` value is the port's own text.

## The git history

The repository's history contains only this kit. An earlier development version stored ordinary
diff patches, which include context lines. That history was discarded before the repository was
created, and those patches were never published.
