import { randomUUID } from "node:crypto";
import { CollectionReference, DocumentData, DocumentReference, Firestore, FieldValue, Timestamp, Transaction } from "firebase-admin/firestore";
import { PlayerState } from "./domain";

export interface PlayerRefs {
  root: DocumentReference;
  wallet: DocumentReference;
  ingredients: DocumentReference;
  products: DocumentReference;
  recipes: DocumentReference;
  upgrades: DocumentReference;
  game: DocumentReference;
  receipts: CollectionReference;
  snapshots: CollectionReference;
}

export interface PlayerDocuments {
  root: DocumentData;
  wallet: DocumentData;
  ingredients: DocumentData;
  products: DocumentData;
  recipes: DocumentData;
  upgrades: DocumentData;
  game: DocumentData;
}

export interface ClientPlayerData {
  wasCreated?: boolean;
  profile: { uid: string; username: string; createdAtUtcMs: number; updatedAtUtcMs: number; schemaVersion: number; profileRevision: number };
  wallet: { balance: number; totalEarned: number; xp: number; currencyCode: string; lastDailyClaimDate: string | null; revision: number };
  ingredientStorage: { counts: Array<{ id: string; count: number }>; revision: number };
  productStock: { counts: Array<{ id: string; count: number }>; revision: number };
  recipeProgress: { unlockedRecipeIds: string[]; progress: Array<{ recipeId: string; milestones: Array<{ key: string; valueType: string; stringValue: string; numberValue: number; boolValue: boolean }> }>; revision: number };
  shopUpgrades: { levels: Array<{ id: string; level: number }>; revision: number };
  gameProgress: { flags: Array<{ key: string; value: boolean }>; lastScene: string; hasPosition: boolean; positionX: number; positionY: number; playTimeSeconds: number; revision: number };
}

const nowField = () => FieldValue.serverTimestamp();
const countMap = (value: unknown): Record<string, number> => isRecord(value)
  ? Object.fromEntries(Object.entries(value).filter(([, v]) => Number.isSafeInteger(v) && (v as number) >= 0)) as Record<string, number>
  : {};
const boolMap = (value: unknown): Record<string, boolean> => isRecord(value)
  ? Object.fromEntries(Object.entries(value).filter(([, v]) => typeof v === "boolean")) as Record<string, boolean>
  : {};
const isRecord = (value: unknown): value is Record<string, unknown> => !!value && typeof value === "object" && !Array.isArray(value);
const revision = (doc: DocumentData): number => Number.isSafeInteger(doc.revision) && doc.revision >= 0 ? doc.revision : 0;

export function playerRefs(db: Firestore, uid: string): PlayerRefs {
  const root = db.collection("players").doc(uid);
  const state = root.collection("state");
  return {
    root,
    wallet: state.doc("wallet"),
    ingredients: state.doc("ingredients"),
    products: state.doc("products"),
    recipes: state.doc("recipes"),
    upgrades: state.doc("upgrades"),
    game: state.doc("game"),
    receipts: root.collection("receipts"),
    snapshots: root.collection("snapshots"),
  };
}

