using System;
using System.Collections.Generic;

public static class ItemIds
{
    public const string Hoe = "hoe", WateringCan = "watering_can";
    public const string SeedPumpkin = "seed_pumpkin", SeedWheat = "seed_wheat",
        SeedCorn = "seed_corn", SeedRadish = "seed_radish";
    public const string Pumpkin = "pumpkin", Wheat = "wheat", Corn = "corn", Radish = "radish",
        Piglet = "piglet", Citrus = "citrus", Feed = "feed", Fish = "fish",
        Flour = "flour", Bread = "bread";

    public static bool IsTool(string id) => id == Hoe || id == WateringCan;

    public static bool IsKnown(string id)
    {
        switch (id)
        {
            case Hoe: case WateringCan:
            case SeedPumpkin: case SeedWheat: case SeedCorn: case SeedRadish:
            case Pumpkin: case Wheat: case Corn: case Radish:
            case Piglet: case Citrus: case Feed: case Fish: case Flour: case Bread:
                return true;
            default: return false;
        }
    }
}

public enum ItemError
{
    None, InvalidState, UnknownItem, InvalidStackId, DuplicateStackId, DuplicateStack,
    InvalidCount, InvalidQuality, InvalidDurability, InvalidWater, InvalidSlot,
    MissingStack, DuplicateReference, InsufficientCount, CountOverflow
}

[Serializable]
public sealed class ItemStack
{
    public string itemId = "", stackId = "";
    public int count, durability, maxDurability, quality, water, capacity;

    internal ItemStack Copy() => (ItemStack)MemberwiseClone();

    internal ItemError Check()
    {
        if (!ItemIds.IsKnown(itemId)) return ItemError.UnknownItem;
        if (string.IsNullOrWhiteSpace(stackId)) return ItemError.InvalidStackId;
        bool tool = ItemIds.IsTool(itemId);
        if (count <= 0 || (tool && count != 1)) return ItemError.InvalidCount;
        if (quality < 0) return ItemError.InvalidQuality;
        if (durability < 0 || durability > maxDurability ||
            (tool ? maxDurability <= 0 : maxDurability != 0)) return ItemError.InvalidDurability;
        if (water < 0 || water > capacity ||
            (itemId == ItemIds.WateringCan ? capacity <= 0 : capacity != 0)) return ItemError.InvalidWater;
        return ItemError.None;
    }
}

[Serializable]
public sealed class HotbarState
{
    public const int Size = 5;
    public string[] slots = { "", "", "", "", "" };
    public int selected;
    public bool collapsed;
}

// A separate backpack. Shop value is never part of this state.
[Serializable]
public sealed class ItemState
{
    public List<ItemStack> stacks = new List<ItemStack>();
    public HotbarState hotbar = new HotbarState();

    static bool InRange(int slot) => slot >= 0 && slot < HotbarState.Size;

    public ItemError Validate()
    {
        if (stacks == null || hotbar == null || hotbar.slots == null ||
            hotbar.slots.Length != HotbarState.Size) return ItemError.InvalidState;
        if (!InRange(hotbar.selected)) return ItemError.InvalidSlot;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var ordinary = new HashSet<string>(StringComparer.Ordinal);
        foreach (ItemStack stack in stacks)
        {
            if (stack == null) return ItemError.InvalidState;
            ItemError error = stack.Check();
            if (error != ItemError.None) return error;
            if (!ids.Add(stack.stackId)) return ItemError.DuplicateStackId;
            if (!ItemIds.IsTool(stack.itemId) && !ordinary.Add(stack.itemId))
                return ItemError.DuplicateStack;
        }
        var bound = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in hotbar.slots)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (!ids.Contains(id)) return ItemError.MissingStack;
            if (!bound.Add(id)) return ItemError.DuplicateReference;
        }
        return ItemError.None;
    }

    // Caller supplies a stable ID for a new stack. Merging keeps the resident ID and quality.
    public ItemError TryAdd(ItemStack incoming)
    {
        ItemError error = Validate();
        if (error != ItemError.None) return error;
        if (incoming == null) return ItemError.InvalidState;
        error = incoming.Check();
        if (error != ItemError.None) return error;
        ItemStack merge = null;
        foreach (ItemStack stack in stacks)
        {
            bool sameGoods = stack.itemId == incoming.itemId && !ItemIds.IsTool(stack.itemId);
            if (stack.stackId == incoming.stackId && !sameGoods) return ItemError.DuplicateStackId;
            if (sameGoods) merge = stack;
        }
        if (merge == null) stacks.Add(incoming.Copy());
        else
        {
            if (incoming.count > int.MaxValue - merge.count) return ItemError.CountOverflow;
            merge.count += incoming.count;
        }
        return ItemError.None;
    }

    public ItemError TryConsume(string stackId, int count)
    {
        ItemError error = Validate();
        if (error != ItemError.None) return error;
        if (count <= 0) return ItemError.InvalidCount;
        int index = stacks.FindIndex(s => s.stackId == stackId);
        if (index < 0) return ItemError.MissingStack;
        ItemStack stack = stacks[index];
        if (stack.count < count) return ItemError.InsufficientCount;
        if (stack.count == count)
        {
            stacks.RemoveAt(index);
            for (int i = 0; i < HotbarState.Size; i++)
                if (hotbar.slots[i] == stackId) hotbar.slots[i] = "";
        }
        else stack.count -= count;
        return ItemError.None;
    }

    // Empty string clears a binding. Use TrySwap to move an already bound stack.
    public ItemError TryBind(int slot, string stackId)
    {
        ItemError error = Validate();
        if (error != ItemError.None) return error;
        if (!InRange(slot)) return ItemError.InvalidSlot;
        if (stackId == null) return ItemError.InvalidStackId;
        if (stackId.Length != 0)
        {
            if (!stacks.Exists(s => s.stackId == stackId)) return ItemError.MissingStack;
            int current = Array.IndexOf(hotbar.slots, stackId);
            if (current >= 0 && current != slot) return ItemError.DuplicateReference;
        }
        hotbar.slots[slot] = stackId;
        return ItemError.None;
    }

    public ItemError TrySelect(int slot)
    {
        ItemError error = Validate();
        if (error != ItemError.None) return error;
        if (!InRange(slot)) return ItemError.InvalidSlot;
        hotbar.selected = slot;
        return ItemError.None;
    }

    public ItemError TrySwap(int from, int to)
    {
        ItemError error = Validate();
        if (error != ItemError.None) return error;
        if (!InRange(from) || !InRange(to)) return ItemError.InvalidSlot;
        string previous = hotbar.slots[from];
        hotbar.slots[from] = hotbar.slots[to];
        hotbar.slots[to] = previous;
        return ItemError.None;
    }
}
