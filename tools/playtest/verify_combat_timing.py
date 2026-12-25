"""Actual Unity WebGL controller timing: isolated offline deterministic 40 Hz fixture.
This measures simulation steps, not device input-to-display or Dragon Nest frames.
Reuses existing QA runner setup and continuous mine scenarios.
"""
import json, os, pathlib, re, statistics


def summarize(logs):
    events=[]
    for line in logs:
        if 'COMBAT_TIMING stage=' not in line: continue
        values=dict(re.findall(r'(\w+)=([^\s]+)',line.split('COMBAT_TIMING ',1)[1]))
        events.append({k:(v if k in ('prev','act') else float(v)) for k,v in values.items()})
    assert events and all(a['t']<=b['t'] for a,b in zip(events,events[1:]))
    combos=[]; combo=None; stops=[]; stop=None; dodges=[]; dodge=None
    for e in events:
        t=e['t']; act=e['act']; prev=e['prev']
        if act=='Combo' and (prev!='Combo' or (combo is not None and e['impact']==0 and combo['contacts'])):
            if combo is not None:
                combo['exit']=round(t-combo['start'],3);combo['exit_act']='ComboRestart'
            combo={'start':t,'hits':{},'contacts':{}};combos.append(combo)
        if combo is not None and act=='Combo':
            n=int(e['impact'])
            if n>0: combo['contacts'].setdefault(n,round(t-combo['start'],3))
            if n>0 and e['damage']>0: combo['hits'].setdefault(n,round(t-combo['start'],3))
        if combo is not None and prev=='Combo' and act!='Combo':
            combo['exit']=round(t-combo['start'],3);combo['exit_act']=act;combo=None
        if e['frozen'] and stop is None: stop=(t,act,int(e['impact']),e['damage'])
        elif not e['frozen'] and stop is not None:
            if stop[1]=='Combo' and stop[3]>0: stops.append((stop[2],round(t-stop[0],3)))
            stop=None
        if act=='Roll' and prev!='Roll': dodge={'start':t};dodges.append(dodge)
        if dodge is not None:
            if e['dodge']: dodge.setdefault('invincible_start',round(t-dodge['start'],3))
            elif 'invincible_start' in dodge: dodge.setdefault('invincible_end',round(t-dodge['start'],3))
            if act!='Roll': dodge['exit']=round(t-dodge['start'],3);dodge=None
    def stats(v):
        return {'n':len(v),'min':round(min(v),3),'median':round(statistics.median(v),3),'max':round(max(v),3)} if v else {'n':0}
    return {'measurement':'actual Unity controller simulation, 25 ms step; not wall-clock latency',
            'events':len(events),'combos':len(combos),
            'combo_contact_s':{str(i):stats([c['contacts'][i] for c in combos if i in c['contacts']]) for i in (1,2,3)},
            'combo_real_damage_s':{str(i):stats([c['hits'][i] for c in combos if i in c['hits']]) for i in (1,2,3)},
            'combo_full_noncancel_exit_s':stats([c['exit'] for c in combos if 3 in c['contacts'] and c.get('exit_act') in ('Guard','Run','Walk','Idle','ComboRestart')]),
            'combo_exit_by_action':{a:stats([c['exit'] for c in combos if c.get('exit_act')==a]) for a in sorted({c['exit_act'] for c in combos if 'exit_act' in c})},
            'hitstop_s':{str(i):stats([d for n,d in stops if n==i]) for i in (1,2,3)},
            'dodge_iframe_start_s':stats([d['invincible_start'] for d in dodges if 'invincible_start' in d]),
            'dodge_iframe_end_s':stats([d['invincible_end'] for d in dodges if 'invincible_end' in d]),
            'dodge_exit_s':stats([d['exit'] for d in dodges if 'exit' in d]),'raw_combos':combos,'raw_dodges':dodges}


if __name__=='__main__':
    # Reuse the comprehensive QA runner (real WebGL, isolated loopback guest).
    # Save results from its actual console trace instead of deriving clip constants.
    import subprocess,sys
    root=pathlib.Path(__file__).resolve().parents[2]
    tag=os.environ['SKYPORT_QA_TAG']; run=os.environ.get('SKYPORT_QA_RUN','')
    subprocess.run([sys.executable,str(root/'tools/grand-capital/verify_full_city_webgl.py')],check=True)
    out=root/'LocalPreviewQA'/('MobileBrowser-'+tag+('-'+run if run else ''))
    result=json.loads((out/'result.json').read_text(encoding='utf8')); assert result['passed']
    metrics=summarize(result['logs']); assert all(metrics['combo_real_damage_s'][str(i)]['n']>0 for i in (1,2,3)) and metrics['dodge_exit_s']['n']>0
    metrics['build_revision']=result['revision'];(out/'combat-timing.json').write_text(json.dumps(metrics,indent=2),encoding='utf8')
    print('COMBAT TIMING PASS',json.dumps({k:v for k,v in metrics.items() if not k.startswith('raw_')}),flush=True)