/** Initializes missing records only. Existing root and domain values are never reset. */
export async function ensurePlayer(db: Firestore, uid: string, initialUsername = "Baker"): Promise<boolean> {
  const refs = playerRefs(db, uid);
  return db.runTransaction(async (tx) => {
    const [rootSnap, walletSnap, ingredientSnap, productSnap, recipeSnap, upgradeSnap, gameSnap] = await Promise.all([
      tx.get(refs.root), tx.get(refs.wallet), tx.get(refs.ingredients), tx.get(refs.products),
      tx.get(refs.recipes), tx.get(refs.upgrades), tx.get(refs.game),
    ]);
    const legacy = rootSnap.exists ? rootSnap.data() ?? {} : {};
    if (typeof legacy.uid === "string" && legacy.uid !== uid) throw new Error("Player document UID does not match its document path.");
    const profile = isRecord(legacy.profile) ? legacy.profile : {};
    const inventory = isRecord(legacy.inventory) ? legacy.inventory : {};
    const progress = isRecord(legacy.progress) ? legacy.progress : {};
    const legacyWallet = isRecord(legacy.wallet) ? legacy.wallet : {};
    const username = typeof legacy.username === "string" ? legacy.username : typeof profile.username === "string" ? profile.username : initialUsername;
    const migratedWallet = walletSnap.exists ? walletSnap.data() ?? {} : {
      balance: safeInt(legacyWallet.balance), totalEarned: safeInt(legacyWallet.totalEarned), xp: safeInt(legacyWallet.xp),
      currencyCode: "coin", lastDailyClaimDate: typeof (isRecord(legacy.economy) ? legacy.economy.lastDailyClaimDate : null) === "string" ? (legacy.economy as DocumentData).lastDailyClaimDate : null,
      revision: 0, updatedAt: Timestamp.now(),
    };
    const migratedIngredients = ingredientSnap.exists ? ingredientSnap.data() ?? {} : { counts: countMap(inventory.ingredients), revision: 0, updatedAt: Timestamp.now() };
    const migratedProducts = productSnap.exists ? productSnap.data() ?? {} : { counts: countMap(inventory.products), revision: 0, updatedAt: Timestamp.now() };
    const migratedUnlocked: Record<string, boolean> = {};
    if (Array.isArray(progress.unlockedRecipes)) for (const id of progress.unlockedRecipes) if (typeof id === "string") migratedUnlocked[id] = true;
    const migratedRecipes = recipeSnap.exists ? recipeSnap.data() ?? {} : { unlocked: migratedUnlocked, progress: {}, revision: 0, updatedAt: Timestamp.now() };
    const migratedUpgrades = upgradeSnap.exists ? upgradeSnap.data() ?? {} : { levels: countMap(legacy.shopUpgrades), revision: 0, updatedAt: Timestamp.now() };
    const oldPosition = isRecord(progress.position) && typeof progress.position.x === "number" && Number.isFinite(progress.position.x) &&
      typeof progress.position.y === "number" && Number.isFinite(progress.position.y) && Math.abs(progress.position.x) <= 100_000 && Math.abs(progress.position.y) <= 100_000
      ? { x: progress.position.x, y: progress.position.y } : null;
    const migratedGame = gameSnap.exists ? gameSnap.data() ?? {} : {
      flags: boolMap(progress.flags), lastScene: typeof progress.lastScene === "string" ? progress.lastScene : "",
      position: oldPosition, playTimeSeconds: finiteNonNegative(progress.playTimeSeconds), revision: 0, updatedAt: Timestamp.now(),
    };
    const legacyFields = ["profile", "wallet", "inventory", "progress", "shopUpgrades", "economy", "sync", "createdAtMs"];
    const hasLegacyData = rootSnap.exists && legacyFields.some((field) => Object.prototype.hasOwnProperty.call(legacy, field));

    if (!rootSnap.exists) {
      tx.create(refs.root, { uid, username, createdAt: nowField(), updatedAt: nowField(), schemaVersion: 1, profileRevision: 0 });
    } else {
      const update: DocumentData = {};
      if (typeof legacy.uid !== "string") update.uid = uid;
      if (typeof legacy.username !== "string") update.username = username;
      if (!legacy.createdAt) update.createdAt = typeof legacy.createdAtMs === "number" ? Timestamp.fromMillis(legacy.createdAtMs) : nowField();
      if (!Number.isSafeInteger(legacy.schemaVersion)) update.schemaVersion = 1;
      if (!Number.isSafeInteger(legacy.profileRevision)) update.profileRevision = 0;
      if (!legacy.updatedAt) update.updatedAt = nowField();
      if (hasLegacyData) for (const field of legacyFields) update[field] = FieldValue.delete();
      if (Object.keys(update).length) tx.update(refs.root, update);
    }

    if (hasLegacyData) {
      const migrationRoot = { ...legacy, uid, username, schemaVersion: 1 };
      tx.create(refs.snapshots.doc(snapshotId()), {
        schemaVersion: 1, createdAt: Timestamp.now(), reason: "before-schema-migration",
        domains: { root: migrationRoot, wallet: migratedWallet, ingredients: migratedIngredients, products: migratedProducts, recipes: migratedRecipes, upgrades: migratedUpgrades, game: migratedGame },
      });
    }
    if (!walletSnap.exists) tx.create(refs.wallet, migratedWallet);
    if (!ingredientSnap.exists) tx.create(refs.ingredients, migratedIngredients);
    if (!productSnap.exists) tx.create(refs.products, migratedProducts);
    if (!recipeSnap.exists) tx.create(refs.recipes, migratedRecipes);
    if (!upgradeSnap.exists) tx.create(refs.upgrades, migratedUpgrades);
    if (!gameSnap.exists) tx.create(refs.game, migratedGame);
    return !rootSnap.exists;
  });
}

export async function readPlayerInTransaction(tx: Transaction, refs: PlayerRefs): Promise<PlayerDocuments> {
  const [root, wallet, ingredients, products, recipes, upgrades, game] = await Promise.all([
    tx.get(refs.root), tx.get(refs.wallet), tx.get(refs.ingredients), tx.get(refs.products),
    tx.get(refs.recipes), tx.get(refs.upgrades), tx.get(refs.game),
  ]);
  return { root: root.data() ?? {}, wallet: wallet.data() ?? {}, ingredients: ingredients.data() ?? {},
    products: products.data() ?? {}, recipes: recipes.data() ?? {}, upgrades: upgrades.data() ?? {}, game: game.data() ?? {} };
}

