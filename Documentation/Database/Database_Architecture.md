# Database Architecture — The Little Matcha Bakery

**Project:** The Little Matcha Bakery · **Unity:** 2022.3.62f3 · **Branch:** GaGa  
**Status:** proposed architecture only. No gameplay integration, code, configuration, or deployment in this design task.

## Audit context

The audit found Firebase Authentication, Realtime Database save/profile/leaderboard code, Local JSON save and an offline action queue in Unity. Firebase Firestore SDK and a backend scaffold are present, but current C# gameplay does not use Firestore. Current client callable names and scaffold callable names differ. Existing manager source for ingredient storage, recipes, cooking, products, selling, and shop was not present. This proposal therefore defines the target architecture and must not be read as evidence that those mechanics are currently integrated.

Before implementation, confirm Firebase project ID, live Auth providers, deployed Functions, RTDB Rules/data, and Firestore contents. Do not dual-write economic state to current RTDB and Firestore during migration.

## Goals and trust boundaries

- **Firebase Authentication:** owns credentials, UID, provider identities, canonical email and account metadata. Never store passwords or tokens in player data or Local JSON.
- **Cloud Firestore:** authoritative cross-device durable state. Player root is `players/{uid}`; UID comes from verified Auth, not a caller-supplied owner field.
- **Firebase Cloud Functions:** trusted write/API boundary. Callable functions verify Auth (and App Check when configured), validate fields, limits, catalog and state, then use Admin SDK transactions. Admin SDK bypasses Firestore Rules, so server validation and deployment IAM are critical.
- **Local JSON:** UID-scoped cached snapshot, migration metadata, backups, and pending action outbox. It is untrusted and cannot authorize money, stock, rewards, or upgrades.
- **Catalog:** server-owned, versioned prices, recipes, rewards and upgrade rules. Client-supplied prices are never authoritative.

## Target Firestore layout

```text
players/{uid}                         identity/profile metadata
players/{uid}/state/wallet             authoritative balance
players/{uid}/state/ingredients        bakery ingredient storage
players/{uid}/state/products           finished product stock
players/{uid}/state/recipes            unlock/progress
players/{uid}/state/upgrades           purchased upgrade levels
players/{uid}/state/game               durable flags and resume state
players/{uid}/receipts/{actionId}      idempotency results
players/{uid}/ledger/{entryId}         optional append-only economy audit
players/{uid}/snapshots/{snapshotId}   recovery checkpoints
gameConfig/{version}                   trusted catalog and rules
```

`state/playerInventory` is optional and should be added only if original gameplay source proves a carried inventory distinct from bakery ingredients and finished products. Field types and constraints are in [Firestore_Schema.md](Firestore_Schema.md).

## Data lifetime and relationships

**Permanent/account-bound:** Auth UID, username (product decision), account creation timestamp, money, ingredient/product quantities, distinct player inventory only if verified, recipe progress, upgrade levels, durable game milestones, schema/revision metadata, and receipts/snapshots under explicit retention. Email stays canonical in Firebase Auth.

**Temporary/local:** offline intents, retries/backoff, last acknowledged revisions, cached catalog, sync state, transient cooking/session/UI state. Retain intents until acknowledged or terminally rejected.

**Derived/recomputable:** UI totals/labels, catalog prices, inventory valuation, upgrade effects, progress percentages, formatted profile values. Do not duplicate unless a defined query needs materialized fields maintained transactionally.

Auth UID relates one player root to domain documents. Stable content IDs reference the versioned catalog. Ingredients, products, and optional player inventory are distinct only if gameplay confirms distinct semantics. Each economic domain has one canonical Firestore owner; each multi-domain action uses one server transaction and receipt.

## Offline/online synchronization

1. Wait for Auth readiness and derive UID. Namespace local cache by UID; keep anonymous guest data isolated.
2. Load canonical Firestore documents through authenticated API; validate schema/revisions and atomically refresh local cache.
3. Offline, persist stable-ID intents in local outbox. Do not make local currency/stock authoritative or spendable as confirmed state.
4. Reconnect and replay same intents in dependency order. Functions validate each request, check receipt, transact updates, and return canonical state/revisions.
5. Apply server response durably before removing acknowledged intent. Retry uncertain network results with the same ID and payload.
6. Never resolve money/stock conflicts using device time, local revision, or largest value. Domain-specific conflict behavior is documented in [Data_Flow_Architecture.md](Data_Flow_Architecture.md).

## Cross-device recovery and backup

Same Auth UID restores from Firestore on another device. Link guest Auth to a permanent provider while preserving UID when supported. If the user enters a different existing UID, preserve guest backup and load existing account; never silently merge money/items. When remote data is absent but same-UID local data exists, use an explicit one-time import with server validation and pre-import snapshot. Server-generated, versioned snapshots enable recovery; restore creates a new revision/receipt rather than client overwrite. Local `.bak` protects against local corruption but is not cloud backup. Define retention, export and account deletion behavior before production.

## Security policy

- Require authenticated UID for private APIs; bind target path to verified token UID.
- Firestore Rules allow only necessary owner reads, deny all client writes to player state/economy/receipts/ledger/snapshots, and deny unknown paths. Catalog reads may be authenticated/read-only.
- Functions validate allowlists, types, bounds, ownership, catalog version, revisions, and idempotency. Economic multi-document changes use Firestore transactions.
- Apply App Check after client integration is verified; add rate limits/abuse monitoring and least-privilege deploy IAM.
- Never ship service-account keys/private credentials; don't log passwords, tokens, email payloads, or full player state. Minimize exposure of email/username.

## Implementation sequence

1. Confirm target Firebase project and existing live Auth/RTDB/Functions/Firestore state.
2. Receive original gameplay manager source; map owners, units, and mutation points.
3. Approve schema, username/email policy, catalog, guest linking, migration and rollback plan.
4. Validate Rules, transactions, idempotency, cross-UID denial and recovery in isolated emulator.
5. Implement UID-scoped Local JSON/outbox and migrations.
6. Back up/import current local and RTDB data with explicit per-field source policy and a single cutover.
7. Integrate existing gameplay domains one at a time; preserve mechanics and avoid duplicate managers/dual-write.
8. Test offline replay, cross-device restore, Android/Auth and rollback before production cutover.

## Gameplay integration gate

No hooks or substitute managers are proposed. Confirm ingredient units and storage semantics; product/sale lifecycle; cooking interruption; recipe unlock rules; upgrade effects; valid scene/spawn IDs; and actual save mutation points from original source first. Unity GameObjects and UnityEvents do not establish manager implementation.

**Approval gate:** review this architecture and the linked schema/flow documents before implementation or Firebase Console/deployment changes.
