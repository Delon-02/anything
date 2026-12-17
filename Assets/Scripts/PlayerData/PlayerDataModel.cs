using System;

namespace MatchaBakery.PlayerData
{
    [Serializable]
    public sealed class PlayerData
    {
        public PlayerProfile profile = new PlayerProfile();
        public PlayerWallet wallet = new PlayerWallet();
        public IngredientStorage ingredientStorage = new IngredientStorage();
        public ProductStock productStock = new ProductStock();
        public RecipeProgress recipeProgress = new RecipeProgress();
        public ShopUpgradeProgress shopUpgrades = new ShopUpgradeProgress();
        public GameProgress gameProgress = new GameProgress();
    }

    [Serializable]
    public sealed class PlayerProfile
    {
        public string uid;
        public string username;
        public long createdAtUtcMs;
        public long updatedAtUtcMs;
        public int schemaVersion;
        public int profileRevision;
        [NonSerialized] public string email; // Auth-owned runtime value; never stored in Firestore or Local JSON.
    }

    [Serializable]
    public sealed class PlayerWallet
    {
        public long balance;
        public long totalEarned;
        public long xp;
        public string currencyCode;
        public string lastDailyClaimDate;
        public int revision;
    }

    [Serializable]
    public sealed class IngredientStorage
    {
        public IngredientCount[] counts = new IngredientCount[0];
        public int revision;

        public int GetCount(string ingredientId)
        {
            if (counts == null || string.IsNullOrEmpty(ingredientId)) return 0;
            foreach (var entry in counts) if (entry != null && entry.id == ingredientId) return entry.count;
            return 0;
        }
    }

    [Serializable]
    public sealed class IngredientCount { public string id; public int count; }

    [Serializable]
    public sealed class ProductStock
    {
        public ProductCount[] counts = new ProductCount[0];
        public int revision;

        public int GetCount(string productId)
        {
            if (counts == null || string.IsNullOrEmpty(productId)) return 0;
            foreach (var entry in counts) if (entry != null && entry.id == productId) return entry.count;
            return 0;
        }
    }

    [Serializable]
    public sealed class ProductCount { public string id; public int count; }

    [Serializable]
    public sealed class RecipeProgress
    {
        public string[] unlockedRecipeIds = new string[0];
        public RecipeProgressEntry[] progress = new RecipeProgressEntry[0];
        public int revision;
    }

    [Serializable]
    public sealed class RecipeProgressEntry
    {
        public string recipeId;
        public RecipeMilestone[] milestones = new RecipeMilestone[0];
    }

    [Serializable]
    public sealed class RecipeMilestone
    {
        public string key;
        public string valueType;
        public string stringValue;
        public double numberValue;
        public bool boolValue;
    }

    [Serializable]
    public sealed class ShopUpgradeProgress
    {
        public ShopUpgradeLevel[] levels = new ShopUpgradeLevel[0];
        public int revision;
    }

    [Serializable]
    public sealed class ShopUpgradeLevel { public string id; public int level; }

    [Serializable]
    public sealed class GameProgress
    {
        public GameFlag[] flags = new GameFlag[0];
        public string lastScene;
        public bool hasPosition;
        public float positionX;
        public float positionY;
        public double playTimeSeconds;
        public int revision;
    }

    [Serializable]
    public sealed class GameFlag { public string key; public bool value; }
}
