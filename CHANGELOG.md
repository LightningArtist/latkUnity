# Changelog

## Unreleased

The whole package compiles cleanly against Unity 2019.4 (only the two pre-existing warnings remain), and the saved `.latk`/`.json` output was verified byte-identical to the old writer with a standalone equivalence test.

### Refactor: Line Renderer is now swappable

New `Runtime/Scripts/Rendering/` folder:

- **`LatkStrokeRenderer`** — an abstract MonoBehaviour that is now the only rendering contract: `updateGeometry`, `setWidth`, `setColor`/`setColors`, `setStrokeMaterial`, `setVisible`, plus an optional `trySimplify` capability.
- **`LatkLineRenderer`** — all the LineRenderer code moved here (positions, width, `MaterialPropertyBlock` color, `Simplify`).

`LatkStroke`, `TiltStroke`, and `QuillStroke` no longer touch `LineRenderer` — they call the abstraction. To swap in a different renderer (mesh ribbons, particles, etc.), subclass `LatkStrokeRenderer` and put it on the brush prefab; when no renderer component exists, `LatkLineRenderer` is auto-added at runtime, so **all existing prefabs work unchanged**. `LatkStroke.lineRen` remains as a back-compat field for external code. The README documents the extension point.

### Performance

- **Idle strokes/frames now sleep.** Previously every stroke and frame ran `Update()` forever polling `isDirty` — with thousands of strokes that's real per-frame overhead. `isDirty` is now a property that wakes the component; after refreshing it disables itself. All existing `stroke.isDirty = true` call sites work unchanged.
- **No more per-refresh allocation.** `refresh()` called `points.ToArray()` every frame while drawing; the line backend now reuses a grow-only buffer. `setPoints` also stopped copying element-by-element, and strokes no longer allocate a `Mesh` in `Awake` they may never use (created lazily by `fillMesh`).
- **File loading:** the parser re-walked `jsonNode["grease_pencil"][0]["layers"][f]["frames"][h]["strokes"][i]...` from the root for *every coordinate of every point* — SimpleJSON does a linear walk per indexer, so this was accidentally quadratic-ish. Nodes are now cached per layer/frame/stroke, point lists are pre-sized, and the per-stroke `Debug.Log` spam (a major load-time cost) is gated behind a new `verbose` flag on LightningArtist.
- **File saving:** the list-of-strings + repeated `string.Join` writer is now a single `StringBuilder` pass. Numbers are written with invariant culture, which also fixes silently corrupt JSON on comma-decimal locales.
- **Per-frame `Update()` in LightningArtist:** the six-deep `layerList[currentLayer].frameList[...].brushStrokeList[...]` chains are hoisted into locals throughout; the status string is rebuilt only when its inputs change (was allocating several strings every frame) and `textMesh.text` is only assigned on change.
- **Smaller wins:** erase/push/color-pick use squared distances and cached locals; `doErase` scans back-to-front and stops at the first hit (preserving the old "newest stroke wins" behavior); `Camera.main` is cached (it's a tag search per call pre-2020); `LatkDrawing`'s self-destruct loop iterates backwards so it no longer skips strokes after a removal; three duplicated stroke-instantiation methods collapsed into one `createStroke`.

### Notes

- The redundant `setBrushColor` behaviors and JSON output are preserved exactly, but `isDirty` moved from a public field to a property, so it no longer shows in the Inspector.
- These changes were verified by compilation and an offline writer-equivalence test; a quick draw/save/load/playback smoke test in the editor is the one remaining verification recommended.
