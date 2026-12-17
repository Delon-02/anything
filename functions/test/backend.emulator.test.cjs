const test = require("node:test");
const assert = require("node:assert/strict");
const { initializeApp: initializeClientApp, deleteApp: deleteClientApp } = require("firebase/app");
const {
  connectAuthEmulator,
  getAuth,
  signInAnonymously,
  deleteUser,
} = require("firebase/auth");
const {
  connectFirestoreEmulator,
  doc,
  getDoc,
  getFirestore: getClientFirestore,
  setDoc,
} = require("firebase/firestore");
const {
  connectFunctionsEmulator,
  getFunctions,
  httpsCallable,
} = require("firebase/functions");
const { initializeApp: initializeAdminApp, deleteApp: deleteAdminApp } = require("firebase-admin/app");
const { getAuth: getAdminAuth } = require("firebase-admin/auth");
const { getDatabase: getAdminDatabase } = require("firebase-admin/database");
const { getFirestore: getAdminFirestore } = require("firebase-admin/firestore");

const projectId = "demo-matcha-bakery";
let clientApp;
let secondClientApp;
let adminApp;
let auth;
let secondAuth;
let adminAuth;
let clientFirestore;
let secondFirestore;
let adminFirestore;
let adminDatabase;
let functions;
let secondFunctions;
let primaryUser;
let secondUser;

const catalog = {
  ingredients: { matcha_powder: { packSize: 3, buyPrice: 10 } },
  products: { matcha_latte: { sellPrice: 25, xpPerUnit: 2, recipe: { matcha_powder: 1 } } },
  dailyReward: 40,
  shopUpgrades: { shelf: { baseCost: 20, growthRate: 2, maxLevel: 3 } },
};

function uniqueId(label) {
  return `${label}_${Date.now()}_${Math.random().toString(36).slice(2, 10)}`;
}

function action(type, payload, actionId = uniqueId("action")) {
  return { actionId, type, payloadJson: JSON.stringify(payload) };
}

async function submit(...actions) {
  const response = await call("dbSubmitActions")({ actions });
  return JSON.parse(response.data.json);
}

function call(name) {
  return httpsCallable(functions, name);
}

test.before(async () => {
  process.env.FIRESTORE_EMULATOR_HOST = "127.0.0.1:8080";
  process.env.FIREBASE_AUTH_EMULATOR_HOST = "127.0.0.1:9099";
  process.env.FIREBASE_DATABASE_EMULATOR_HOST = "127.0.0.1:9000";
  process.env.GCLOUD_PROJECT = projectId;

  adminApp = initializeAdminApp({
    projectId,
    databaseURL: `https://${projectId}-default-rtdb.firebaseio.com`,
  }, "validation-admin");
  adminAuth = getAdminAuth(adminApp);
  adminFirestore = getAdminFirestore(adminApp);
  adminDatabase = getAdminDatabase(adminApp);
  await adminFirestore.doc("gameConfig/theLittleMatchaBakeryV1").set(catalog);

  clientApp = initializeClientApp({
    apiKey: "demo-api-key",
    appId: "1:123456789:web:validation",
    projectId,
  }, "validation-client");
  auth = getAuth(clientApp);
  connectAuthEmulator(auth, "http://127.0.0.1:9099", { disableWarnings: true });
  clientFirestore = getClientFirestore(clientApp);
  connectFirestoreEmulator(clientFirestore, "127.0.0.1", 8080);
  functions = getFunctions(clientApp, "asia-southeast1");
  connectFunctionsEmulator(functions, "127.0.0.1", 5001);
  primaryUser = (await signInAnonymously(auth)).user;

  secondClientApp = initializeClientApp({
    apiKey: "demo-api-key",
    appId: "1:123456789:web:validation-second",
    projectId,
  }, "validation-second-client");
  secondAuth = getAuth(secondClientApp);
  connectAuthEmulator(secondAuth, "http://127.0.0.1:9099", { disableWarnings: true });
  secondFirestore = getClientFirestore(secondClientApp);
  connectFirestoreEmulator(secondFirestore, "127.0.0.1", 8080);
  secondFunctions = getFunctions(secondClientApp, "asia-southeast1");
  connectFunctionsEmulator(secondFunctions, "127.0.0.1", 5001);
  secondUser = (await signInAnonymously(secondAuth)).user;
});

