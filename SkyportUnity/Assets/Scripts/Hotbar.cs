using UnityEngine;
using static Form;

public partial class Pass
{
    int hotbarFinger = -1;
    Rect HotbarRect => new Rect((W - 326) * .5f, Ht - 132, 326, 60);
    Rect HotbarSlotRect(int slot) => new Rect(HotbarRect.x + slot * 62, HotbarRect.y, 58, 60);

    int HotbarHit(Vector2 screenPoint)
    {
        if (MineFocused || page != 0 || inspect || life?.items?.hotbar == null) return -1;
        Vector2 p = MapTouch(screenPoint);
        Rect row = HotbarRect;
        if (new Rect(row.x - 51, row.y + 5, 45, 50).Contains(p)) return -2;
        if (life.items.hotbar.collapsed) return -1;
        if (!row.Contains(p)) return -1;
        int slot = Mathf.FloorToInt((p.x - row.x) / 62f);
        return slot >= 0 && slot < HotbarState.Size && HotbarSlotRect(slot).Contains(p) ? slot : -1;
    }

    int pressedSlot=-1;
    float pressedTime;
    bool detail;
    void SlotPointer(int finger,Vector2 pos,bool down,bool up,bool cancel){
        int slot=HotbarHit(pos);
        if(down&&slot>=0&&hotbarFinger==-1){
            hotbarFinger=finger;pressedSlot=slot;pressedTime=Time.unscaledTime;detail=false;
        }
        if(hotbarFinger!=finger)return;
        if(cancel){hotbarFinger=-1;return;}
        if(!detail&&Time.unscaledTime-pressedTime>=.45f&&slot==pressedSlot){
            detail=true;
            string key=life.items.hotbar.slots[slot];
            var item=life.items.stacks.Find(s=>s.stackId==key);
            if(item!=null)Talk(HotbarName(key)+(item.capacity>0?" · 水量 "+item.water+"/"+item.capacity:"")+(item.maxDurability>0?" · 耐久 "+item.durability:" · 农田播种"));
        }
        if(!up)return;
        hotbarFinger=-1;
        if(slot<0)return;
        if(slot!=pressedSlot)life.items.TrySwap(pressedSlot,slot);
        else if(!detail)life.items.TrySelect(slot);
        Persist();
    }
    void HotbarInput()
    {
        if (MineFocused || page != 0 || inspect || life?.items?.hotbar == null) return;
        if(Input.touchCount==0&&Time.unscaledTime>=touchUntil)
            SlotPointer(-5,Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),false);
        for (int i = 0; i < HotbarState.Size; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) && life.items.TrySelect(i) == ItemError.None) Persist();
    }

    void DrawHotbar()
    {
        if (life?.items?.hotbar == null) return;
        HotbarState bar = life.items.hotbar;
        float left = (W - 326) * .5f;
        float top = Ht - 132;
        if (Btn(left - 51, top + 5, 45, 50, bar.collapsed ? ">" : "<") && Time.unscaledTime >= touchUntil)
        {
            bar.collapsed = !bar.collapsed;
            Persist();
        }
        if (bar.collapsed)
        {
            string selected = bar.selected >= 0 && bar.selected < HotbarState.Size ? bar.slots[bar.selected] : "";
            string title = string.IsNullOrEmpty(selected) ? "空" : HotbarName(selected);
            if (Btn(left, top + 5, 202, 50, (bar.selected + 1) + "  ·  " + title, true)) bar.collapsed = false;
            return;
        }
        Box(new Rect(left - 8, top - 6, 342, 72), new Color(.015f, .045f, .075f, .66f), 13);
        for (int i = 0; i < HotbarState.Size; i++)
        {
            string reference = bar.slots != null && i < bar.slots.Length ? bar.slots[i] : "";
            string name = string.IsNullOrEmpty(reference) ? "空" : HotbarName(reference);
            Rect slot = HotbarSlotRect(i);
            bool active = bar.selected == i;
            Box(slot, active ? Hex(0x147974) : Hex(0x253f55), 8);
            Box(slot, active ? mint : new Color(.71f,.91f,.93f,.35f), 8, 1.5f);
            Text((i+1).ToString(),slot.x,slot.y+14,14,active?mint:cream,true,slot.width);
            Text(name,slot.x,slot.y+39,name.Length>3?14:17,Color.white,true,slot.width);
        }
    }

    string HotbarName(string reference)
    {
        if (life?.items?.stacks == null) return "无效";
        ItemStack stack = life.items.stacks.Find(s => s != null && s.stackId == reference);
        if (stack == null) return "无效";
        string name = stack.itemId switch
        {
            ItemIds.Hoe => "锄镰", ItemIds.WateringCan => "水壶",
            ItemIds.SeedPumpkin => "瓜种", ItemIds.SeedWheat => "小麦种",
            ItemIds.SeedCorn => "玉米种", ItemIds.SeedRadish => "萝卜种",
            ItemIds.Pumpkin => "南瓜", ItemIds.Wheat => "小麦",
            ItemIds.Corn => "玉米", ItemIds.Radish => "萝卜",
            ItemIds.Piglet => "仔猪", ItemIds.Citrus => "柑橘",
            ItemIds.Feed => "饲料", ItemIds.Fish => "鱼",
            ItemIds.Flour => "面粉", ItemIds.Bread => "面包",
            _ => "物品"
        };
        return stack.count > 1 ? name + "×" + stack.count : name;
    }
}
