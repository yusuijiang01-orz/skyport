using UnityEngine;
using static Form;

public partial class Pass
{
    int hotbarFinger = -1;
    // Keep the last slot out of the roll target on narrower displays.
    bool HasShortcuts=>life?.items?.hotbar?.slots!=null&&!WorkingHere&&System.Array.Exists(life.items.hotbar.slots,k=>!string.IsNullOrEmpty(k));
    float SlotPitch => Handheld?Mathf.Clamp((W*.5f-391)/2.5f,60,82):56;
    Rect HotbarRect => !HasShortcuts?Rect.zero:new Rect((W-SlotPitch*HotbarState.Size)*.5f,Ht-(Handheld?148:80),SlotPitch*HotbarState.Size,Handheld?78:55);
    Rect HotbarSlotRect(int slot) => new Rect(HotbarRect.x+slot*SlotPitch,HotbarRect.y,SlotPitch-3,HotbarRect.height);

    int HotbarHit(Vector2 screenPoint)
    {
        if (MineFocused || page != 0 || inspect || !HasShortcuts) return -1;
        Vector2 p = MapTouch(screenPoint);
        Rect row = HotbarRect;
        if (new Rect(row.x - 51, row.y + 5, 45, 50).Contains(p)) return -2;
        if (life.items.hotbar.collapsed) return -1;
        if (!row.Contains(p)) return -1;
        int slot = Mathf.FloorToInt((p.x - row.x) / SlotPitch);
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
        if (MineFocused || page != 0 || inspect || !HasShortcuts) return;
        if(Input.touchCount==0&&Time.unscaledTime>=touchUntil)
            SlotPointer(-5,Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),false);
        for (int i = 0; i < HotbarState.Size; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) && life.items.TrySelect(i) == ItemError.None) Persist();
    }

    void DrawHotbar()
    {
        if (!HasShortcuts) return;
        HotbarState bar = life.items.hotbar;
        Rect row=HotbarRect;
        Rect toggle=new Rect(row.x-51,row.y+5,45,50);
        Box(new Rect(toggle.center.x-14,toggle.center.y-14,28,28),night,14);
        Text(bar.collapsed?">":"<",toggle.x,toggle.center.y,20,cream,true,toggle.width);
        if(GUI.Button(toggle,"",GUIStyle.none)&&Time.unscaledTime>=touchUntil){
            bar.collapsed=!bar.collapsed;Cue(1);Persist();
        }
        if(bar.collapsed){
            string selected=bar.selected>=0&&bar.selected<HotbarState.Size?bar.slots[bar.selected]:"";
            string title=string.IsNullOrEmpty(selected)?"空":HotbarName(selected);
            if(Btn(row.x,row.y+5,202,50,(bar.selected+1)+"  ·  "+title,true))bar.collapsed=false;
            return;
        }
        Box(new Rect(row.x-5,row.y-4,row.width+7,row.height+8),new Color(.02f,.045f,.05f,.60f),7);
        for(int i=0;i<HotbarState.Size;i++){
            string key=bar.slots!=null&&i<bar.slots.Length?bar.slots[i]:"";
            var item=string.IsNullOrEmpty(key)?null:life.items.stacks?.Find(stack=>stack!=null&&stack.stackId==key);
            Rect slot=HotbarSlotRect(i);
            bool active=bar.selected==i;
            if(active)Box(slot,new Color(.22f,.36f,.31f,.8f),4);
            Box(slot,active?brass:new Color(1,.95f,.8f,.22f),4,active?1.7f:1);
            if(active)Box(new Rect(slot.x+6,slot.yMax-2,slot.width-12,2.5f),cream,1);
            if(item==null)AtlasGem(slot.center.x,slot.center.y,2,enamel);
            if(item!=null){
                Trim icon=item.itemId switch{
                    ItemIds.Hoe=>Trim.Hoe,ItemIds.WateringCan=>Trim.Water,ItemIds.SeedPumpkin=>Trim.Seed,_=>Trim.Empty
                };
                if(icon!=Trim.Empty){
                    Emblem(icon,slot.center.x,slot.center.y+4,Mathf.Min(slot.width-11,58));
                    if(item.count>1){
                        Box(new Rect(slot.xMax-34,slot.yMax-26,32,22),night,9);
                        Text("×"+item.count,slot.xMax-35,slot.yMax-16,16,cream,true,34);
                    }
                }else{
                    string name=HotbarName(key);
                    Text(name,slot.x,slot.center.y+5,name.Length>3?14:17,Color.white,true,slot.width);
                }
            }
            Box(new Rect(slot.x-1,slot.y-3,17,18),enamel,4);
            Text((i+1).ToString(),slot.x-1,slot.y+6,13,cream,true,17);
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
