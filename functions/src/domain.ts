export type ActionType =
  | "completeOrder"
  | "buyIngredient"
  | "claimDaily"
  | "produceProduct"
  | "upgradeShop";

export interface PendingAction {
  actionId: string;
  type: string;
  payloadJson: string;
}

export interface PlayerState {
  profile: { username: string };
  wallet: { balance: number; totalEarned: number; xp: number };
  inventory: {
    ingredients: Record<string, number>;
    products: Record<string, number>;
  };
  progress: {
    schemaVersion: number;
    flags: Record<string, boolean>;
    unlockedRecipes: string[];
    lastScene: string;
    position: { x: number; y: number } | null;
    playTimeSeconds: number;
  };
  shopUpgrades: Record<string, number>;
  economy: { lastDailyClaimDate: string | null };
  sync: { revision: number; updatedAtMs: number };
}

export interface EconomyConfig {
  ingredients: Record<string, { packSize: number; buyPrice: number }>;
  products: Record<
    string,
    { sellPrice: number; xpPerUnit: number; recipe: Record<string, number> }
  >;
  dailyReward: number;
  shopUpgrades: Record<
    string,
    { baseCost: number; growthRate: number; maxLevel: number }
  >;
}

export interface ActionResult {
  actionId: string;
  ok: boolean;
  duplicate: boolean;
  code: string;
  message: string;
}

export function makeEmptyPlayer(username = "Baker"): PlayerState {
  return {
    profile: { username },
    wallet: { balance: 0, totalEarned: 0, xp: 0 },
    inventory: { ingredients: {}, products: {} },
    progress: {
      schemaVersion: 1,
      flags: {},
      unlockedRecipes: [],
      lastScene: "",
      position: null,
      playTimeSeconds: 0,
    },
    shopUpgrades: {},
    economy: { lastDailyClaimDate: null },
    sync: { revision: 0, updatedAtMs: 0 },
  };
}

export function parsePendingAction(value: unknown): PendingAction | null {
  if (!value || typeof value !== "object") return null;
  const candidate = value as Record<string, unknown>;
  if (
    typeof candidate.actionId !== "string" ||
    !/^[A-Za-z0-9_-]{8,64}$/.test(candidate.actionId) ||
    typeof candidate.type !== "string" ||
    candidate.type.length > 40 ||
    typeof candidate.payloadJson !== "string" ||
    candidate.payloadJson.length > 2000
  ) return null;
  return {
    actionId: candidate.actionId,
    type: candidate.type,
    payloadJson: candidate.payloadJson,
  };
}

export function validEconomyConfig(value: unknown): value is EconomyConfig {
  if (!isRecord(value)) return false;
  const ingredients = value.ingredients;
  const products = value.products;
  const upgrades = value.shopUpgrades;
  if (!isNonNegativeInteger(value.dailyReward) || !isRecord(ingredients) || !isRecord(products) || !isRecord(upgrades)) return false;
  if (Object.keys(ingredients).length > 500 || Object.keys(products).length > 500 || Object.keys(upgrades).length > 100) return false;
  for (const [id, rawEntry] of Object.entries(ingredients)) {
    if (!validKey(id) || !isRecord(rawEntry)) return false;
    const entry = rawEntry;
    if (!isPositiveInteger(entry.packSize) || !isNonNegativeInteger(entry.buyPrice)) return false;
  }
  for (const [id, rawEntry] of Object.entries(products)) {
    if (!validKey(id) || !isRecord(rawEntry) || !isRecord(rawEntry.recipe)) return false;
    const entry = rawEntry;
    const recipe = entry.recipe;
    if (!isNonNegativeInteger(entry.sellPrice) || !isNonNegativeInteger(entry.xpPerUnit) || Object.keys(recipe).length < 1 || Object.keys(recipe).length > 50) return false;
    for (const [ingredientId, quantity] of Object.entries(recipe)) {
      if (!validKey(ingredientId) || !ingredients[ingredientId] || !isPositiveInteger(quantity)) return false;
    }
  }
  for (const [id, rawEntry] of Object.entries(upgrades)) {
    if (!validKey(id) || !isRecord(rawEntry)) return false;
    const entry = rawEntry;
    if (!isNonNegativeInteger(entry.baseCost) || typeof entry.growthRate !== "number" || !Number.isFinite(entry.growthRate) ||
      entry.growthRate < 1 || entry.growthRate > 10 ||
      !isPositiveInteger(entry.maxLevel) || (entry.maxLevel as number) > 1000) return false;
  }
  return true;
}

