import { initializeApp } from "firebase-admin/app";
import { getAuth } from "firebase-admin/auth";
import { getDatabase } from "firebase-admin/database";
import { FieldValue, getFirestore } from "firebase-admin/firestore";
import { HttpsError, onCall } from "firebase-functions/v2/https";
import * as logger from "firebase-functions/logger";
import {
  ActionResult,
  EconomyConfig,
  PendingAction,
  PlayerState,
  applyAction,
  parsePendingAction,
  validEconomyConfig,
} from "./domain";
import {
  PlayerDocuments,
  clientPlayerData,
  ensurePlayer as ensureStoredPlayer,
  loadPlayerDocuments,
  playerRefs,
  playerState,
  readPlayerInTransaction,
  restoreSnapshotState,
  snapshotData,
  snapshotId,
  writePlayerState,
} from "./player_store";

initializeApp();

const REGION = "asia-southeast1";
const CALLABLE_OPTIONS = { region: REGION, maxInstances: 10 };
const CATALOG_DOCUMENT = "theLittleMatchaBakeryV1";
const db = getFirestore();

function requireUid(request: { auth?: { uid: string } | null }): string {
  if (!request.auth?.uid) throw new HttpsError("unauthenticated", "Firebase Authentication diperlukan.");
  return request.auth.uid;
}

function playerRef(uid: string) { return playerRefs(db, uid).root; }

function record(value: unknown): Record<string, unknown> {
  return value && typeof value === "object" && !Array.isArray(value) ? value as Record<string, unknown> : {};
}

function assertSupportedSchema(raw: unknown): void {
  const storedVersion = nonNegativeInteger(record(raw).schemaVersion);
  if (storedVersion > 1) {
    throw new HttpsError("failed-precondition", `Data pemain memakai schema ${storedVersion}; fungsi ini hanya mendukung schema 1.`);
  }
}

function nonNegativeInteger(value: unknown): number {
  return Number.isSafeInteger(value) && (value as number) >= 0 ? value as number : 0;
}

function normalizePosition(value: unknown): { x: number; y: number } | null {
  const p = record(value);
  if (typeof p.x !== "number" || typeof p.y !== "number" || !Number.isFinite(p.x) || !Number.isFinite(p.y) || Math.abs(p.x) > 100_000 || Math.abs(p.y) > 100_000) return null;
  return { x: p.x, y: p.y };
}

async function ensurePlayer(uid: string, initialUsername = "Baker"): Promise<boolean> { return ensureStoredPlayer(db, uid, initialUsername); }
async function loadDocuments(uid: string): Promise<PlayerDocuments> { return loadPlayerDocuments(db, uid); }
async function loadState(uid: string): Promise<PlayerState> { return playerState(await loadDocuments(uid)); }

async function pruneSnapshots(uid: string): Promise<void> {
  const snapshots = await playerRefs(db, uid).snapshots.orderBy("createdAt", "desc").get();
  const stale = snapshots.docs.slice(20);
  for (let start = 0; start < stale.length; start += 400) {
    const batch = db.batch();
    for (const snapshot of stale.slice(start, start + 400)) batch.delete(snapshot.ref);
    await batch.commit();
  }
}

function jsonResponse(value: unknown): { json: string } {
  return { json: JSON.stringify(value) };
}

function serverSnapshot(state: PlayerState) {
  return {
    money: state.wallet.balance,
    totalEarned: state.wallet.totalEarned,
    xp: state.wallet.xp,
    stock: Object.entries(state.inventory.ingredients).map(([id, qty]) => ({ id, qty })),
  };
}

export const dbLoadPlayerData = onCall(CALLABLE_OPTIONS, async (request) => {
  const uid = requireUid(request);
  const wasCreated = await ensurePlayer(uid);
  const documents = await loadDocuments(uid);
  assertSupportedSchema(documents.root);
  const player = clientPlayerData(documents);
  player.wasCreated = wasCreated;
  return jsonResponse(player);
});

/** Creates initial state only when absent; it never resets an existing account. */
export const dbCreateNewPlayerData = onCall(CALLABLE_OPTIONS, async (request) => {
  const uid = requireUid(request);
  const username = typeof request.data?.username === "string" ? request.data.username.trim() : "Baker";
  if (username.length < 1 || username.length > 24 || !/^[\p{L}\p{N} _-]+$/u.test(username)) {
    throw new HttpsError("invalid-argument", "Username harus 1–24 karakter huruf, angka, spasi, _ atau -.");
  }
  const wasCreated = await ensurePlayer(uid, username);
  const documents = await loadDocuments(uid);
  assertSupportedSchema(documents.root);
  const player = clientPlayerData(documents);
  player.wasCreated = wasCreated;
  return jsonResponse(player);
});

