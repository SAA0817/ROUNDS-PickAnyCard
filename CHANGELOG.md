# Changelog

All notable changes to **Pick Any Card** (`SAA0817/ROUNDS-PickAnyCard`) are documented in this file.

## [Unreleased]

### Added
- Added root MIT `LICENSE` (bundled in all three release ZIPs) and `CHANGELOG.md` (bundled in the Thunderstore ZIP).
- Added assembly metadata attributes (`AssemblyVersion`, `AssemblyFileVersion`, `AssemblyTitle`, `AssemblyProduct`) to `src/PickAnyCard.cs` and version verification in `scripts/package.py`.
- Added GitHub Actions Windows CI workflow (`.github/workflows/ci.yml`) running the zero-dependency `tests/Fixture.cs` test suite and `scripts/package.py --check`.
- Restored and expanded bilingual (Chinese & English) documentation in `README.md`, including `docs/book.png`, hotkeys, config reference, compatibility matrix, and Steam branch notes.

### Fixed
- Added `[HarmonyPriority(Priority.First)]` to `CardChoice.GetRandomCard` prefix to reduce conflicts with other card/rarity mods.
- Guarded against null `UIHandler.instance` in `GM_ArmsRace.DoStartGame`, null `spawnedCards` in `Choose()`, and null/throwing localization helpers in `Stat()`.
- Logged mismatch diagnostics (`consumed`, `spawned`, `got`, `want`, `picks`) when card verification falls back to vanilla selection.
- Added `OnDestroy()` cleanup to unpatch Harmony hooks and destroy the HUD `GameObject`.
- Added `/codepage:65001` to `scripts/Build.ps1` and `scripts/Test.ps1` so UTF-8 Chinese UI strings compile reliably without depending solely on file BOMs.

## [2.0.1] - 2026-12-29

### Changed
- Renamed the mod from **First To** (`FirstTo.dll`) to **Pick Any Card** (`PickAnyCard.dll`) and updated the Thunderstore package name to `Pick_Any_Card`.
- Preserved plugin ID (`mao.rounds.firstto`) and configuration file (`BepInEx\config\mao.rounds.firstto.cfg`) so existing match settings carry over on upgrade.
- Updated mod icon (`thunderstore/icon.png`, 256×256) and streamlined first-time installation docs.
- Added upgrade notice to remove the old `FirstTo.dll` from `BepInEx\plugins`.

## [2.0.0] - 2026-12-29

### Added
- Initial public release as **First To** (`FirstTo.dll`) for Windows Steam ROUNDS (reference Build `21020021`).
- Added full-deck Free Pick card book (`自由选卡`) with rarity tabs, pagination, keyboard/mouse navigation, and `F9` one-turn vanilla random fallback.
- Added configurable **5–20** round win targets (default **10**) for private online rooms and local 2P matches.
- Added Photon room/player custom property handshake (`mao.ft1.*`, `mao.ft2.*`) with automatic fallback to vanilla 5 rounds / random draft when playing with unmodded partners or in Quick Match.
- Shipped three release packages: Full (with `BepInExPack_ROUNDS 5.4.1901`), Plugin, and Thunderstore ZIPs.