export function applyAction(
  state: PlayerState,
  action: PendingAction,
  config: EconomyConfig,
  now: Date,
): ActionResult {
  const payload = parsePayload(action.payloadJson);
  if (!payload) return rejected(action, "INVALID_PAYLOAD", "Payload aksi tidak valid.");

  switch (action.type) {
    case "buyIngredient": return buyIngredient(state, action, payload, config);
    case "completeOrder": return completeOrder(state, action, payload, config);
    case "claimDaily": return claimDaily(state, action, config, now);
    case "produceProduct": return produceProduct(state, action, payload, config);
    case "upgradeShop": return upgradeShop(state, action, payload, config);
    default: return rejected(action, "UNKNOWN_ACTION", "Jenis aksi tidak dikenal.");
  }
}

function buyIngredient(state: PlayerState, action: PendingAction, p: Record<string, unknown>, c: EconomyConfig): ActionResult {
  const id = p.ingredientId;
  const packs = p.packs;
  if (!isCatalogKey(id) || !isPositiveInteger(packs) || packs > 100) return rejected(action, "INVALID_PURCHASE", "Jumlah pembelian tidak valid.");
  const item = c.ingredients[id];
  if (!item) return rejected(action, "UNKNOWN_INGREDIENT", "Bahan tidak tersedia.");
  const cost = item.buyPrice * packs;
  const quantity = item.packSize * packs;
  if (!isSafeMoney(cost) || !isSafeQuantity(quantity)) return rejected(action, "INVALID_CONFIG", "Konfigurasi bahan tidak valid.");
  if (state.wallet.balance < cost) return rejected(action, "INSUFFICIENT_FUNDS", "Uang tidak cukup.");
  state.wallet.balance -= cost;
  addQuantity(state.inventory.ingredients, id, quantity);
  return accepted(action, "Bahan berhasil dibeli.");
}

function completeOrder(state: PlayerState, action: PendingAction, p: Record<string, unknown>, c: EconomyConfig): ActionResult {
  if (typeof p.orderId !== "string" || !/^[A-Za-z0-9_-]{5,61}$/.test(p.orderId) || !Array.isArray(p.lines) || p.lines.length < 1 || p.lines.length > 20) {
    return rejected(action, "INVALID_ORDER", "Pesanan tidak valid.");
  }
  const lines = new Map<string, number>();
  for (const line of p.lines) {
    if (!line || typeof line !== "object") return rejected(action, "INVALID_ORDER", "Baris pesanan tidak valid.");
    const row = line as Record<string, unknown>;
    if (!isCatalogKey(row.id) || !isPositiveInteger(row.qty) || row.qty > 1000) return rejected(action, "INVALID_ORDER", "Kuantitas produk tidak valid.");
    lines.set(row.id, (lines.get(row.id) ?? 0) + row.qty);
  }
  let revenue = 0;
  let xpEarned = 0;
  for (const [id, qty] of lines) {
    const product = c.products[id];
    if (!product) return rejected(action, "UNKNOWN_PRODUCT", "Produk tidak tersedia.");
    if ((state.inventory.products[id] ?? 0) < qty) return rejected(action, "INSUFFICIENT_PRODUCT_STOCK", "Stok produk tidak cukup.");
    revenue += product.sellPrice * qty;
    xpEarned += product.xpPerUnit * qty;
  }
  if (!isSafeMoney(revenue) || !isSafeMoney(state.wallet.balance + revenue) ||
      !isSafeMoney(state.wallet.totalEarned + revenue) || !isSafeQuantity(xpEarned) ||
      !isSafeQuantity(state.wallet.xp + xpEarned)) return rejected(action, "INVALID_CONFIG", "Konfigurasi penjualan tidak valid.");
  for (const [id, qty] of lines) addQuantity(state.inventory.products, id, -qty);
  state.wallet.balance += revenue;
  state.wallet.totalEarned += revenue;
  state.wallet.xp += xpEarned;
  return accepted(action, "Pesanan diselesaikan.");
}

