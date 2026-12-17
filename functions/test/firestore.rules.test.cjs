const fs = require("node:fs");
const path = require("node:path");
const test = require("node:test");
const { initializeTestEnvironment, assertFails, assertSucceeds } = require("@firebase/rules-unit-testing");
const { collection, doc, getDoc, getDocs, setDoc } = require("firebase/firestore");

const projectId = "demo-matcha-bakery";
let environment;

test.before(async () => {
  const rules = fs.readFileSync(path.resolve(__dirname, "../../firestore.rules"), "utf8");
  environment = await initializeTestEnvironment({ projectId, firestore: { rules } });
});

test.after(async () => {
  if (environment) await environment.cleanup();
});

test.beforeEach(async () => {
  await environment.clearFirestore();
  await environment.withSecurityRulesDisabled(async (context) => {
    await setDoc(doc(context.firestore(), "players/alice"), {
      uid: "alice",
      wallet: { balance: 100, totalEarned: 100, xp: 0 },
      inventory: { ingredients: { matcha_powder: 3 }, products: {} },
    });
    await setDoc(doc(context.firestore(), "gameConfig/theLittleMatchaBakeryV1"), { dailyReward: 10 });
    await setDoc(doc(context.firestore(), "players/alice/receipts/receipt_0001"), { actionId: "receipt_0001" });
  });
});

test("a player can read their own player data but another player cannot", async () => {
  const alice = environment.authenticatedContext("alice").firestore();
  const bob = environment.authenticatedContext("bob").firestore();
  await assertSucceeds(getDoc(doc(alice, "players/alice")));
  await assertFails(getDoc(doc(bob, "players/alice")));
  await assertFails(getDocs(collection(bob, "players/alice/receipts")));
  await assertFails(getDocs(collection(alice, "players")));
});

test("receipt reads are limited to the owner", async () => {
  const alice = environment.authenticatedContext("alice").firestore();
  const bob = environment.authenticatedContext("bob").firestore();
  await assertSucceeds(getDoc(doc(alice, "players/alice/receipts/receipt_0001")));
  await assertFails(getDoc(doc(bob, "players/alice/receipts/receipt_0001")));
});

test("clients cannot create or modify wallet and inventory", async () => {
  const alice = environment.authenticatedContext("alice").firestore();
  await assertFails(setDoc(doc(alice, "players/alice"), { wallet: { balance: 999999 } }));
  await assertFails(setDoc(doc(alice, "players/alice/inventory/matcha_powder"), { qty: 999 }));
});

test("only authenticated clients can read the public catalog and nobody can edit it", async () => {
  const alice = environment.authenticatedContext("alice").firestore();
  const anonymous = environment.unauthenticatedContext().firestore();
  await assertSucceeds(getDoc(doc(alice, "gameConfig/theLittleMatchaBakeryV1")));
  await assertFails(getDoc(doc(anonymous, "gameConfig/theLittleMatchaBakeryV1")));
  await assertFails(setDoc(doc(alice, "gameConfig/theLittleMatchaBakeryV1"), { dailyReward: 999999 }));
});

test("unknown player collections and unauthenticated player reads are denied", async () => {
  const alice = environment.authenticatedContext("alice").firestore();
  const anonymous = environment.unauthenticatedContext().firestore();
  await assertFails(getDoc(doc(alice, "players/alice/private/secret")));
  await assertFails(getDoc(doc(anonymous, "players/alice")));
});