test.after(async () => {
  try {
    if (secondUser && secondAuth.currentUser?.uid === secondUser.uid) await deleteUser(secondUser);
  } catch { /* The isolated Auth emulator is cleared after the test command. */ }
  try { await adminFirestore.recursiveDelete(adminFirestore.collection("players").doc(primaryUser.uid)); } catch { }
  try { await adminFirestore.recursiveDelete(adminFirestore.collection("players").doc(secondUser.uid)); } catch { }
  try { await adminFirestore.doc("gameConfig/theLittleMatchaBakeryV1").delete(); } catch { }
  try { await deleteClientApp(clientApp); } catch { }
  try { await deleteClientApp(secondClientApp); } catch { }
  try { await deleteAdminApp(adminApp); } catch { }
});

test("create/load and profile callables preserve the authenticated UID player data", async () => {
  const create = await call("dbCreateNewPlayerData")({ username: "First Baker" });
  const player = JSON.parse(create.data.json);
  assert.equal(player.wasCreated, true);
  assert.equal(player.profile.uid, primaryUser.uid);
  assert.equal(player.profile.username, "First Baker");
  assert.equal(player.wallet.balance, 0);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}`).get()).exists, true);

  const load = await call("dbLoadPlayerData")({});
  const loaded = JSON.parse(load.data.json);
  assert.equal(loaded.wasCreated, false);
  assert.equal(loaded.profile.uid, primaryUser.uid);
  assert.equal(loaded.profile.username, "First Baker");
  assert.equal((await adminFirestore.collection("players").get()).docs.length, 1);

  const profile = await call("dbUpdateProfile")({ username: "Matcha Baker" });
  assert.equal(JSON.parse(profile.data.json).profile.username, "Matcha Baker");
  await assert.rejects(call("dbUpdateProfile")({ username: "  " }), { code: "functions/invalid-argument" });
});

test("progress callable accepts bounded resume data and rejects invalid coordinates", async () => {
  const result = await call("dbSavePlayerProgress")({
    lastScene: "Bakery",
    position: { x: 2.5, y: -4 },
    playTimeSeconds: 12.5,
    wallet: { balance: 999999 },
  });
  const player = JSON.parse(result.data.json);
  assert.equal(player.gameProgress.lastScene, "Bakery");
  assert.equal(player.gameProgress.hasPosition, true);
  assert.equal(player.gameProgress.positionX, 2.5);
  assert.equal(player.gameProgress.positionY, -4);
  assert.equal(player.wallet.balance, 0);
  await assert.rejects(call("dbSavePlayerProgress")({
    lastScene: "Bakery",
    position: { x: 1_000_001, y: 0 },
    playTimeSeconds: 13,
  }), { code: "functions/invalid-argument" });

  await adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`).update({ balance: 1000 });
});

test("snapshot recovery restores the caller's previous state without crossing UIDs", async () => {
  const walletRef = adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`);
  await walletRef.update({ balance: 100 });
  const checkpoint = await call("dbCreatePlayerSnapshot")({});
  assert.equal(checkpoint.data.snapshotId.length > 0, true);

  const result = await submit(action("buyIngredient", { ingredientId: "matcha_powder", packs: 1 }));
  assert.equal(result.results[0].ok, true);
  assert.equal((await walletRef.get()).get("balance"), 90);

  const restored = await call("dbRecoverPlayerData")({});
  assert.equal(JSON.parse(restored.data.json).wallet.balance, 100);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}/state/ingredients`).get()).get("counts.matcha_powder") ?? 0, 0);

  await adminFirestore.doc(`players/${secondUser.uid}`).set({
    uid: secondUser.uid,
    createdAtMs: Date.now(),
    profile: { username: "Legacy Baker" },
    wallet: { balance: 55, totalEarned: 70, xp: 2 },
    inventory: { ingredients: { flour: 4 }, products: {} },
    progress: { schemaVersion: 1, flags: { tutorial: true }, unlockedRecipes: ["croissant"], lastScene: "Bakery", position: { x: 3, y: 4 }, playTimeSeconds: 20 },
    shopUpgrades: { shelf: 1 },
    economy: { lastDailyClaimDate: "2026-12-01" },
    sync: { revision: 4, updatedAtMs: Date.now() },
  });
  const migratedResponse = await httpsCallable(secondFunctions, "dbLoadPlayerData")({});
  const migrated = JSON.parse(migratedResponse.data.json);
  assert.equal(migrated.profile.uid, secondUser.uid);
  assert.equal(migrated.profile.username, "Legacy Baker");
  assert.equal(migrated.wallet.balance, 55);
  assert.equal(migrated.ingredientStorage.counts[0].count, 4);
  assert.equal(migrated.recipeProgress.unlockedRecipeIds[0], "croissant");
  assert.equal((await adminFirestore.doc(`players/${secondUser.uid}/state/wallet`).get()).get("balance"), 55);
  const migratedRoot = await adminFirestore.doc(`players/${secondUser.uid}`).get();
  assert.equal(migratedRoot.get("wallet"), undefined);
  assert.equal(migratedRoot.get("inventory"), undefined);
  const backup = await adminFirestore.collection(`players/${secondUser.uid}/snapshots`).get();
  assert.equal(backup.docs.some((entry) => entry.get("reason") === "before-schema-migration"), true);
});

