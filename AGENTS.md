## Agent skills

### Issue tracker

Issues live in Linear: team Sandeep (`SAN`), project "KAGE Unity", accessed through the Linear MCP tools. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default labels (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`) as team labels on `SAN`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

## Mobile & WebGL performance pipeline

KAGE Unity targets **Android (Google Play Store)** and **WebGL (Browser)** in addition to Desktop. Every new feature, boss, weapon, or UI screen must follow these rules:

- **Sprite sizing & frame rates:** Keep `maxTextureSize <= 4096` (never `8192`). Export sprite sheets at mobile/web scale with matching `Depth/` sheets and `*_anims.json` rects/anchors/poses so `KageDresser` alignment stays exact. Keep character sprite animation at **30 fps minimum** (e.g., **30 fps** for idle/movement/block/stun/death and **30–36 fps** for attacks/dodges/finishers; the combat/render loop stays at **60 FPS**).
- **Compression & manifests:** Use `ASTC` (`6x6` / `8x8`) for Android and WebGL in `SpriteSheetImport.cs` (`BC7`/`BC4` on Desktop). Pre-bake `SpriteManifest` data onto `SpriteFighterSet` at import time—do not parse multi-MB JSON on the main thread at runtime.
- **Addressables & memory budget:** Do not put new fighter/weapon sprite sets in `Resources/Sprites/` (everything in `Resources/` bloats the initial Play Store AAB / WebGL `.data` download). Register sets in **Unity Addressables** (`CoreUI`, `KageCore`, `Weapon_<id>`, `Stage_<id>` / `Boss_<id>`) with lightweight Idle-only previews for menus. Keep the Mobile/WebGL resident sprite VRAM budget `<= 256 MiB` and never block transitions with synchronous `ReadNextSheet()` loops.
- **UI & menu rendering:** Do not clone full UI trees (`Instantiate`) for screen wipes, and do not trigger full `FlowPanel.Rebuild()` on minor interactions (scrolling, selection highlights). Do not spin up live 3D cameras with URP Post-Processing, SMAA, or 4× MSAA `RenderTexture`s on menu/map cards—use static/cached portraits or a single lightweight on-demand snapshot (≤512px, no PostFX/SMAA/MSAA).
- **Runtime quality guardrails:** On Mobile/WebGL, cap `Application.targetFrameRate = 60`, disable High SMAA and `FilmGrain`, keep `KageDresser` at 1× MSAA / `Density = 1`, skip hidden procedural `PartSet` visual meshes for sprite fighters (keep bones/hitboxes and non-sprite characters like Akari intact), and do not instantiate every stage/gear piece at startup in `GamePreload`.
