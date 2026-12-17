# Firebase Setup Guide

This guide configures the source created in this project. **No live project has been selected or deployed.** Use the same Firebase project already referenced by `Assets/google-services.json`; do not create a new Firebase project. Firebase Console deployment, seeding production prices, and data migration are manual owner actions.

## 1. Install local tools

1. Install Node.js 22 LTS for Windows (includes npm). The Cloud Functions runtime is pinned to Node 22; Firebase currently documents Node.js 20 and 22 as supported runtimes: [runtime guide](https://firebase.google.com/docs/functions/manage-functions).
2. Open PowerShell and install Firebase CLI:

   ```powershell
   npm install --global firebase-tools
   firebase --version
   node --version
   npm --version
   ```

3. Install pinned backend dependencies and compile from the `functions` folder:

   ```powershell
   cd C:\UnityGames\anything\functions
   npm install
   npm run build
   npm test
   ```

   `npm install` creates `functions/package-lock.json`; keep that lockfile with source control after reviewing it.

## 2. Run isolated emulator tests

The rules test uses a demo project ID and does not touch production:

```powershell
cd C:\UnityGames\anything
firebase emulators:exec --project demo-matcha-bakery --only firestore "node --test functions/test/firestore.rules.test.cjs"
```

This invokes the Firestore Emulator and the rules-unit-testing suite. Firebase recommends emulator tests to validate Rules before deployment: [Rules unit testing](https://firebase.google.com/docs/rules/unit-tests).

To test all five callable Functions against isolated Auth, Firestore, and Realtime Database emulators (including account deletion on the test account), first run `npm run build` from `functions/`, then run from the project root:

```powershell
cd C:\UnityGames\anything
firebase emulators:exec --project demo-matcha-bakery --only auth,firestore,database,functions "node --test functions/test/backend.emulator.test.cjs"
```

The emulator test seeds only `gameConfig/theLittleMatchaBakeryV1` in the demo Firestore emulator. It tests callable validation, purchases/production/sales/upgrades/rewards, concurrent economic transactions, retries with the same action ID, per-UID Firestore access, and deletion of a disposable emulator account. It never targets the configured production project.

To run all relevant emulators for manual inspection from the project root:

```powershell
cd C:\UnityGames\anything
firebase emulators:start --project demo-matcha-bakery --only auth,firestore,database,functions
```

The emulator uses the ports in `firebase.json` (Auth 9099, Firestore 8080, RTDB 9000, Functions 5001, UI 4000). RTDB is included only to test the legacy cleanup path; its emulator rules deny client access. A `demo-*` project ID keeps emulator operations local. Stop with Ctrl+C.

## 3. Enable Firebase Auth providers

In Firebase Console, select the existing project ID shown in `Assets/google-services.json` (currently `miniproject-64696`). Under **Authentication → Sign-in method**, ensure **Anonymous** and **Email/Password** are enabled if guest linking plus email account recovery remain desired. No passwords are written to this backend.

The current Unity Auth flow remains unchanged in this stage. Functions only accept authenticated Firebase callable requests and take the UID from the verified Auth context; callers cannot provide another UID.

## 4. Create Firestore and set catalog data

1. In the same Firebase project, create/verify Cloud Firestore in the approved region. This is a Console action and was not performed here.
2. The functions use Firestore collection `players` and server catalog doc `gameConfig/theLittleMatchaBakeryV1`.
3. Review `functions/config/game-config.template.json`. Replace all `REPLACE_WITH_INTEGER` values with approved in-game economy values and validate product recipes and upgrade costs. Do not upload the template unchanged: invalid catalog values make all economic actions fail closed.
4. Seed the catalog through an authorized Admin SDK/operator workflow. The owner-only Firestore Rules intentionally deny client writes to `gameConfig`; do not loosen these Rules to seed from the game.
5. Test `buyIngredient`, `produceProduct`, `completeOrder`, `upgradeShop`, and `claimDaily` only against the Emulator first. Production functions use the same server catalog.

## 5. Review schema and Rules

`firestore.rules` is intentionally strict:

- authenticated owner may read only `players/{theirUid}` and their own receipts/snapshots;
- no client creates/updates/deletes player documents or economic fields;
- authenticated clients can read only the versioned catalog document;
- all other Firestore paths are denied.

Callable Functions use the Admin SDK and bypass Firestore Rules, so review the validation code in `functions/src/index.ts` as part of a security review. Rules and Auth identity guidance: [Firebase Auth in Rules](https://firebase.google.com/docs/rules/rules-and-auth). Test access with two emulator users: owner read succeeds; other UID and unauthenticated reads fail; every direct player/wallet/inventory write fails.

## 6. Review live project before deploy

Before deployment, in Firebase Console/CLI:

1. Verify project ID, Firestore database, location, billing plan, existing Rules, active users/data, and all currently deployed Functions.
2. Export/back up current Firestore and Realtime Database data. Existing Unity saves/profile/leaderboard currently use RTDB. Do not delete RTDB or run a migration until its active data has been assessed.
3. Inspect existing `submitActions` and `deleteAccount` implementations. The new backend exports `dbSubmitActions` and `dbDeletePlayerAccount` to avoid replacing those functions, plus `dbLoadPlayerData`, `dbUpdateProfile`, `dbSavePlayerProgress`.
4. Note that `dbDeletePlayerAccount` removes the caller's legacy RTDB `saves/{uid}`, `players/{uid}`, and leaderboard entry as well as new Firestore data. It is not wired to the current UI; review this behavior before deployment.
5. Cloud Functions deployment may require the Firebase project to use the Blaze plan and associated billing. Confirm pricing/billing before continuing.
6. No `.firebaserc` is included. Set the existing project explicitly when you choose to deploy:

   ```powershell
   cd C:\UnityGames\anything
   firebase login
   firebase projects:list
   firebase use --add
   ```

   Select the existing project only after verifying the ID. This creates `.firebaserc` locally; review whether it should be committed.

## 7. Manual deploy commands

After emulator tests pass, catalog is approved, production backup is complete, and existing Functions/Rules have been reviewed, deploy only when you intentionally run these commands:

```powershell
cd C:\UnityGames\anything
firebase deploy --project miniproject-64696 --only firestore:rules
firebase deploy --project miniproject-64696 --only functions
```

First deploy Rules and validate owner/cross-account behavior. Then deploy Functions. Do not deploy the `functions` code until the Node build passes. This project setup intentionally performs no deploy automatically.

## 8. Manual production verification

- Register/sign in using a test account and call `dbLoadPlayerData`; confirm Firestore creates only `players/{that UID}`.
- Call `dbUpdateProfile`; confirm username validation and no email/password field in Firestore.
- Call `dbSavePlayerProgress` with valid/invalid positions; confirm bounds and that wallet/inventory cannot be sent through that method.
- Call `dbSubmitActions` with a seeded test catalog. Confirm purchase, production, sale and upgrade transactions update wallet and stock atomically; retry the same `actionId` and confirm no second mutation; use a different action ID for a second daily claim and confirm denial for the same UTC date.
- Use a second Auth account to verify it cannot read the first account's document or receipts.
- Test `dbDeletePlayerAccount` only with a disposable test account and explicit review of RTDB cleanup scope.

## 9. Still manual / blocked on project owner

- Provide the original gameplay manager source location before gameplay integration. No replacement managers were created.
- Decide approved economy catalog values and Firestore region.
- Confirm whether the existing backend Functions source lives in another repository and whether active RTDB player data must migrate.
- App Check is not enforced yet. Configure a provider and Unity client support first; only then enable enforcement on the Functions.
- Unity client Firestore, UID-scoped Local JSON, cross-device recovery, and offline sync remain for later stages.