function safeInt(value: unknown): number { return Number.isSafeInteger(value) && (value as number) >= 0 ? value as number : 0; }
function finiteNonNegative(value: unknown): number { return typeof value === "number" && Number.isFinite(value) && value >= 0 ? value : 0; }
function timestampMillis(value: unknown): number {
  if (value instanceof Timestamp) return value.toMillis();
  if (value instanceof Date) return value.getTime();
  return typeof value === "number" && Number.isFinite(value) ? value : 0;
}
function entries<T>(value: Record<string, T>, valueName: "count" | "level") {
  return Object.entries(value).sort(([a], [b]) => a.localeCompare(b)).map(([id, v]) => ({ id, [valueName]: v }));
}

export function playerState(d: PlayerDocuments): PlayerState {
  const unlocked = isRecord(d.recipes.unlocked) ? d.recipes.unlocked : {};
  const progress = isRecord(d.game) ? d.game : {};
  return {
    profile: { username: typeof d.root.username === "string" ? d.root.username : "Baker" },
    wallet: { balance: safeInt(d.wallet.balance), totalEarned: safeInt(d.wallet.totalEarned), xp: safeInt(d.wallet.xp) },
    inventory: { ingredients: countMap(d.ingredients.counts), products: countMap(d.products.counts) },
    progress: {
      schemaVersion: safeInt(d.root.schemaVersion) || 1,
      flags: boolMap(progress.flags),
      unlockedRecipes: Object.entries(unlocked).filter(([, v]) => v === true).map(([id]) => id).sort(),
      lastScene: typeof progress.lastScene === "string" ? progress.lastScene : "",
      position: isRecord(progress.position) && typeof progress.position.x === "number" && typeof progress.position.y === "number" ? { x: progress.position.x, y: progress.position.y } : null,
      playTimeSeconds: finiteNonNegative(progress.playTimeSeconds),
    },
    shopUpgrades: countMap(d.upgrades.levels),
    economy: { lastDailyClaimDate: typeof d.wallet.lastDailyClaimDate === "string" ? d.wallet.lastDailyClaimDate : null },
    sync: { revision: Math.max(revision(d.wallet), revision(d.ingredients), revision(d.products), revision(d.recipes), revision(d.upgrades), revision(d.game)), updatedAtMs: timestampMillis(d.root.updatedAt) },
  };
}

export function clientPlayerData(d: PlayerDocuments): ClientPlayerData {
  const state = playerState(d);
  const recipeProgress = isRecord(d.recipes.progress) ? d.recipes.progress : {};
  return {
    profile: {
      uid: typeof d.root.uid === "string" ? d.root.uid : "",
      username: state.profile.username,
      createdAtUtcMs: timestampMillis(d.root.createdAt ?? d.root.createdAtMs),
      updatedAtUtcMs: timestampMillis(d.root.updatedAt),
      schemaVersion: safeInt(d.root.schemaVersion) || 1,
      profileRevision: safeInt(d.root.profileRevision),
    },
    wallet: { ...state.wallet, currencyCode: typeof d.wallet.currencyCode === "string" ? d.wallet.currencyCode : "coin", lastDailyClaimDate: state.economy.lastDailyClaimDate, revision: revision(d.wallet) },
    ingredientStorage: { counts: entries(state.inventory.ingredients, "count"), revision: revision(d.ingredients) },
    productStock: { counts: entries(state.inventory.products, "count"), revision: revision(d.products) },
    recipeProgress: {
      unlockedRecipeIds: state.progress.unlockedRecipes,
      progress: Object.entries(recipeProgress).filter(([id, value]) => /^[A-Za-z0-9_-]{1,64}$/.test(id) && isRecord(value)).map(([recipeId, values]) => ({
        recipeId,
        milestones: Object.entries(values as Record<string, unknown>).filter(([key, value]) => /^[A-Za-z0-9_-]{1,64}$/.test(key) && (typeof value === "string" || typeof value === "boolean" || (typeof value === "number" && Number.isFinite(value)))).map(([key, value]) => ({
          key,
          valueType: typeof value,
          stringValue: typeof value === "string" ? value : "",
          numberValue: typeof value === "number" ? value : 0,
          boolValue: typeof value === "boolean" ? value : false,
        })),
      })),
      revision: revision(d.recipes),
    },
    shopUpgrades: { levels: entries(state.shopUpgrades, "level"), revision: revision(d.upgrades) },
    gameProgress: {
      flags: Object.entries(state.progress.flags).map(([key, value]) => ({ key, value })),
      lastScene: state.progress.lastScene,
      hasPosition: !!state.progress.position,
      positionX: state.progress.position ? state.progress.position.x : 0,
      positionY: state.progress.position ? state.progress.position.y : 0,
      playTimeSeconds: state.progress.playTimeSeconds,
      revision: revision(d.game),
    },
  };
}

