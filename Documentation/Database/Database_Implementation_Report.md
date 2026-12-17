# Database Implementation Report

## Status

| Tahap | Status | Hasil |
|---|---|---|
| 1. Audit and baseline validation | Selesai | Audit source, scene/build, Firebase packages/config; Unity C# baseline build passed |
| 2. Model and architecture | Selesai (scaffold) | `players/{uid}`, catalog, receipts, Functions contract, strict Rules documented |
| 3. Firebase Authentication | Foundation only | Functions enforce Firebase Auth UID; existing Unity Auth left unchanged |
| 4. Firestore backend and Rules | Source created; emulator/cloud validation pending | Callable handlers, transaction service, `firestore.rules`, rules unit tests |
| 5. Local JSON | Belum dimulai | No Unity file changed |
| 6. Offline-online synchronization | Backend idempotency foundation only | Stable action IDs/receipts; client not connected |
| 7–9. Gameplay economy/progress integration | Deferred | Manager source missing; no gameplay hooks or duplicate managers created |
| 10. Full end-to-end test | Pending setup | Domain unit tests pass; dependencies, Rules emulator, Functions emulator and Android runtime not available here |

## Files created

- `functions/src/domain.ts`: validated player model, catalog checks and pure economic action rules.
- `functions/src/index.ts`: `dbLoadPlayerData`, `dbUpdateProfile`, `dbSavePlayerProgress`, `dbSubmitActions`, `dbDeletePlayerAccount` callable Functions. Uses Auth UID, Firestore transactions, idempotency receipts, bounded input and server catalog values.
- `functions/package.json`, `functions/tsconfig.json`: Node 22 runtime package/build configuration; exact dependency versions and test scripts. The Firebase JS SDK test dependency is pinned to 13.5.1.
- `functions/test/domain.test.cjs`: domain test coverage for catalog validation, purchase, insufficient funds, production/sale, daily claim limit, and action validation.
- `functions/test/firestore.rules.test.cjs`: emulator-based owner-read, cross-user denial, direct economy write denial, catalog read and unknown-path tests.
- `functions/test/backend.emulator.test.cjs`: emulator tests for all callable Functions, transactions/concurrency, idempotency, and Auth UID isolation.
- `functions/config/game-config.template.json`: catalog shape with intentionally invalid replacement markers; do not upload unchanged.
- `functions/.gitignore`: ignores local dependencies/build output/secrets/local catalog.
- `firestore.rules`: owner-only reads; all client writes denied; only authenticated catalog read.
- `firestore.indexes.json`: empty index manifest for current schema.
- `firebase.json`: Functions, Firestore Rules, and emulator configuration; does not select a live project.
- `database.rules.json`: deny-all RTDB client rules for the local emulator used to validate legacy data cleanup.
- Four reports under `Documentation/Database/`.

## Existing files intentionally unchanged

No C# gameplay, Auth, SaveManager, Scene, Prefab, Firebase client config, or package manifest was changed. No duplicate gameplay managers were added. No deploy, Firebase Console action, or account/data migration was performed. Existing `submitActions` and `deleteAccount` callable names are not reused to avoid accidental replacement of deployed behavior.

## Security and economy notes

- The backend has no price defaults. `gameConfig/theLittleMatchaBakeryV1` must be seeded with approved values before economic actions can succeed.
- Firestore clients cannot write player docs at all. Admin SDK Functions are the only writer for player data, including profile/progress.
- `dbSavePlayerProgress` only persists resumable scene/position/play-time fields. It cannot set wallet, inventory, recipe unlocks, milestones, or upgrades.
- `dbSubmitActions` is not yet connected to Unity. Its response includes the existing `BatchResponse`-style `results/state` in a `json` wrapper plus full `playerData` for future client integration.
- Account deletion is a new, unconnected function. It removes legacy RTDB data and new Firestore data for the caller; do not deploy/invoke until effects on the live project have been reviewed.
- Security Rules do not protect Admin SDK calls. Backend validation still matters.

## Test results

- `node --experimental-strip-types --test functions/test/domain.test.cjs`: **8 passed, 0 failed** on the available Node v24.24.0 runtime.
- `node --check` on both `.cjs` test files: **passed**.
- `dotnet build Assembly-CSharp.csproj --no-restore`: prior baseline **passed, 0 warnings, 0 errors**. No C# files changed afterward.
- TypeScript package build: **not run**; npm is not installed/available in this environment.
- Firestore Rules unit tests / Functions emulator: **not run**; Firebase CLI and npm dependencies are not available. Emulator test suites are authored but remain unverified.
- Firebase Console, live Firestore, Android Auth, and cross-device tests: **not run**; no deploy or live data access was authorized/performed.

## Remaining work

1. Install Node.js 22 + npm and Firebase CLI; install pinned packages and compile Functions.
2. Run the Rules emulator and all-callable emulator suites; fix any runtime/API issues they reveal.
3. Provide/approve production catalog values and verify the target Firestore project/region.
4. Review existing deployed Functions and Rules before manual deploy; new callable names avoid current-name collision.
5. Receive original gameplay manager source location before implementing integration.
6. Implement Unity Auth/profile/Firestore/UID-scoped Local JSON/sync without duplicating managers, then test Unity Editor/Android and migration/recovery.

