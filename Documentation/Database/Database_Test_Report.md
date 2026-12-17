# Database Test Report

## Results for this implementation pass

| Check | Result |
|---|---|
| Pure economy/domain tests | **Passed:** 8 tests, 0 failed on Node v24.24.0 using `node --experimental-strip-types --test functions/test/domain.test.cjs` |
| JavaScript test syntax | **Passed:** `node --check` for both `.cjs` test files |
| Firebase Rules emulator tests | **Not run:** Firebase CLI and npm dependencies unavailable in this environment |
| TypeScript backend build | **Not run:** npm/TypeScript compiler unavailable in this environment |
| Cloud Functions emulator integration | **Not run:** requires installing dependencies and Firebase CLI |
| Live Firestore/Auth/Android/cross-device | **Not run:** no Console configuration or deploy performed |
| Unity C# build | **Passed at baseline:** `dotnet build Assembly-CSharp.csproj --no-restore`, 0 warnings / 0 errors; no Unity C# changed in this pass |

The eight domain tests cover catalog rejection, server-priced ingredient purchase, insufficient-funds non-mutation, production and sale stock/wallet changes, daily UTC claim limit, and action ID/payload validation. The pure tests do not exercise Firestore transaction retries or Rules. Rules tests are authored in `functions/test/firestore.rules.test.cjs` and should be run from the project root with `firebase emulators:exec --project demo-matcha-bakery --only firestore "node --test functions/test/firestore.rules.test.cjs"` after local setup.

## Emulator rules test cases authored

- Alice can read `players/alice`; Bob cannot.
- Authenticated client cannot write player wallet or inventory.
- Authenticated user can read the catalog; unauthenticated user cannot; client cannot change it.
- Unauthenticated player reads and unknown nested paths are denied.

## Required before release

1. Run `npm install`, `npm run build`, and `npm test`; run `firebase emulators:exec --project demo-matcha-bakery --only firestore "node --test functions/test/firestore.rules.test.cjs"` from the project root using Node 22 and the documented Firebase Emulator Suite.
2. Run Functions emulator calls with a test catalog; validate concurrent purchases, simultaneous claims, duplicate action IDs, failure/retry and account deletion on a disposable user.
3. Deploy Rules and Functions manually only after reviewing live rules, existing functions, data backup and catalog values.
4. Validate real Firebase Auth + Firestore on Android after the Unity client integration is implemented.
5. Validate local JSON write interruption/backup/migrations, guest-to-account linking, sign-out isolation, offline queue replay, cross-device recovery and server conflict resolution after those Unity stages are implemented.

No deploy or real account/data operation was performed during this pass.



