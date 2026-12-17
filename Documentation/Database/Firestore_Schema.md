# Firestore Schema — The Little Matcha Bakery

**Status:** proposed only; no code/config changes. **Identity:** Firebase Auth UID. **Writer:** trusted Cloud Functions.

## Conventions

Use stable IDs (not names or array indexes), Firestore `Timestamp` for server time, integer counts/currency/revisions/levels, and no floating-point money. All documents are keyed under authenticated UID. Strictly validate field names and sizes in Functions. Separate domains so one stale write cannot replace unrelated state.

## Player collections and fields

### `players/{uid}` — profile root

| Field | Firestore type | Rule |
|---|---|---|
| `uid` | string | Required; equals document ID; immutable/server-set. |
| `username` | string | Optional pending product policy; normalized and validated server-side. Not identity. |
| `createdAt` | timestamp | Required; server timestamp at first player creation; immutable. |
| `schemaVersion` | integer | Required; server-maintained. |
| `updatedAt` | timestamp | Server timestamp for root/profile updates. |
| `profileRevision` | integer | Server-incremented profile version. |

Email is deliberately absent from canonical player data: Firebase Auth is source of truth for email, verification, providers, and account metadata. Client reads `FirebaseUser.Email`. If business needs a snapshot, isolate it at `players/{uid}/private/account`, owner-read/server-write only, and refresh from verified Auth; don't trust a client copy.

### `players/{uid}/state/wallet`

| Field | Type | Semantics |
|---|---|---|
| `balance` | integer | Nonnegative authoritative game money; Functions only. |
| `totalEarned` | integer | Optional server-maintained cumulative stat. |
| `currencyCode` | string | Stable game currency ID, not a fiat code. |
| `lastDailyClaimDate` | string or null | UTC date marker used by the server-validated daily reward transaction. |
| `revision` | integer | Incremented in every transaction changing wallet. |
| `updatedAt` | timestamp | Server timestamp. |

Optional `players/{uid}/ledger/{entryId}` fields: `actionId` string, `type` string, `delta` integer, `balanceAfter` integer, `createdAt` timestamp, minimal safe context. Append in same transaction as wallet + receipt; never client-edit/delete. Ledger is for audit, not idempotency.

### `players/{uid}/state/ingredients`

| Field | Type | Semantics |
|---|---|---|
| `counts` | map<string, integer> | `ingredientId` → nonnegative count in bakery storage. |
| `revision` | integer | Per-domain monotonic revision. |
| `updatedAt` | timestamp | Server timestamp. |

Quantity unit, stack/capacity/spoilage rules must come from gameplay source and catalog. A map is fine while bounded; split to `/ingredients/{ingredientId}` docs if the set/query/contention grows.

### `players/{uid}/state/products`

| Field | Type | Semantics |
|---|---|---|
| `counts` | map<string, integer> | `productId` → nonnegative finished product stock. |
| `revision` | integer | Per-domain revision. |
| `updatedAt` | timestamp | Server timestamp. |

Production atomically consumes ingredients and creates product stock. Selling atomically consumes product and credits wallet. Do not copy prices or recipes into this state.

### Optional `players/{uid}/state/playerInventory`

Do not create by default. Only add if supplied source proves a carried inventory distinct from bakery ingredient storage and finished product stock. Then use `counts: map<string, integer>`, optional player-specific `capacity: integer`, `revision: integer`, `updatedAt: timestamp`. If it is only another view of those stock counts, omit this doc.

### `players/{uid}/state/recipes`

| Field | Type | Semantics |
|---|---|---|
| `unlocked` | map<string, boolean> | `recipeId` → server-validated unlock. |
| `progress` | map<string, map> | Optional approved per-recipe milestones only after mechanics are known. |
| `revision` | integer | Per-domain revision. |
| `updatedAt` | timestamp | Server timestamp. |

Recipe definitions/requirements remain in catalog. Transient cooking/preparation timer is local unless gameplay requires cross-device resume.

### `players/{uid}/state/upgrades`

| Field | Type | Semantics |
|---|---|---|
| `levels` | map<string, integer> | `upgradeId` → owned level. |
| `revision` | integer | Per-domain revision. |
| `updatedAt` | timestamp | Server timestamp. |

Price curve, max level and effects live in catalog. Transaction checks funds/level, updates wallet+upgrade and records receipt atomically. Derived capacity/rates are not duplicated.

### `players/{uid}/state/game`