export async function loadPlayerDocuments(db: Firestore, uid: string): Promise<PlayerDocuments> {
  await ensurePlayer(db, uid);
  const refs = playerRefs(db, uid);
  const [root, wallet, ingredients, products, recipes, upgrades, game] = await Promise.all([
    refs.root.get(), refs.wallet.get(), refs.ingredients.get(), refs.products.get(), refs.recipes.get(), refs.upgrades.get(), refs.game.get(),
  ]);
  return {
    root: root.data() ?? {}, wallet: wallet.data() ?? {}, ingredients: ingredients.data() ?? {},
    products: products.data() ?? {}, recipes: recipes.data() ?? {}, upgrades: upgrades.data() ?? {}, game: game.data() ?? {},
  };
}

/** Writes only changed trusted-domain state and increments each affected domain revision. */
export function writePlayerState(tx: Transaction, refs: PlayerRefs, before: PlayerDocuments, next: PlayerState): void {
  const old = playerState(before);
  const same = (a: unknown, b: unknown) => JSON.stringify(a) === JSON.stringify(b);
  const timestamp = nowField();
  let anyChanged = false;
  const setChanged = (ref: DocumentReference, changed: boolean, data: DocumentData, oldDoc: DocumentData) => {
    if (!changed) return;
    anyChanged = true;
    tx.set(ref, { ...data, revision: revision(oldDoc) + 1, updatedAt: timestamp });
  };
  setChanged(refs.wallet, !same(old.wallet, next.wallet) || !same(before.wallet.lastDailyClaimDate, next.economy.lastDailyClaimDate), {
    balance: next.wallet.balance, totalEarned: next.wallet.totalEarned, xp: next.wallet.xp, currencyCode: "coin", lastDailyClaimDate: next.economy.lastDailyClaimDate,
  }, before.wallet);
  setChanged(refs.ingredients, !same(old.inventory.ingredients, next.inventory.ingredients), { counts: next.inventory.ingredients }, before.ingredients);
  setChanged(refs.products, !same(old.inventory.products, next.inventory.products), { counts: next.inventory.products }, before.products);
  const unlocks = Object.fromEntries(next.progress.unlockedRecipes.map((id) => [id, true]));
  setChanged(refs.recipes, !same(old.progress.unlockedRecipes, next.progress.unlockedRecipes), { unlocked: unlocks, progress: before.recipes.progress ?? {} }, before.recipes);
  setChanged(refs.upgrades, !same(old.shopUpgrades, next.shopUpgrades), { levels: next.shopUpgrades }, before.upgrades);
  setChanged(refs.game, !same(old.progress.flags, next.progress.flags) || old.progress.lastScene !== next.progress.lastScene || !same(old.progress.position, next.progress.position) || old.progress.playTimeSeconds !== next.progress.playTimeSeconds, {
    flags: next.progress.flags, lastScene: next.progress.lastScene, position: next.progress.position, playTimeSeconds: next.progress.playTimeSeconds,
  }, before.game);
  if (anyChanged) tx.update(refs.root, { updatedAt: timestamp });
}

export function snapshotData(d: PlayerDocuments): DocumentData {
  return {
    schemaVersion: safeInt(d.root.schemaVersion) || 1,
    createdAt: nowField(),
    domains: { root: d.root, wallet: d.wallet, ingredients: d.ingredients, products: d.products, recipes: d.recipes, upgrades: d.upgrades, game: d.game },
  };
}

export function snapshotId(): string { return randomUUID().replace(/-/g, ""); }

export function restoreSnapshotState(raw: unknown, current: PlayerDocuments, uid: string): PlayerDocuments {
  const snapshot = isRecord(raw) && isRecord(raw.domains) ? raw.domains : null;
  if (!snapshot) throw new Error("Snapshot tidak valid.");
  const root = isRecord(snapshot.root) ? snapshot.root : {};
  if (root.uid !== uid) throw new Error("UID snapshot tidak cocok.");
  return {
    root: { ...current.root, username: typeof root.username === "string" ? root.username : current.root.username, schemaVersion: 1 },
    wallet: isRecord(snapshot.wallet) ? snapshot.wallet : current.wallet,
    ingredients: isRecord(snapshot.ingredients) ? snapshot.ingredients : current.ingredients,
    products: isRecord(snapshot.products) ? snapshot.products : current.products,
    recipes: isRecord(snapshot.recipes) ? snapshot.recipes : current.recipes,
    upgrades: isRecord(snapshot.upgrades) ? snapshot.upgrades : current.upgrades,
    game: isRecord(snapshot.game) ? snapshot.game : current.game,
  };
}
