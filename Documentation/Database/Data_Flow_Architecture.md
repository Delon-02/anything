# Data Flow Architecture — The Little Matcha Bakery

**Status:** design only; no gameplay integration or code written.  
**Authority:** Firebase Auth for identity; Firestore + trusted Functions for cloud state; Local JSON for cache and offline outbox.

## Components and boundaries

- **Unity client:** signs in, requests state/actions, stores UID-scoped cache/outbox, and renders results. It is untrusted for price, ownership, money, stock and rewards.
- **Firebase Authentication:** provides verified UID and Auth-managed email/provider metadata. Do not put passwords or tokens into player documents or JSON.
- **Cloud Functions:** validates Auth/App Check, input/catalog/state, runs Firestore transactions, creates receipts, and returns canonical results.
- **Cloud Firestore:** authoritative durable account/game state.
- **Local JSON:** crash-safe cached state, migration metadata, and pending intents. It cannot grant economic state.

The audit found Unity currently uses RTDB for save/profile/leaderboard, Local JSON and an offline queue. Firestore is not used in current C# gameplay. The newer Functions scaffold uses `db*` names, while the existing client calls legacy names. Do not enable both paths as writers during migration.

## Login and initial load

1. Initialize Firebase; wait until Auth is ready. Gameplay cannot act as an authenticated user until UID is available.
2. Namespace local cache/outbox by Firebase UID. Keep anonymous guest UID isolated. Do not rely on shared default `player1` identity.
3. Call authenticated load API; server derives UID from token (no UID argument as authority).
4. Function creates minimal player docs only if absent, using server time/schema. It returns canonical domain state and revisions. Email comes from Firebase Auth by default.
5. Same-UID local cache: migrate/validate schema, apply server snapshot as economic truth, preserve pending intents for replay, and merge only eligible non-economic fields per policy below.
6. Validate scene/position against allowlist and spawn bounds. Use safe default spawn if missing/invalid.
7. Atomically write the loaded snapshot to local JSON; preserve last known-good backup until new file passes validation.

### Guest account behavior

Link a guest Auth identity to a permanent provider while preserving UID when supported. For sign-in to an already existing, different UID, keep guest backup and load existing account as canonical; never silently combine money/items. A guest-to-existing-account transfer requires explicit approved migration policy.

## Online economic action sequence

Applies as a pattern only; exact action names await original gameplay sources.

1. Client creates stable random `actionId`, records intent/type/minimal payload/catalog version, and persists to outbox before network call.
2. UI may show pending feedback, but must not treat unacknowledged changes as spendable/owned canonical balance or stock.
3. Callable validates Auth UID, payload fields/size, allowlisted IDs, quantity bounds, current price/rules, preconditions, revisions and abuse limits.
4. Firestore transaction checks `receipts/{actionId}`. Existing matching payload hash returns original response; same ID with different hash is rejected.
5. New action: transaction reads all affected docs, checks balance and stock, applies changes atomically (e.g. wallet debit + ingredients increase), increments affected revisions, writes receipt and optional ledger, and timestamps server-side.
6. Callable returns outcome and canonical affected state/revisions. Stable invalid/insufficient-resource results should not be retried forever.
7. Client validates response, atomically updates canonical local cache, and removes acknowledged/terminally resolved intent only after state is durable locally.
8. Timeout/network failure keeps exact intent and action ID. Retry with same ID and payload; never make a replacement ID for an uncertain result.

## Offline and reconnect flow

```text
offline input
  → local validation for UX only
  → persist intent + stable actionId in UID-scoped outbox
  → show pending status; do not commit authoritative money/stock
  → reconnect and authenticate same UID
  → replay ordered intents with original IDs
  → Functions validates and applies transaction + receipt
  → receive canonical state/revisions
  → atomically update local cache
  → remove acknowledged intents; retain retryable failures
```

Outbox may store `actionId`, action type/payload, attempt/backoff, catalog/schema versions, and diagnostic local timestamp. Server never trusts device timestamp for economy order/authority. Send dependent actions in order; batch only if ordering semantics are explicit. Use bounded exponential backoff with jitter. Define queue cap, expiry, allowed offline operations and user-visible rejection policy from actual mechanics.

## Conflict rules

