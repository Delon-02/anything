const test = require("node:test");
const assert = require("node:assert/strict");
const { applyAction, makeEmptyPlayer, parsePendingAction, validEconomyConfig } = require("../src/domain.ts");

const config = {
  ingredients: { matcha_powder: { packSize: 3, buyPrice: 10 } },
  products: {
    matcha_latte: { sellPrice: 25, xpPerUnit: 2, recipe: { matcha_powder: 1 } },
  },
  dailyReward: 40,
  shopUpgrades: { shelf: { baseCost: 20, growthRate: 2, maxLevel: 3 } },
};

function action(type, payload, actionId = "action_0001") {
  return { actionId, type, payloadJson: JSON.stringify(payload) };
}

test("economy config rejects invalid prices and accepts complete test catalog", () => {
  assert.equal(validEconomyConfig(config), true);
  assert.equal(validEconomyConfig({ ...config, dailyReward: -1 }), false);
  assert.equal(validEconomyConfig({ ...config, ingredients: 42 }), false);
  assert.equal(validEconomyConfig({ ...config, products: [] }), false);
  assert.equal(validEconomyConfig({
    ...config,
    products: { item: { sellPrice: 1, xpPerUnit: 0, recipe: { missing_ingredient: 1 } } },
  }), false);
});

test("ingredient purchase debits wallet and adds server-priced stock", () => {
  const state = makeEmptyPlayer();
  state.wallet.balance = 50;
  const result = applyAction(state, action("buyIngredient", { ingredientId: "matcha_powder", packs: 2 }), config, new Date("2026-12-17T00:00:00Z"));
  assert.equal(result.ok, true);
  assert.equal(state.wallet.balance, 30);
  assert.equal(state.inventory.ingredients.matcha_powder, 6);
});

test("purchase with insufficient funds changes no economy data", () => {
  const state = makeEmptyPlayer();
  state.wallet.balance = 5;
  const result = applyAction(state, action("buyIngredient", { ingredientId: "matcha_powder", packs: 1 }), config, new Date());
  assert.equal(result.code, "INSUFFICIENT_FUNDS");
  assert.equal(state.wallet.balance, 5);
  assert.deepEqual(state.inventory.ingredients, {});
});

test("production consumes ingredients and sale atomically consumes product stock", () => {
  const state = makeEmptyPlayer();
  state.inventory.ingredients.matcha_powder = 3;
  assert.equal(applyAction(state, action("produceProduct", { productId: "matcha_latte", quantity: 2 }), config, new Date()).ok, true);
  assert.equal(state.inventory.ingredients.matcha_powder, 1);
  assert.equal(state.inventory.products.matcha_latte, 2);
  assert.equal(applyAction(state, action("completeOrder", {
    orderId: "order_0001", lines: [{ id: "matcha_latte", qty: 2 }], completedAtMs: 0,
  }), config, new Date()).ok, true);
  assert.equal(state.inventory.products.matcha_latte, undefined);
  assert.equal(state.wallet.balance, 50);
  assert.equal(state.wallet.totalEarned, 50);
  assert.equal(state.wallet.xp, 4);
});

test("daily reward is one claim per UTC date", () => {
  const state = makeEmptyPlayer();
  const now = new Date("2026-12-17T08:00:00Z");
  assert.equal(applyAction(state, action("claimDaily", {}), config, now).ok, true);
  const second = applyAction(state, action("claimDaily", {}, "action_0002"), config, new Date("2026-12-17T22:00:00Z"));
  assert.equal(second.code, "ALREADY_CLAIMED");
  assert.equal(state.wallet.balance, 40);
});

test("shop upgrade charges server-configured price and increments one level", () => {
  const state = makeEmptyPlayer();
  state.wallet.balance = 40;
  const result = applyAction(state, action("upgradeShop", { upgradeId: "shelf" }), config, new Date());
  assert.equal(result.ok, true);
  assert.equal(state.wallet.balance, 20);
  assert.equal(state.shopUpgrades.shelf, 1);
});

test("sale without product stock is rejected without changing wallet", () => {
  const state = makeEmptyPlayer();
  const result = applyAction(state, action("completeOrder", {
    orderId: "order_0002", lines: [{ id: "matcha_latte", qty: 1 }],
  }), config, new Date());
  assert.equal(result.code, "INSUFFICIENT_PRODUCT_STOCK");
  assert.equal(state.wallet.balance, 0);
  assert.deepEqual(state.inventory.products, {});
});

test("action IDs and payload size are validated", () => {
  assert.equal(parsePendingAction({ actionId: "short", type: "claimDaily", payloadJson: "{}" }), null);
  assert.equal(parsePendingAction({ actionId: "action_0001", type: "claimDaily", payloadJson: "x".repeat(2001) }), null);
});