function claimDaily(state: PlayerState, action: PendingAction, c: EconomyConfig, now: Date): ActionResult {
  const day = now.toISOString().slice(0, 10);
  if (state.economy.lastDailyClaimDate === day) return rejected(action, "ALREADY_CLAIMED", "Hadiah hari ini sudah diklaim.");
  if (!isSafeMoney(state.wallet.balance + c.dailyReward) || !isSafeMoney(state.wallet.totalEarned + c.dailyReward)) return rejected(action, "INVALID_CONFIG", "Hadiah harian tidak valid.");
  state.wallet.balance += c.dailyReward;
  state.wallet.totalEarned += c.dailyReward;
  state.economy.lastDailyClaimDate = day;
  return accepted(action, "Hadiah harian diklaim.");
}

function produceProduct(state: PlayerState, action: PendingAction, p: Record<string, unknown>, c: EconomyConfig): ActionResult {
  const id = p.productId;
  const quantity = p.quantity;
  if (!isCatalogKey(id) || !isPositiveInteger(quantity) || quantity > 1000) return rejected(action, "INVALID_PRODUCTION", "Jumlah produksi tidak valid.");
  const product = c.products[id];
  if (!product) return rejected(action, "UNKNOWN_PRODUCT", "Resep produk tidak tersedia.");
  for (const [ingredientId, perUnit] of Object.entries(product.recipe)) {
    const required = perUnit * quantity;
    if (!isSafeQuantity(required) || (state.inventory.ingredients[ingredientId] ?? 0) < required) return rejected(action, "INSUFFICIENT_INGREDIENTS", "Bahan tidak cukup untuk produksi.");
  }
  for (const [ingredientId, perUnit] of Object.entries(product.recipe)) addQuantity(state.inventory.ingredients, ingredientId, -(perUnit * quantity));
  addQuantity(state.inventory.products, id, quantity);
  return accepted(action, "Produk berhasil dibuat.");
}

function upgradeShop(state: PlayerState, action: PendingAction, p: Record<string, unknown>, c: EconomyConfig): ActionResult {
  const id = p.upgradeId;
  if (!isCatalogKey(id)) return rejected(action, "INVALID_UPGRADE", "Upgrade tidak valid.");
  const upgrade = c.shopUpgrades[id];
  if (!upgrade) return rejected(action, "UNKNOWN_UPGRADE", "Upgrade tidak tersedia.");
  const level = state.shopUpgrades[id] ?? 0;
  if (!Number.isSafeInteger(level) || level < 0 || level >= upgrade.maxLevel) return rejected(action, "MAX_LEVEL", "Upgrade sudah mencapai level maksimum.");
  const cost = Math.floor(upgrade.baseCost * Math.pow(upgrade.growthRate, level));
  if (!isSafeMoney(cost)) return rejected(action, "INVALID_CONFIG", "Konfigurasi upgrade tidak valid.");
  if (state.wallet.balance < cost) return rejected(action, "INSUFFICIENT_FUNDS", "Uang tidak cukup.");
  state.wallet.balance -= cost;
  state.shopUpgrades[id] = level + 1;
  return accepted(action, "Upgrade berhasil dibeli.");
}

function parsePayload(json: string): Record<string, unknown> | null {
  try {
    const value: unknown = JSON.parse(json);
    return value && typeof value === "object" && !Array.isArray(value) ? value as Record<string, unknown> : null;
  } catch { return null; }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function addQuantity(target: Record<string, number>, id: string, delta: number): void {
  const next = (target[id] ?? 0) + delta;
  if (!Number.isSafeInteger(next) || next < 0) throw new Error("Invariant quantity violation");
  if (next === 0) delete target[id]; else target[id] = next;
}

function isCatalogKey(value: unknown): value is string { return typeof value === "string" && validKey(value); }
function validKey(value: string): boolean { return /^[A-Za-z0-9_-]{1,64}$/.test(value); }
function isPositiveInteger(value: unknown): value is number { return Number.isSafeInteger(value) && (value as number) > 0; }
function isNonNegativeInteger(value: unknown): value is number { return Number.isSafeInteger(value) && (value as number) >= 0; }
function isSafeMoney(value: number): boolean { return Number.isSafeInteger(value) && value >= 0 && value <= Number.MAX_SAFE_INTEGER; }
function isSafeQuantity(value: number): boolean { return Number.isSafeInteger(value) && value >= 0 && value <= 2_000_000_000; }
function accepted(action: PendingAction, message: string): ActionResult { return { actionId: action.actionId, ok: true, duplicate: false, code: "OK", message }; }
function rejected(action: PendingAction, code: string, message: string): ActionResult { return { actionId: action.actionId, ok: false, duplicate: false, code, message }; }