export const dbUpdateProfile = onCall(CALLABLE_OPTIONS, async (request) => {
  const uid = requireUid(request);
  const username = typeof request.data?.username === "string" ? request.data.username.trim() : "";
  if (username.length < 1 || username.length > 24 || !/^[\p{L}\p{N} _-]+$/u.test(username)) {
    throw new HttpsError("invalid-argument", "Username harus 1–24 karakter huruf, angka, spasi, _ atau -.");
  }
  const expectedRevision = request.data?.expectedProfileRevision;
  if (typeof expectedRevision !== "undefined" && (!Number.isSafeInteger(expectedRevision) || expectedRevision < 0))
    throw new HttpsError("invalid-argument", "Revision profile tidak valid.");
  await ensurePlayer(uid);
  const refs = playerRefs(db, uid);
  await db.runTransaction(async (tx) => {
    const documents = await readPlayerInTransaction(tx, refs);
    assertSupportedSchema(documents.root);
    const currentRevision = nonNegativeInteger(documents.root.profileRevision);
    if (typeof expectedRevision === "number" && expectedRevision !== currentRevision)
      throw new HttpsError("aborted", "Profile berubah pada sesi lain. Muat ulang sebelum menyimpan.");
    const snapshotRef = refs.snapshots.doc(snapshotId());
    tx.create(snapshotRef, { ...snapshotData(documents), reason: "before-profile-update" });
    tx.update(refs.root, { username, profileRevision: currentRevision + 1, updatedAt: FieldValue.serverTimestamp() });
  });
  await pruneSnapshots(uid);
  return jsonResponse(clientPlayerData(await loadDocuments(uid)));
});

/** Save only resumable, non-economic state. Wallet, inventory, recipes and upgrades are server-owned. */
export const dbSavePlayerProgress = onCall(CALLABLE_OPTIONS, async (request) => {
  const uid = requireUid(request);
  const data = record(request.data);
  const requestedScene = typeof data.lastScene === "string" ? data.lastScene.trim() : "";
  const scene = requestedScene || null;
  const position = normalizePosition(data.position);
  const playTime = data.playTimeSeconds;
  const expectedRevision = data.expectedRevision;
  if ((typeof data.lastScene !== "undefined" && typeof data.lastScene !== "string") || requestedScene.length > 80 || (requestedScene && !/^[\w -]+$/.test(requestedScene)) || (data.position != null && !position) ||
      (typeof playTime !== "undefined" && (typeof playTime !== "number" || !Number.isFinite(playTime) || playTime < 0 || playTime > 10_000_000)) ||
      (typeof expectedRevision !== "undefined" && (!Number.isSafeInteger(expectedRevision) || expectedRevision < 0))) {
    throw new HttpsError("invalid-argument", "Data progress tidak valid.");
  }
  await ensurePlayer(uid);
  const refs = playerRefs(db, uid);
  await db.runTransaction(async (tx) => {
    const documents = await readPlayerInTransaction(tx, refs);
    assertSupportedSchema(documents.root);
    if (typeof expectedRevision === "number" && expectedRevision !== nonNegativeInteger(documents.game.revision))
      throw new HttpsError("aborted", "Progress berubah pada sesi lain. Muat ulang sebelum menyimpan.");
    const before = playerState(documents);
    const next = playerState(documents);
    next.progress.lastScene = scene ?? before.progress.lastScene;
    next.progress.position = position ?? before.progress.position;
    next.progress.playTimeSeconds = typeof playTime === "number" ? Math.max(before.progress.playTimeSeconds, playTime) : before.progress.playTimeSeconds;
    const changed = before.progress.lastScene !== next.progress.lastScene || JSON.stringify(before.progress.position) !== JSON.stringify(next.progress.position) || before.progress.playTimeSeconds !== next.progress.playTimeSeconds;
    if (changed) {
      tx.create(refs.snapshots.doc(snapshotId()), { ...snapshotData(documents), reason: "before-progress-update" });
      writePlayerState(tx, refs, documents, next);
    }
  });
  await pruneSnapshots(uid);
  return jsonResponse(clientPlayerData(await loadDocuments(uid)));
});

/** Creates a server-only checkpoint of the current consistent player state. */
export const dbCreatePlayerSnapshot = onCall(CALLABLE_OPTIONS, async (request) => {
  const uid = requireUid(request);
  await ensurePlayer(uid);
  const refs = playerRefs(db, uid);
  const id = snapshotId();
  await db.runTransaction(async (tx) => {
    const documents = await readPlayerInTransaction(tx, refs);
    assertSupportedSchema(documents.root);
    tx.create(refs.snapshots.doc(id), { ...snapshotData(documents), reason: "manual-checkpoint" });
  });
  await pruneSnapshots(uid);
  return { snapshotId: id };
});

