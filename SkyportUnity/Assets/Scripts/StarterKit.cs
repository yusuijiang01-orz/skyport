using System;
using UnityEngine;

public partial class Pass
{
    bool GrantStarterKit()
    {
        if (life.starterClaimed) return false;
        if (life.items == null || life.items.stacks == null || life.items.stacks.Count != 0)
        {
            Debug.LogError("Starter kit withheld: unclaimed inventory is not empty.");
            return false;
        }

        string hoeId = "starter-hoe-" + Guid.NewGuid().ToString("N");
        string canId = "starter-can-" + Guid.NewGuid().ToString("N");
        string seedId = "starter-seed-" + Guid.NewGuid().ToString("N");
        ItemState kit = new ItemState();
        ItemError error = kit.TryAdd(new ItemStack
        {
            itemId = ItemIds.Hoe, stackId = hoeId, count = 1, durability = 100, maxDurability = 100
        });
        if (error == ItemError.None) error = kit.TryAdd(new ItemStack
        {
            itemId = ItemIds.WateringCan, stackId = canId, count = 1, durability = 100,
            maxDurability = 100, water = 5, capacity = 5
        });
        if (error == ItemError.None) error = kit.TryAdd(new ItemStack
        {
            itemId = ItemIds.SeedPumpkin, stackId = seedId, count = 3
        });
        if (error == ItemError.None) error = kit.TryBind(0, hoeId);
        if (error == ItemError.None) error = kit.TryBind(1, canId);
        if (error == ItemError.None) error = kit.TryBind(2, seedId);
        if (error != ItemError.None || kit.Validate() != ItemError.None)
        {
            Debug.LogError("Starter kit construction failed: " + error);
            return false;
        }

        life.items = kit;
        life.itemSchema = 1;
        life.starterClaimed = true;
        return true;
    }
}
