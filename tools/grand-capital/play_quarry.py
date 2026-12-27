"""Drive a running WebGL guest via browser inputs. No scene selection or state writes."""
import math, time, json, os

def play_quarry(page, logs, errors, out, route, revision, tap, width, height):
    assert route in ('bridge','amber')
    if os.environ.get('SKYPORT_QA_TRADE_ART')=='1':
        for value in ('TRADE_STALL_NATIVE_PASS smith','TRADE_STALL_NATIVE_PASS gear','HARBOR_ARTISAN_NATIVE Harbor smith','HARBOR_ARTISAN_NATIVE Harbor outfitter'):
            assert any(value in x for x in logs),value

    keys=set()
    photos=[]
    def press(want):
        for k in keys-set(want): page.keyboard.up(k)
        for k in set(want)-keys: page.keyboard.down(k)
        keys.clear()
        keys.update(want)
    def photo(name):
        if name in photos:return
        photos.append(name)
        page.screenshot(path=str(out/(name+'.png')))
    start=time.monotonic()
    last,stage,way=0,0,0
    west=route=='bridge'
    path=[(0,-1.7),(-3,-1.6),(-3.9,.15),(-4,1.9),(-3.4,3.8)] if west else [(0,-1.45),(2.3,-1.3),(2.4,1.2)]
    exit_path=[(3.55,5.9),(2.45,7.44),(.35,7.65),(0,9),(0,13.4)]
    prev=None
    samples=[]
    def move(dx,dz,tol=.31):
        return ('d' if dx>tol else 'a' if dx< -tol else '')+('w' if dz>tol else 's' if dz< -tol else '')
    while time.monotonic()-start<190:
        page.wait_for_timeout(32)
        reward=next((x for x in reversed(logs) if 'MINE_REWARD ' in x),None)
        if reward:
            elapsed=time.monotonic()-start
            press('')
            page.wait_for_timeout(900)
            photo("10-payout")
            assert ('amber=1 bridge=True vein=False' if west else 'amber=2 bridge=False vein=True') in reward and 'ore=8 cash=21' in reward,reward
            if os.environ.get('SKYPORT_QA_GATE_ART')=='1':
                for k in ('gate-wide','gate-west','gate-east'):
                    assert any('MINE_GATE_NATIVE_PASS '+k in line for line in logs),k
                for k in ('gate-wide','gate-west','gate-east'):
                    assert any('MINE_GATE_LIFT_START Native mine '+k in line for line in logs),k+' no lift start'
                    assert any('MINE_GATE_LIFT_END Native mine '+k in line for line in logs),k+' no lift end'
            if os.environ.get('SKYPORT_QA_AMBER_ART')=='1':
                assert any('AMBER_NATIVE_PASS' in line for line in logs),'native amber asset missing'
            if os.environ.get('SKYPORT_QA_AMBER_GUIDE')=='1':
                # Follow the primary HUD action only. No fixture state changes.
                def marker(step,cash,rank=1,tide=0,seconds=90):
                    wanted=f"PROGRESSION_QA {step} cash={cash:.2f} jobs=2 parcel=False weapon={rank} tide={tide}"
                    limit=time.monotonic()+seconds
                    while time.monotonic()<limit:
                        if any(wanted in x for x in logs):return
                        page.wait_for_timeout(250)
                    photo('post-guide-failure')
                    raise AssertionError((wanted,logs[-12:]))
                def goal():tap(88,305)
                def interact():tap(width/2,height-180)
                def close():tap(width/2+249,height/2-221);page.wait_for_timeout(450)
                def record(name):page.wait_for_timeout(450);photo(name)
                render_checks={}
                def measure(name):
                    if os.environ.get('SKYPORT_QA_RENDER_COUNTERS')!='1':return
                    page.wait_for_timeout(500)
                    render_checks[name]=page.evaluate("""()=>new Promise(resolve=>{let n=0,t=performance.now(),prev=t,ds=[],c=window.__skyportRenderQA.calls,i=window.__skyportRenderQA.indices;function tick(now){ds.push(now-prev);prev=now;n++;if(now-t<3000)requestAnimationFrame(tick);else{ds.sort((a,b)=>a-b);resolve({fps:n*1000/(now-t),median:ds[Math.floor(ds.length*.5)],p95:ds[Math.floor(ds.length*.95)],drawsPerRaf:(window.__skyportRenderQA.calls-c)/n,submittedIndicesPerRaf:(window.__skyportRenderQA.indices-i)/n})}}requestAnimationFrame(tick)})""")
                    (out/'post-render.json').write_text(json.dumps(render_checks,indent=2))
                    record('render-'+name)

                page.wait_for_timeout(2200) # Finish the post-combat recovery before tapping the town objective.
                goal();marker('arrive-smith',21);measure('smith');interact();marker('open-smith',21)
                tap(width/2,height/2+167);marker('mine-commission',39)
                record('post-01-commission');close();record('post-02-amber-guide')
                if west:
                    goal();marker('arrive-gear',39);measure('gear');interact();marker('open-gear',39)
                    tap(width/2,height/2-1);marker('skill-trained',4,tide=1)
                    record('post-03-west-skill');close();record('post-04-west-next')
                else:
                    goal();marker('arrive-shop',39);measure('grocer');interact();marker('open-shop',39)
                    tap(width/2,height/2+232);marker('amber-sold',49)
                    record('post-03-east-sale');close();record('post-04-east-gear-guide')
                    goal();marker('arrive-gear',49);measure('gear');interact();marker('open-gear',49)
                    tap(width/2,height/2+232);marker('amber-upgraded',9,rank=2)
                    record('post-05-east-weapon');close();record('post-06-merchant-guide')
                print('POST QUARRY AMBER GUIDE PASS',route,flush=True)
            # Re-enter the same guest through the login page, then open
            # the town map and bag for visual persistence evidence.
            page.wait_for_timeout(1700)
            page.reload(wait_until='domcontentloaded',timeout=60000)
            page.locator('#quickGuest').click(timeout=30000)
            page.wait_for_function('!!window.instance',timeout=240000)
            page.wait_for_timeout(5500)
            tap(170,105)
            page.wait_for_timeout(550)
            tap(width/2+305,height/2-280)
            page.wait_for_timeout(650)
            photo("11-reloaded-bag")
            assert all(name in photos for name in ('02-entry','03-entry','08-broken','09-victory')), photos
            assert not errors and not any('SKYPORT_LOCAL_QA_' in v or 'Exception:' in v for v in logs),errors
            data=dict(route=route,revision=revision,reward=reward,entry_to_reward_seconds=round(elapsed,2),photos=photos,logs=logs)
            (out/'run.json').write_text(json.dumps(data,ensure_ascii=False),encoding='utf8')
            print("ORDINARY WEBGL GUEST PASS",route,reward,flush=True)
            return
        line=next((x for x in reversed(logs) if 'MINE_WALK ' in x),None)
        if not line:continue
        if prev==line and time.monotonic()-last<.6:continue
        prev=line
        fields=line.split('MINE_WALK ')[1].split()
        room=int(fields[0]);x,z=map(float,fields[1:3])
        hp=int(fields[3]);act=fields[4]
        bridge,amber,clear=[v=='True' for v in fields[5:8]]
        rock=float(fields[8]);boss=fields[9];timer=float(fields[10]);armor=int(fields[11]);tide,gale=map(float,fields[14:16])
        foes=[tuple(map(float,v.split(','))) for v in fields[16:]]
        now=time.monotonic()
        if now-last>6 or room!=stage:
            print(round(now-start),line.strip(),flush=True)
            last=now
        if room!=stage:
            stage=room;way=0
            press('')
            photo("0%d-entry"%stage)
            if room==2 and os.environ.get('SKYPORT_QA_MINE_RENDER')=='1':
                # Fork remains idle at the central arrival; no attack or state injection.
                result=page.evaluate("""()=>new Promise(resolve=>{let n=0,t=performance.now(),prev=t,ds=[],c=window.__skyportRenderQA.calls,i=window.__skyportRenderQA.indices;function tick(now){ds.push(now-prev);prev=now;n++;if(now-t<1600)requestAnimationFrame(tick);else{ds.sort((a,b)=>a-b);resolve({fps:n*1000/(now-t),median:ds[Math.floor(ds.length*.5)],p95:ds[Math.floor(ds.length*.95)],drawsPerRaf:(window.__skyportRenderQA.calls-c)/n,submittedIndicesPerRaf:(window.__skyportRenderQA.indices-i)/n})}}requestAnimationFrame(tick)})""")
                (out/'mine-fork-render.json').write_text(json.dumps(result,indent=2));print('MINE_FORK_RENDER',result,flush=True)

        # Navigate out of concave corners before pursuing a distant target.
        samples=[p for p in samples if now-p[0]<2.6]
        samples.append((now,x,z))
        if now-samples[0][0]>2 and act=='Run' and all(abs(x-u)+abs(z-v)<.18 for _,u,v in samples):
            press('a' if x>3 else 'd' if x< -3 else 'w' if z<5 else 's')
            page.wait_for_timeout(290)
            press('')
            samples=[]
            continue
        if room==2 and not (bridge or amber):
            if way>=len(path):
                press('')
                if west:page.keyboard.press('f')
                elif rock>0:press('s')
                else:way-=1
                continue
            tx,tz=path[way]
            if abs(x-tx)<.42 and abs(z-tz)<.42:way+=1
            if west and z>3.32:
                press('');photo("04-wheel");page.keyboard.press('f');continue
            if not west and rock>0 and z>-.4:
                press('a' if x>1.75 else '');photo('04-vein');continue
            press(move(tx-x,tz-z))
            continue
        if room==2 and bridge and -3.45<x<2.45 and abs(z-4)<.9:photo('04-bridge-deck')
        if clear:
            if room==1:press(move(-x,-1.6-z));continue
            if room==3:
                press('');photo('09-victory');page.keyboard.press('f');continue
            if z<1.5:
                press(move(2.53-x,1.85-z,.25) if x<=2.9 else 'a');continue
            if way>=len(exit_path):way=0
            tx,tz=exit_path[way]
            if abs(x-tx)<.43 and abs(z-tz)<.43:way+=1
            press(move(tx-x,tz-z))
            continue
        if not foes:press('');continue
        if room==2:
            if '05-hall' not in photos:
                way=0;press('');photo('05-hall')
            if not west and z<1.6:
                press(move(2.53-x,1.9-z,.25) if x<=2.9 else 'a');continue
            if west and x<2.1:
                press(move(2.6-x,4-z,.25));continue
        ex,ez,_,wind=min(foes,key=lambda m:math.hypot(m[0]-x,m[1]-z))
        dx,dz=ex-x,ez-z
        d=math.hypot(dx,dz)
        if room==3 and west and 0<hp<=68:page.keyboard.press('f')
        if room==3 and not armor and boss=='Wait' and abs(ex)<.1 and ez>18:
            press(move(2.85-x,15.25-z,.23));continue
        if room==3 and boss=='ChargeWarning':photo('07-charge')
        if room==3 and armor:photo('08-broken')
        if room==3 and armor and d<1.8:photo('08-close-hero')
        if room==2 and wind>0 and len(foes)==1:photo("06-elite")
        if room==2 and not west and 0<rock<.32 and act in ("Run","Idle","Guard"):
            page.keyboard.press("Space")
        if room==3 and armor and d<2.8 and gale<=0:
            page.keyboard.press("i")
        if room==3 and not armor and boss=='ChargeWarning' and ex==0 and ez>18:
            press('a' if x>.35 else '');continue
        if room==3 and boss=='ChargeWarning' and timer<.45 and d>2:
            press('d' if x<0 else 'a');page.keyboard.press('k');continue
        if room==3 and boss=='Charge' and d>2:continue
        if room==2 and 0<wind<.28 and hp<60:
            press('a' if x>3.6 else 'd');page.keyboard.press('k');continue
        if d>1.47:
            press(move(dx,dz,.39))
            if d<3.7 and tide<=0 and (room!=3 or armor):page.keyboard.press('l')
        else:
            press('j')
            if room==3 and not armor and boss=='Recovery' and gale<=0:page.keyboard.press('i')
            if room==3 and armor and tide<=0:page.keyboard.press('l')
    photo('failure')
    raise AssertionError(('route timeout',route,prev,errors))
