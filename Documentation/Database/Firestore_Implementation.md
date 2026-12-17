# Firestore Implementation — The Little Matcha Bakery

**Status:** source implementation prepared; no Cloud Functions deployed.  
**Unity:** 2022.3.62f3 · **Firebase UID:** document identity.  
**Data boundary:** callable Cloud Functions are the only player-state writer. Unity does not write wallet/inventory documents directly.

## Implemented files

- `Assets/Scripts/PlayerData/PlayerDataModel.cs` — serializable DTOs for profile, wallet, ingredient storage, product stock, recipe unlock/progress, upgrades and game progress. Collections use arrays so Unity `JsonUtility` can deserialize them. `PlayerProfile.email` is `[NonSerialized]`, populated at runtime from Firebase Auth only.
- `Assets/Scripts/PlayerData/PlayerDataService.cs` — callable client API for load, create-if-missing, profile update, save permitted profile/resume fields, economic action batches, checkpoint and recovery. Requires an authenticated UID and checks the UID in every returned player object.
- `functions/src/player_store.ts` — Firestore path/model adapter, create-if-missing, DTO conversion, transactional state updates, schema migration and snapshot restore helpers.
- `functions/src/index.ts` — callable API backed by Firestore Admin SDK transactions. Existing `dbSubmitActions` now writes the approved split state documents.
- `functions/test/backend.emulator.test.cjs` — emulator coverage for create/load without resetting existing data, profile/progress save, economy actions, snapshot restore, legacy schema migration and distinct Auth UIDs.
- `Documentation/Database/Firestore_Schema.md` — updated with daily reward marker, response DTO, and snapshot retention.

No gameplay manager, scene, prefab, UI, or Firebase configuration was changed for this task. No gameplay integration was added. `Player Inventory` remains absent because the audit and approved schema treat it as optional pending gameplay source.

## Firestore document layout

```text
players/{FirebaseAuthUid}
  uid, username, createdAt, updatedAt, schemaVersion, profileRevision

players/{uid}/state/wallet
  balance, totalEarned, xp, currencyCode, lastDailyClaimDate, revision, updatedAt
players/{uid}/state/ingredients
  counts: { ingredientId: integer }, revision, updatedAt
players/{uid}/state/products
  counts: { productId: integer }, revision, updatedAt
players/{uid}/state/recipes
  unlocked: { recipeId: true }, progress: { recipeId: { milestoneKey: primitive } }, revision, updatedAt
players/{uid}/state/upgrades
  levels: { upgradeId: integer }, revision, updatedAt
players/{uid}/state/game
  flags, lastScene, position, playTimeSeconds, revision, updatedAt

players/{uid}/receipts/{actionId}
players/{uid}/snapshots/{snapshotId}
gameConfig/theLittleMatchaBakeryV1
```

Username is a profile field, never a document identifier. Email and password stay in Firebase Authentication; email is attached to the runtime DTO only. No password, token, or private key is written to Firestore or JSON.

## Save, load, create, update, recover

- **Load:** `PlayerDataService.LoadPlayerDataAsync()` calls `dbLoadPlayerData`. The callable derives UID from verified Auth. It creates only missing root/domain documents and returns the existing state if present.
- **Create:** `CreateNewPlayerDataAsync(username)` calls `dbCreateNewPlayerData`. It initializes state only if absent; an existing account is returned unchanged. Existing legacy flat saves are copied transactionally into the split documents, backed up to a migration snapshot, and their duplicate legacy root fields are removed only after the copy succeeds.
- **Profile:** `UpdateProfileAsync` calls `dbUpdateProfile` with the profile revision loaded from the server. A stale revision is rejected rather than silently overwriting a concurrent username update.
- **Game progress:** `SavePlayerDataAsync` saves username and allowed resume fields through separate callable requests. Empty scene, null position, and lower playtime do not erase cloud values. Game progress uses an expected revision.
- **Economy:** `SubmitEconomyActionsAsync` calls `dbSubmitActions`. Money, ingredient/product stock and upgrade changes are never accepted as a caller-provided full PlayerData overwrite. Server catalog, validation, Firestore transaction and action receipt decide the result.
- **Recipe progress:** model/load supports unlocked recipe IDs and primitive milestone values already in Firestore. No generic client unlock-write API was added; unlock rules require the unavailable gameplay source. Future changes must use server-validated gameplay actions.
- **Recovery:** `CreateRecoverySnapshotAsync` requests a server-generated consistent checkpoint. The Functions source also checkpoints state before profile/progress/economy mutations and retains the newest 20 snapshots per UID. `RecoverPlayerDataAsync` restores the newest server snapshot as a new domain revision and writes a restore receipt. Recovery cannot accept a client-supplied balance or snapshot.

