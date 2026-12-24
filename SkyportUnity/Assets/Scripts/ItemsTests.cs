using System;

public static class ItemsTests
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException("Items QA failed: " + name);
    }

#if ITEMS_DOTNET_QA
    // Standalone field round trip only. Unity builds exercise JsonUtility below.
    static readonly System.Text.Json.JsonSerializerOptions Options =
        new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
    static string Write(ItemState s) => System.Text.Json.JsonSerializer.Serialize(s, Options);
    static ItemState Read(string json) => System.Text.Json.JsonSerializer.Deserialize<ItemState>(json, Options);
#else
    static string Write(ItemState s) => UnityEngine.JsonUtility.ToJson(s);
    static ItemState Read(string json) => UnityEngine.JsonUtility.FromJson<ItemState>(json);
#endif

    static void Reject(ItemState s, Func<ItemError> operation, ItemError expected, string name)
    {
        string before = Write(s);
        Check(operation() == expected && Write(s) == before, name);
    }

    static ItemStack Seed(int count, string id = "s1") =>
        new ItemStack { itemId = ItemIds.SeedWheat, stackId = id, count = count, quality = 2 };

    static ItemStack Tool(string id, bool can = false) =>
        new ItemStack { itemId = can ? ItemIds.WateringCan : ItemIds.Hoe,
            stackId = id, count = 1, durability = 10, maxDurability = 10,
            capacity = can ? 5 : 0, water = can ? 5 : 0 };

    public static void RunAll()
    {
        Stacking();
        ToolsAndSlots();
        Boundaries();
        InvalidStates();
    }

    static void Stacking()
    {
        var s = new ItemState();
        var source = Seed(3);
        Check(s.TryAdd(source) == ItemError.None, "first stack");
        source.count = 99;
        Check(s.TryBind(2, "s1") == ItemError.None && s.TryAdd(Seed(4, "s2")) == ItemError.None &&
            s.stacks.Count == 1 && s.stacks[0].count == 7 && s.stacks[0].stackId == "s1" &&
            s.hotbar.slots[2] == "s1", "copy and merge by item");
        Reject(s, () => s.TryAdd(Seed(int.MaxValue)), ItemError.CountOverflow, "overflow");
        Reject(s, () => s.TryConsume("s1", 8), ItemError.InsufficientCount, "short");
        Reject(s, () => s.TryConsume("s1", 0), ItemError.InvalidCount, "zero debit");
        Reject(s, () => s.TryConsume("gone", 1), ItemError.MissingStack, "missing debit");
        Check(s.TryConsume("s1", 6) == ItemError.None && s.stacks[0].count == 1 &&
            s.hotbar.slots[2] == "s1", "partial debit");
        Check(s.TryConsume("s1", 1) == ItemError.None && s.stacks.Count == 0 &&
            s.hotbar.slots[2] == "" && s.Validate() == ItemError.None, "empty stack unbound");
    }

    static void ToolsAndSlots()
    {
        var s = new ItemState();
        Check(s.TryAdd(Tool("a")) == ItemError.None && s.TryAdd(Tool("b")) == ItemError.None &&
            s.TryAdd(Tool("c", true)) == ItemError.None && s.TryAdd(Seed(9)) == ItemError.None &&
            s.stacks.Count == 4, "separate tools");
        Reject(s, () => s.TryAdd(Tool("a")), ItemError.DuplicateStackId, "duplicate tool");
        Reject(s, () => s.TryAdd(Seed(1, "c")), ItemError.DuplicateStackId, "collision before merge");
        Check(s.TryBind(0, "a") == ItemError.None && s.TryBind(4, "s1") == ItemError.None &&
            s.TryBind(1, "c") == ItemError.None, "bind");
        Reject(s, () => s.TryBind(2, "a"), ItemError.DuplicateReference, "duplicate binding");
        Reject(s, () => s.TryBind(0, "gone"), ItemError.MissingStack, "dangling binding");
        Reject(s, () => s.TrySelect(-1), ItemError.InvalidSlot, "negative selection");
        Reject(s, () => s.TrySwap(0, 5), ItemError.InvalidSlot, "invalid swap");
        Check(s.TrySelect(4) == ItemError.None && s.TrySwap(0, 4) == ItemError.None &&
            s.hotbar.selected == 4 && s.hotbar.slots[4] == "a" && s.hotbar.slots[0] == "s1" &&
            s.stacks[0].count == 1 && s.stacks[1].count == 1 && s.stacks[2].count == 1 &&
            s.stacks[3].count == 9, "swap references only");
        s.hotbar.collapsed = true;
        string json = Write(s);
        ItemState restored = Read(json);
        Check(restored != null && restored.Validate() == ItemError.None && Write(restored) == json &&
            restored.hotbar.collapsed && restored.hotbar.selected == 4 && restored.hotbar.slots[4] == "a" &&
            restored.stacks[2].water == 5 && restored.stacks[2].capacity == 5 &&
            restored.stacks[2].durability == 10 && restored.stacks[2].maxDurability == 10 &&
            restored.stacks[3].quality == 2 && restored.stacks[3].count == 9, "field round trip");
    }

    static void Boundaries()
    {
        var s = new ItemState();
        var t = Tool("can", true);
        t.count = 2;
        Reject(s, () => s.TryAdd(t), ItemError.InvalidCount, "stacked tool");
        t.count = 1;
        foreach (int value in new[] { -1, 11 })
        {
            t.durability = value;
            Reject(s, () => s.TryAdd(t), ItemError.InvalidDurability, "durability range");
        }
        t.durability = 0;
        t.maxDurability = 0;
        Reject(s, () => s.TryAdd(t), ItemError.InvalidDurability, "zero maximum");
        t.maxDurability = 10;
        foreach (int value in new[] { -1, 6 })
        {
            t.water = value;
            Reject(s, () => s.TryAdd(t), ItemError.InvalidWater, "water range");
        }
        t.water = t.capacity = 0;
        Reject(s, () => s.TryAdd(t), ItemError.InvalidWater, "zero capacity");
        t.capacity = 5;
        Check(s.TryAdd(t) == ItemError.None, "empty and worn out");
        var hoe = Tool("hoe");
        hoe.capacity = 1;
        Reject(s, () => s.TryAdd(hoe), ItemError.InvalidWater, "hoe cannot hold water");
        Reject(s, () => s.TryAdd(Seed(0)), ItemError.InvalidCount, "empty goods");
        Reject(s, () => s.TryAdd(Seed(1, " ")), ItemError.InvalidStackId, "blank stack");
    }

    static void InvalidStates()
    {
        var s = new ItemState();
        s.stacks.Add(Tool("a"));
        s.hotbar.slots[0] = s.hotbar.slots[1] = "a";
        Reject(s, () => s.TryConsume("a", 1), ItemError.DuplicateReference, "corrupt bindings");
        s.hotbar.slots[1] = "gone";
        Reject(s, () => s.TryAdd(Seed(1)), ItemError.MissingStack, "corrupt add");
        Reject(s, () => s.TrySelect(2), ItemError.MissingStack, "corrupt select");
        Reject(s, () => s.TrySwap(0, 2), ItemError.MissingStack, "corrupt swap");
        s.hotbar.slots[1] = "";
        s.stacks.Add(Tool("a"));
        Check(s.Validate() == ItemError.DuplicateStackId, "duplicate saved IDs");
        s.stacks[1] = Seed(1);
        s.stacks.Add(Seed(1, "s2"));
        Check(s.Validate() == ItemError.DuplicateStack, "split goods");
        s.stacks[2].itemId = "unknown";
        Check(s.Validate() == ItemError.UnknownItem, "unknown item");
        s.stacks[2] = null;
        Check(s.Validate() == ItemError.InvalidState, "null entry");
        s.stacks.RemoveAt(2);
        s.hotbar.selected = 5;
        Check(s.Validate() == ItemError.InvalidSlot, "bad selection");
        s.hotbar.slots = new string[4];
        Check(s.Validate() == ItemError.InvalidState, "wrong slot count");
        s.hotbar = null;
        Check(s.Validate() == ItemError.InvalidState, "missing hotbar");
    }
}