| Field | Type | Semantics |
|---|---|---|
| `flags` | map<string, boolean> | Approved durable milestones; allowlisted in server. |
| `lastScene` | string | Optional allowlisted scene identifier. |
| `position` | map `{x:number,y:number}` or null | Optional; finite bounds and safe-scene validation. |
| `playTimeSeconds` | number | Optional nonnegative total; server must bound increments and disallow decrease. |
| `revision` | integer | Per-domain conflict token. |
| `updatedAt` | timestamp | Server timestamp. |

Position/scene are resumable progress, not economic authority. Restore uses a safe spawn if scene/position is invalid.

### `players/{uid}/receipts/{actionId}`

| Field | Type | Semantics |
|---|---|---|
| `actionId` | string | Required; same as doc ID, reused on retry. |
| `type` | string | Allowlisted action type. |
| `payloadHash` | string | Server hash of canonical validated payload; prevents ID reuse with different intent. |
| `status` | string | Stable applied/rejected outcome per retry policy. |
| `result` | map | Minimal deterministic result and resulting domain revisions/state. |
| `createdAt` | timestamp | Server timestamp. |

Function reads receipt first in transaction. Same ID+hash returns prior result; same ID with different hash is rejected. Retention must exceed offline retry window.

### `players/{uid}/snapshots/{snapshotId}`

`schemaVersion` integer, `createdAt` timestamp, `reason` string, `domains` map (consistent server-generated state), optional `checksum` string. Server-generated and protected. Current Functions source retains the newest 20 snapshots per UID. Restore is an authenticated server operation that creates new state revisions/receipt, never direct client rollback.

### `gameConfig/{version}`

Server/operator-owned versioned catalog. Suggested types: `version` string, `publishedAt` timestamp, `ingredients` map IDs to `{unit:string, packSize:integer, buyPrice:integer}`, `products` map to `{sellPrice:integer, xpPerUnit:integer, recipe:map<ingredientId,integer>}`, `upgrades` map to `{baseCost:integer, growthRate:number, maxLevel:integer}`, and approved reward/progression definitions. Client-supplied price/recipe is never authority. Record catalog version on intents if deterministic replay requires it. Split catalog into subcollections if size/query needs exceed bounded document use.

## Relationships

```text
Firebase Auth UID → players/{uid}
  ├─ state/wallet
  ├─ state/ingredients
  ├─ state/products
  ├─ state/recipes ─── IDs resolve against gameConfig
  ├─ state/upgrades ── IDs resolve against gameConfig
  ├─ state/game
  ├─ receipts/{actionId}
  ├─ ledger/{entryId} (optional)
  └─ snapshots/{snapshotId}
```

Only make inventory domains distinct when gameplay confirms distinct semantics. Each economic change updates all affected docs and receipt inside one transaction.

## Lifecycle and access matrix

**Permanent:** profile/UID, wallet, ingredient/product counts, confirmed distinct player inventory, recipe progress/unlocks, upgrade levels, durable milestones, revisions, required receipts and snapshots under documented retention. **Temporary local:** outbox, retry schedule, cached config, last-applied revisions, transient session/cooking/UI state. **Derived:** prices, valuations, totals, upgrade effects, progress percentages and formatted profile values.

| Path | Client read | Client write | Function |
|---|---|---|---|
| Player root/state | Own doc only as required | Deny | Validated create/update |
| Receipts | Own targeted receipt if needed | Deny | Transactional create/read |
| Ledger | Prefer deny; expose narrow summary only if needed | Deny | Append only |
| Snapshots | Prefer callable restore; direct read optional | Deny | Create/read/restore |
| Published config | Authenticated read if needed | Deny | Trusted operator publish |
| Unknown path | Deny | Deny | No access unless explicitly designed |

Rules enforce UID for reads, deny unnecessary list access and all player writes. Functions use Admin SDK and bypass Rules, so input checks, transaction invariants, rate limits, App Check and least-privilege IAM are still required.

Unity obtains player snapshots through authenticated callable Functions rather than direct Firestore writes. The callable response uses a Unity-serializable DTO: maps are arrays of `{id,count}` or `{id,level}`, timestamps are UTC milliseconds, and Auth email is runtime-only from `FirebaseUser.Email`.

## Open gameplay-dependent schema decisions

Manager source is unavailable. Confirm ingredient units/storage vs carried inventory, product/sale lifecycle, interrupted cooking, recipe unlock criteria, upgrade effects, approved scene IDs/spawn bounds, and monotonic vs reversible flags before creating optional fields or endpoints.