test("economic callables transact purchase, production, sale, upgrade, and daily reward", async () => {
  await adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`).update({ balance: 1000, lastDailyClaimDate: null });
  const purchase = action("buyIngredient", { ingredientId: "matcha_powder", packs: 2 });
  assert.equal((await submit(purchase)).results[0].ok, true);
  let snap = await adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`).get();
  assert.equal(snap.get("balance"), 980);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}/state/ingredients`).get()).get("counts.matcha_powder"), 6);

  assert.equal((await submit(action("produceProduct", { productId: "matcha_latte", quantity: 2 }))).results[0].ok, true);
  assert.equal((await submit(action("completeOrder", {
    orderId: uniqueId("order"),
    lines: [{ id: "matcha_latte", qty: 2 }],
  }))).results[0].ok, true);
  assert.equal((await submit(action("upgradeShop", { upgradeId: "shelf" }))).results[0].ok, true);
  const daily = action("claimDaily", {});
  assert.equal((await submit(daily)).results[0].ok, true);

  snap = await adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`).get();
  assert.equal(snap.get("balance"), 1050);
  assert.equal(snap.get("totalEarned"), 90);
  assert.equal(snap.get("xp"), 4);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}/state/ingredients`).get()).get("counts.matcha_powder"), 4);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}/state/products`).get()).get("counts.matcha_latte"), undefined);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}/state/upgrades`).get()).get("levels.shelf"), 1);

  const duplicate = (await submit(daily)).results[0];
  assert.equal(duplicate.ok, true);
  assert.equal(duplicate.duplicate, true);
  const newDailyAction = (await submit(action("claimDaily", {}))).results[0];
  assert.equal(newDailyAction.ok, false);
  assert.equal(newDailyAction.code, "ALREADY_CLAIMED");
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`).get()).get("balance"), 1050);
});

test("concurrent buys cannot overspend and only one daily claim is credited", async () => {
  await adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`).update({
    balance: 10,
    lastDailyClaimDate: "2000-01-01",
  });
  const purchases = await Promise.all([
    submit(action("buyIngredient", { ingredientId: "matcha_powder", packs: 1 })),
    submit(action("buyIngredient", { ingredientId: "matcha_powder", packs: 1 })),
  ]);
  const purchaseResults = purchases.flatMap((response) => response.results);
  assert.equal(purchaseResults.filter((result) => result.ok).length, 1);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`).get()).get("balance"), 0);

  const claims = await Promise.all([
    submit(action("claimDaily", {})),
    submit(action("claimDaily", {})),
  ]);
  const claimResults = claims.flatMap((response) => response.results);
  assert.equal(claimResults.filter((result) => result.ok).length, 1);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}/state/wallet`).get()).get("balance"), 40);
});

test("Firestore rules isolate player reads and deny direct economy writes", async () => {
  const primaryDoc = doc(clientFirestore, `players/${primaryUser.uid}`);
  assert.equal((await getDoc(primaryDoc)).exists(), true);
  await assert.rejects(getDoc(doc(secondFirestore, `players/${primaryUser.uid}`)));
  await assert.rejects(setDoc(primaryDoc, { wallet: { balance: 999999 } }));
  assert.equal((await getDoc(doc(secondFirestore, `players/${secondUser.uid}`))).exists(), false);
});

test("delete callable only removes the authenticated test account and its test data", async () => {
  await adminDatabase.ref(`saves/${primaryUser.uid}`).set({ test: true });
  await adminDatabase.ref(`players/${primaryUser.uid}`).set({ test: true });
  const response = await call("dbDeletePlayerAccount")({});
  assert.equal(response.data.ok, true);
  assert.equal((await adminFirestore.doc(`players/${primaryUser.uid}`).get()).exists, false);
  await assert.rejects(adminAuth.getUser(primaryUser.uid));
  assert.equal((await adminDatabase.ref(`saves/${primaryUser.uid}`).get()).exists(), false);
  assert.equal((await adminDatabase.ref(`players/${primaryUser.uid}`).get()).exists(), false);
  assert.equal((await adminAuth.getUser(secondUser.uid)).uid, secondUser.uid);
});
