# Local JSON Save System

## Status

Implemented a UID-scoped local checkpoint store in `Assets/Scripts/PlayerData/LocalPlayerSaveManager.cs`. The manager is deliberately separate from gameplay managers and does not call Firebase or Cloud Functions. Its `Save` and `Load` methods are usable without an internet connection as long as Firebase Authentication has restored the player's UID in the current session.

Runtime Save/Load with the device network disabled was **not executed in this workspace**: it requires a Unity runtime with a restored Firebase Auth session and an actual offline/device test. A standalone compile check is not evidence of a successful device persistence test.

## Files

- `Assets/Scripts/PlayerData/LocalPlayerSaveManager.cs` — save envelope, validation, UID file isolation, atomic write/backup, load and recovery.
- `Assets/Scripts/PlayerData/PlayerDataModel.cs` — serialized player data payload. The `email` field is `[NonSerialized]`; no password or secret credential is part of this model.
- `Assets/Scripts/Backend/AccountService.cs` — source of the authenticated UID. No gameplay source was changed.

## Storage layout

Files are placed under `Application.persistentDataPath/player_saves/`. The file stem is the lowercase SHA-256 of the Firebase UID, so raw UID characters are not used as a path and accounts on one device use separate saves.

- `<uid-hash>.json` — active checkpoint.
- `<uid-hash>.bak` — last previously validated checkpoint.
- `.tmp` / `.restore.tmp` — staging files used while writing or restoring.
- `.corrupt.<UTC timestamp>` — preserved copy when a primary file fails validation.

The envelope stores `fileVersion`, `uid`, UTC save time, payload schema version, serialized payload JSON, and a SHA-256 checksum over those fields. The checksum catches accidental corruption; it is **not** a secret-key signature and does not make local values trustworthy.

## API

```csharp
LocalSaveResult saved = LocalPlayerSaveManager.Save(playerData);
LocalSaveResult loaded = LocalPlayerSaveManager.Load();
bool valid = LocalPlayerSaveManager.ValidateCandidate(candidate, expectedUid, out string reason);
```

`Save` requires a current Firebase UID, matching `playerData.profile.uid`, complete model sections, supported schema version, nonnegative balances/counts and valid list entries. Invalid data is rejected before touching the active save. The current 2 MB size cap avoids unbounded local file growth.

`Load` validates file size, version, checksum, UID, payload structure and domain values. If the primary fails and the backup is valid, it returns `RecoveredBackup`, preserves the bad primary, and best-effort restores the backup to the primary path. If neither is valid, it returns an error and preserves the existing files; it does not silently create empty player state.

## Crash and corruption handling

The new envelope is first written to a temporary file and flushed before promotion. Before replacing the primary, a valid existing primary is copied to a staged backup and promoted. Replacement uses `File.Replace` where supported and a rollback move fallback otherwise. This reduces the risk of losing the last valid checkpoint if the process stops during a write. Filesystem durability guarantees still vary by platform and storage hardware.

## Trust and cloud synchronization boundary

Local save data is a recovery/checkpoint candidate, not an authority. A checksum is not anti-cheat protection. In particular, local money, ingredient counts, product stock, upgrades, and progression must not be uploaded as authoritative Firestore state or used to bypass server-side economy actions. Cloud Functions remain the authority for economy actions. This manager has no automatic cloud upload, cloud overwrite, or gameplay integration. A future sync layer must compare revisions/server state and submit allowed actions through the server API; it must not blindly replace cloud data with this JSON.

## Offline test procedure

1. Run a development build with a Firebase-authenticated account already signed in; confirm Auth restores the same UID while offline.
2. Disconnect network access, create a valid `PlayerData` whose profile UID equals the active UID, then call `LocalPlayerSaveManager.Save(data)` and check for `Ok`.
3. Close and relaunch the app while still offline. Call `Load()` and compare the returned wallet, ingredients, products, recipes, upgrades, and game progress with the saved checkpoint.
4. Save a second changed valid checkpoint. Confirm the `.bak` file contains the preceding valid save; corrupt the primary in a disposable test profile and verify `Load()` returns `RecoveredBackup` while preserving a `.corrupt.*` copy.
5. Sign in as another test UID and confirm `Load()` returns `NotFound`, never the first account's data. Restore network only after confirming local tests; verify local load did not upload or overwrite cloud data.

Do not corrupt production player files to run step 4. Use a disposable test account/device. The above runtime checks remain pending until run in Unity on a target platform.

## Validation performed here

- New source compiled with the existing isolated Unity/Firebase reference project: **passed, 0 errors, 0 warnings**.
- Unity offline Save/Load, app restart durability, and corruption recovery: **not run** because the workspace session does not have a controllable authenticated Unity runtime/test account, and an active Unity Editor process was already open.