| Data domain | Resolution |
|---|---|
| Money, ingredients, products, upgrades | Firestore transaction and receipt are authoritative. No device clock, local revision, max-balance, or last-write-wins resolution. Server rejection replaces cached domain and is surfaced. |
| Recipe unlock/reward milestones | Server validates criteria. Logical OR is allowed only for verified monotonic events; otherwise use server result. Client cannot claim unlocks. |
| Reversible flags | Submit field change with expected revision. On mismatch, reload canonical value and apply explicit product rule; do not replace whole stale doc. |
| Scene/position | Latest accepted server revision for progress doc wins. Validate scene/bounds and use safe spawn if incompatible. Concurrent device position is not sorted by client clock. |
| Play time | Server bounded, monotonic checkpoints/increments; reject decreases and implausible offline jumps. |
| Username/profile | Callable validates; uniqueness only if product requires it, reserved transactionally. Server value wins on collision. |
| Prices/catalog | Published server catalog wins. Intent submits IDs/quantity, not price authority. Stale catalog is repriced or rejected according to explicit UX rule. |

Revision checks prevent lost updates. Separate state docs and domain APIs prevent a stale whole-save blob overwriting another domain's accepted change.

## Cross-device recovery

1. Authenticate on new device; same UID identifies remote account.
2. Load Firestore canonical state, migrate supported schema, and write new local cache.
3. Replay only same-UID pending actions by original ID. Do not import local economy state over an existing remote account.
4. If remote player is absent but same-UID local save exists, request explicit one-time import. Function validates legacy schema/ranges and creates pre-import snapshot/receipt. Economic import is allowed only under an approved source-of-truth/conversion policy; arbitrary client grants are rejected.
5. If remote state exists but local file is absent/corrupt, recover from Firestore and optionally use server snapshot through restore callable. Restore creates a new server revision and audit receipt.
6. If cloud and snapshots fail, preserve local backups/outbox for support; do not automatically erase them.
7. Sign-out clears active in-memory state/listeners but leaves UID-scoped local backup per retention policy. Account deletion is explicit server-side cleanup across Firestore, Auth and any approved legacy RTDB records.

Snapshots are consistent server-generated versions, with defined cadence/retention/export/deletion. Local `.bak` is device recovery, not cross-device backup.

## Local JSON lifecycle

- One file per Auth UID, with separate guest UID. Never use one global account filename.
- Store schema version, UID, canonical cached state, per-domain last server revision, pending intents and sync metadata. No password, ID token, service credential or private key.
- Atomic temp-write/replace and at least one known-good backup. Validate UID/schema/ranges before applying; migrate sequentially; preserve unknown newer schema without overwriting it from older client.
- Parse failure falls back to backup and reports recoverable corruption. A checksum may detect accidental corruption but is not a security boundary.
- Save locally on pause/quit; network sync remains best effort and resumes via outbox. Local encryption may reduce casual inspection but cannot establish authority against device owner.

## Security controls

Require Auth for private APIs and bind target UID to verified token. Rules deny client writes to player/state/receipts/ledger/snapshots; minimize owner reads and deny unknown paths. Functions validate strict allowlists, bounds, ownership, current state and idempotency; all multi-domain economic changes use Firestore transactions. Configure App Check after Android client integration is verified, rate limits/monitoring, least-privilege deploy IAM, safe logs and account retention/deletion policy. Never ship service account credentials.

## Migration and cutover

Current project has local `SaveManager` JSON, RTDB `saves/{uid}`, RTDB profile/leaderboard, existing client endpoints `submitActions`/`deleteAccount`, and Firestore scaffold endpoints named `db*`. Before cutover:

1. Review intended Firebase project ID, deployed Auth providers, RTDB rules/data, deployed Functions names, and Firestore state non-destructively.
2. Back up legacy data and map SaveData versions and server economy fields; decide field-by-field precedence, not timestamp-only blob selection.
3. Seed reviewed catalog values and verify emulator Rules, function transactions, idempotency, and cross-UID denial.
4. Plan maintenance/cutover and rollback; migrate UID-matched accounts in test first and verify counts/hashes.
5. Switch to one canonical Firestore/Functions writer; disable old writer only after verified cutover. Do not dual-write economy to RTDB and Firestore.
6. Run offline replay, cross-device recovery, Android/Auth, and rollback scenarios before production release.

No production migration or deploy is implied.

## Gameplay integration gate

Manager source is unavailable. Do not create hooks or substitute managers before receiving it. Confirm ingredient units/storage versus carried inventory, product/sale lifecycle, cooking interruption, recipe unlock conditions, upgrade effects, scene IDs/spawn validity and state mutation points. Existing scene names, objects and UnityEvents are not sufficient evidence. Map each confirmed mutation to one schema document and one server action while preserving existing gameplay behavior.
