## Agent skills

### Issue tracker

Issues live in Linear: team Sandeep (`SAN`), project "KAGE Unity", accessed through the Linear MCP tools. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default labels (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`) as team labels on `SAN`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

## Mobile & WebGL performance pipeline

KAGE Unity targets **Android (Google Play Store)** and **WebGL (Browser)** in addition to Desktop. Every new feature, boss, weapon, or UI screen must follow these rules:

- **Sprite sizing & frame rates:** Keep `maxTextureSize <= 4096` (never `8192`). Export sprite sheets at mobile/web half-scale (384 px cells) via `Tools/kage_combat/optimize_sheets.py` with matching `Depth/` sheets and `*_anims.json` rects/anchors/poses so `KageDresser` alignment stays exact. Keep character sprite animation at **30 fps minimum** (**30 fps** for idle/movement/block/stun/death and **34 fps** for attacks/dodges/finishers; the combat/render loop stays at **60 FPS**). Enhance high-speed swings/dodges with real-time **60 FPS Unity ink slash smears and afterimages** rather than baking motion blur into sprites.
- **Compression & manifests:** Use `ASTC` (`6x6`) colour and `R8` depth for Android and WebGL in `SpriteSheetImport.cs` (`BC7`/`BC4` on Desktop). Pre-bake `SpriteManifest` data onto `SpriteFighterSet` at import time (`SpriteSheetImport.BuildRoster` / `VerifyRoster`)—do not parse multi-MB JSON on the main thread at runtime.
- **Addressables & memory budget:** Do not put new fighter/weapon sprite sets or `CoreUI` assets in `Resources/` (everything in `Resources/` bloats the initial Play Store AAB / WebGL `.data` download). Keep sprite sets under `Assets/Kage/Content/Sprites/` and sync Addressables (`ContentGroups.Sync` + `ContentBuild.CheckReferences`; see `docs/adr/0017-content-delivery-with-addressables.md` and `docs/sprite-footprint.md`) across `CoreUI`, `KageCore` (with standalone Idle previews), `Weapon_<id>`, `Boss_<id>`, and `Stage_<chapter>`. Keep the Mobile/WebGL resident sprite VRAM budget `<= 256 MiB` and never block transitions with synchronous `ReadNextSheet()` loops.
- **UI & menu rendering:** Do not clone full UI trees (`Instantiate`) for screen wipes, and do not trigger full `FlowPanel.Rebuild()` on minor interactions (scrolling, selection highlights). Do not spin up live 3D cameras with URP Post-Processing, SMAA, or 4× MSAA `RenderTexture`s on menu/map cards—use static/cached portraits or a single lightweight on-demand snapshot (≤512px, no PostFX/SMAA/MSAA).
- **Runtime quality guardrails:** On Mobile/WebGL, cap `Application.targetFrameRate = 60`, disable High SMAA and `FilmGrain`, keep `KageDresser` at 1× MSAA / `Density = 1`, skip hidden procedural `PartSet` visual meshes for sprite fighters (keep bones/hitboxes and non-sprite characters like Akari intact), and do not instantiate every stage/gear piece at startup in `GamePreload`.