The current `SavePlayerDataAsync` is intentionally not a full “replace document” operation. It updates only profile and resumable progress. Economy state is updated by validated action APIs; this avoids losing cloud values to a stale/empty local model.

## Security and ownership

- `players/{uid}` uses the verified Firebase Auth UID. Callable Functions never accept an arbitrary target UID for player operations.
- Current Firestore Rules permit a user to `get` only their own root and deny client writes and all unspecified nested access. Unity reads state through authenticated callable responses. Admin SDK Functions validate ownership and inputs because Admin SDK bypasses Rules.
- Direct client writes to wallet, inventory, products, recipes, upgrades, snapshots and receipts remain denied.
- `PlayerDataService` rejects a response whose profile UID differs from the current Auth UID.
- Account creation/login does not delete or reset existing documents. Empty profile/progress values are not sent as destructive replacements.

## Callable Functions and manual activation

The source now exports/uses:

- `dbLoadPlayerData`
- `dbCreateNewPlayerData`
- `dbUpdateProfile`
- `dbSavePlayerProgress`
- `dbSubmitActions`
- `dbCreatePlayerSnapshot`
- `dbRecoverPlayerData`

These Functions are **not deployed**. Until they are built and deployed manually to the already verified Firebase project, new Unity calls will return an unavailable/not-found error. Do not deploy before validating the current Firebase project ID, Console state, Firestore Rules and the previously reported mixed Unity Firebase SDK versions. Functions require valid server-side catalog values for economic actions.

## Tests performed

| Test | Result |
|---|---|
| C# compile of new PlayerData model/service against the project’s existing compiled Unity/Firebase assemblies | **Passed**, 0 warnings, 0 errors, using an isolated compile project under ignored `Temp/`. |
| `node --check functions/test/backend.emulator.test.cjs` | **Passed** (test source syntax). |
| Existing pure economy domain tests | **Passed**, 8 passed, 0 failed. |
| Firestore Save/Load/restore emulator tests | **Not run**. `npm` and `firebase` CLI are unavailable, `functions/node_modules` is absent, and network access to NuGet/npm is blocked. |
| TypeScript build | **Not run** for the same missing npm/dependency constraint. |
| Firebase live Save/Load/Auth | **Not run**. No deploy or production request was made. |

The emulator test source now includes the requested Save/Load assertions, but the save/load system is **not yet runtime-verified**. Do not treat the passed domain tests or C# compile as proof that the callable backend is running.

## Remaining constraints

1. Install/enable the project-approved Node.js/npm and Firebase CLI in the development environment; restore only the pinned backend dependencies, then run TypeScript build and the isolated emulator suite.
2. Resolve/verify the Unity Firebase SDK module version set and confirm Firebase project ID/provider state as recorded in `Firebase_Configuration_Report.md`.
3. Manually deploy the reviewed Rules/Functions only after explicit project/Console review; this implementation did not deploy.
4. Supply the original gameplay manager source before connecting inventory, recipes, stock, upgrade effects, or scene hooks. Recipe progression write rules remain deferred until then.
5. Add Local JSON persistence and offline synchronization as a later stage; this task only implements cloud model/service. Existing local `SaveManager` remains unchanged.

No deployment was performed.