/** Restores the latest server-generated checkpoint as a new revision. */
export const dbRecoverPlayerData = onCall(CALLABLE_OPTIONS, async (request) => {
  const uid = requireUid(request);
  await ensurePlayer(uid);
  const refs = playerRefs(db, uid);
  const latest = await refs.snapshots.orderBy("createdAt", "desc").limit(1).get();
  if (latest.empty) throw new HttpsError("failed-precondition", "Belum ada backup pemain untuk dipulihkan.");
  const snapshotRef = latest.docs[0].ref;
  const restoreId = "restore_" + snapshotId();
  await db.runTransaction(async (tx) => {
    const [snapshot, current] = await Promise.all([tx.get(snapshotRef), readPlayerInTransaction(tx, refs)]);
    if (!snapshot.exists) throw new HttpsError("failed-precondition", "Backup pemain sudah tidak tersedia.");
    assertSupportedSchema(current.root);
    const restoredDocs = restoreSnapshotState(snapshot.data(), current, uid);
    writePlayerState(tx, refs, current, playerState(restoredDocs));
    tx.create(refs.receipts.doc(restoreId), {
      actionId: restoreId, type: "restore", status: "applied", payloadHash: "server-snapshot",
      result: { snapshotId: snapshotRef.id }, createdAt: FieldValue.serverTimestamp(),
    });
  });
  await pruneSnapshots(uid);
  return jsonResponse(clientPlayerData(await loadDocuments(uid)));
});

export const dbSubmitActions = onCall(CALLABLE_OPTIONS, async (request) => {
  const uid = requireUid(request);
  const actionsValue = request.data?.actions;
  if (!Array.isArray(actionsValue) || actionsValue.length > 25) {
    throw new HttpsError("invalid-argument", "actions harus berupa array dengan maksimal 25 elemen.");
  }
  const actions = actionsValue.map(parsePendingAction);
  if (actions.some((action) => action == null)) throw new HttpsError("invalid-argument", "Format aksi tidak valid.");
  const refs = playerRefs(db, uid);
  await ensurePlayer(uid);

  const results: ActionResult[] = [];
  for (const action of actions as PendingAction[]) {
    try {
      const result = await db.runTransaction(async (tx) => {
        const receiptRef = refs.receipts.doc(action.actionId);
        const [receiptSnap, documents, configSnap] = await Promise.all([
          tx.get(receiptRef),
          readPlayerInTransaction(tx, refs),
          tx.get(db.collection("gameConfig").doc(CATALOG_DOCUMENT)),
        ]);
        if (receiptSnap.exists) {
          const saved = receiptSnap.get("result") as ActionResult | undefined;
          if (saved) return { ...saved, duplicate: true };
          return { actionId: action.actionId, ok: false, duplicate: true, code: "DUPLICATE", message: "Aksi ini sudah diproses." };
        }
        if (!configSnap.exists || !validEconomyConfig(configSnap.data())) {
          throw new HttpsError("failed-precondition", `Katalog ekonomi gameConfig/${CATALOG_DOCUMENT} belum dikonfigurasi dengan nilai valid.`);
        }
        assertSupportedSchema(documents.root);
        const before = playerState(documents);
        const state = playerState(documents);
        const result = applyAction(state, action, configSnap.data() as EconomyConfig, new Date());
        if (result.ok) {
          tx.create(refs.snapshots.doc(snapshotId()), { ...snapshotData(documents), reason: "before-economy-action" });
          writePlayerState(tx, refs, documents, state);
        }
        tx.create(receiptRef, { actionId: action.actionId, type: action.type, result, createdAt: FieldValue.serverTimestamp() });
        return result;
      });
      results.push(result);
    } catch (error) {
      if (error instanceof HttpsError) throw error;
      logger.error("Action transaction failed", { uid, actionId: action.actionId, error });
      throw new HttpsError("internal", "Aksi tidak dapat diproses. Coba lagi dengan actionId yang sama.");
    }
  }

  const documents = await loadDocuments(uid);
  await pruneSnapshots(uid);
  const state = playerState(documents);
  return { json: JSON.stringify({ results, state: serverSnapshot(state), playerData: clientPlayerData(documents) }) };
});

/** Removes this authenticated user's new Firestore data and legacy RTDB data, then deletes Auth last. */
export const dbDeletePlayerAccount = onCall(CALLABLE_OPTIONS, async (request) => {
  const uid = requireUid(request);
  try {
    const legacyDb = getDatabase();
    await Promise.all([
      legacyDb.ref(`saves/${uid}`).remove(),
      legacyDb.ref(`players/${uid}`).remove(),
      legacyDb.ref(`leaderboard/alltime/${uid}`).remove(),
    ]);
    await db.recursiveDelete(playerRef(uid));
    await getAuth().deleteUser(uid);
    return { ok: true };
  } catch (error) {
    logger.error("Account deletion failed", { uid, error });
    throw new HttpsError("internal", "Penghapusan akun tidak selesai. Hubungi dukungan sebelum mencoba lagi.");
  }
});

