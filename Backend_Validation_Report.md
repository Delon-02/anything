# Backend Validation Report

**Project:** The Little Matcha Bakery  
**Root:** `C:\UnityGames\anything`  
**Validation date:** 17 Desember 2026  
**Scope:** `functions/`, Firestore Rules, Firebase/emulator configuration, architecture and implementation docs.  
**Deploy/production data:** not used.

## Summary

Static review and the pure domain test suite completed. I found and fixed catalog-shape validation, a Functions logger import, and Firestore update behavior that could overwrite unrelated document fields. I also updated the Firebase JS test SDK dependency and added an emulator integration suite covering all five callables.

The requested npm install, TypeScript build, and Firebase Emulator runs could not execute: this environment has Node v24.24.0 but no `npm`, `tsc`, or Firebase CLI. Attempts to provision Node/npm through the available `winget` shim reported no applicable installer. As a result, **TypeScript compilation, Rules execution, callable behavior, Firestore transactions, emulator idempotency, cross-UID access, and delete-account behavior remain unverified at runtime**. Do not treat the backend as validated for deployment until those commands pass on a machine with the documented toolchain.

## Files reviewed

- `functions/src/domain.ts`
- `functions/src/index.ts`
- `functions/test/domain.test.cjs`
- `functions/test/firestore.rules.test.cjs`
- `functions/test/backend.emulator.test.cjs`
- `functions/config/game-config.template.json`
- `functions/package.json`
- `functions/tsconfig.json`
- `functions/.gitignore`
- `firestore.rules`
- `database.rules.json` (closed RTDB emulator rules for testing legacy deletion)
- `firebase.json`
- `firestore.indexes.json`
- `Documentation/Database/Database_Architecture.md`
- `Documentation/Database/Database_Implementation_Report.md`
- `Documentation/Database/Firebase_Setup_Guide.md`

## Findings and changes

1. **Catalog validation accepted malformed containers.** Primitive/array catalog maps could pass shape checks. `validEconomyConfig` now requires object maps, caps catalog sizes, bounds upgrade configuration, and rejects recipes referencing undefined ingredients. Domain tests cover these cases.
2. **Logger import path.** `index.ts` imported `logger` from the package root. It now imports from `firebase-functions/logger`, matching Firebase's documented Node.js path.
3. **Firestore writes could replace unrelated nested data.** Profile and resume-progress updates now use field paths. Economy updates write only changed wallet, inventory, upgrade, daily-claim, and sync fields. The backend rejects player schema versions newer than the version it understands before mutations.
4. **Client test Firebase SDK was behind current releases.** `firebase` changed from 12.7.0 to 13.5.1. At validation time, `firebase-admin` 14.7.0 and `firebase-functions` 7.4.1 were current published releases; Admin SDK 14 requires Node.js 22 or newer, matching `nodejs22`. Rules unit testing is pinned at 6.0.0 and Node types at 22.20.8. TypeScript remains pinned to 5.9.3 for conservative compatibility; the dependency graph still requires `npm install` to verify.
5. **Test coverage was incomplete for callable runtime behavior.** Added `functions/test/backend.emulator.test.cjs`. It exercises `dbLoadPlayerData`, `dbUpdateProfile`, `dbSavePlayerProgress`, `dbSubmitActions`, and `dbDeletePlayerAccount` against local emulators. It includes concurrent purchase and daily-claim attempts, retrying an action with the same ID, direct client-write denial, and two authenticated UIDs.
6. **Delete-account needed an isolated RTDB endpoint.** `firebase.json` now configures the Realtime Database emulator and `database.rules.json` denies client access there. This is local emulator setup only; project credentials and production Firebase settings were not changed.
7. **Rules coverage was expanded.** Rules tests now include owner receipt reads, cross-user receipt denial, player collection listing denial, and the existing wallet/inventory/config restrictions.

## Checks executed

| Check | Result |
|---|---|
| `node --check` on all `.cjs` tests | Passed |
| `node --experimental-strip-types --test functions/test/domain.test.cjs` | Passed: 8 tests, 0 failures on Node v24.24.0 |
| Parse `functions/package.json`, `functions/tsconfig.json`, `firebase.json`, `database.rules.json`, `firestore.indexes.json`, catalog template as JSON | Passed |
| `npm install` | Blocked: `npm` command is not installed/available |
| `npm run build` | Blocked: `npm`/TypeScript compiler unavailable |
| Firestore Rules Emulator tests | Blocked: Firebase CLI and installed npm dependencies unavailable |
| Functions/Auth/Firestore/RTDB Emulator callable tests | Blocked: Firebase CLI and installed npm dependencies unavailable |
| Deploy or live Firebase operations | Not performed |

## Commands to run after installing Node.js 22 LTS/npm and Firebase CLI

```powershell
cd C:\UnityGames\anything\functions
npm install
npm run build
npm test

cd C:\UnityGames\anything
firebase emulators:exec --project demo-matcha-bakery --only firestore "node --test functions/test/firestore.rules.test.cjs"
firebase emulators:exec --project demo-matcha-bakery --only auth,firestore,database,functions "node --test functions/test/backend.emulator.test.cjs"
```

Both emulator commands use only the `demo-matcha-bakery` demo project ID and must not be changed to the production ID. These commands do not deploy.

## Remaining blockers

- The TypeScript build has not been verified; any compile/API errors found after `npm install` still need correction.
- Firestore Rules syntax and authorization tests have not run in the emulator.
- The callable suite has not verified Admin SDK emulator routing, transaction retries, concurrent writes, or account deletion.
- No approved game catalog values exist in the workspace; economy callables should fail closed until these are supplied.
- No gameplay source was changed. Integration remains deferred until the original manager source is provided.

No script gameplay, Unity scene/prefab, production Firebase setting, production database, or live Cloud Function was changed or invoked.
