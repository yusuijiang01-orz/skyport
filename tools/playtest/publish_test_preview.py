"""Publish ONLY the successful game frame list from the private fast preview.
The public root has no linkage to the local QA/desktop/log directory.
"""
from pathlib import Path
import re,json,os,shutil,sys
from PIL import Image
ROOT=Path(__file__).resolve().parents[2];LOCAL=ROOT/'LocalPreviewQA'/'FastPreview';SITE=ROOT.parent/'\u7ad9\u70b9';PUBLIC=SITE/'test-preview'
def publish_latest(public=PUBLIC):
    public=Path(public).resolve();assert public.name=='test-preview'; marker=public/'public-enabled.json';assert marker.is_file() and json.loads(marker.read_text(encoding='utf8-sig'))=={'game_frames_only':True,'version':1}
    latest=json.loads((LOCAL/'latest.json').read_text(encoding='utf8'));run=latest['run'];assert re.fullmatch(r'run-\d{8}-\d{6}',run)
    src=(LOCAL/run).resolve();assert src.parent==LOCAL.resolve() and (src/'result.txt').read_text().startswith('PASS ')
    frames=latest['frames'];assert 0<len(frames)<=24 and len({f['scene'] for f in frames})==len(frames)
    dst=public/run;stage=public/(run+'.pending');dest_manifest=public/'latest.json'
    for f in frames:
        name=f['scene'];assert re.fullmatch(r'[a-z0-9-]{1,48}',name) and f['path']==f'/{run}/{name}.png' and 'desktop' not in name
        image=src/(name+'.png');assert image.is_file() and not image.is_symlink() and image.stat().st_size==f['bytes'] and image.stat().st_size<10*1024*1024
        with Image.open(image) as check:assert check.format=='PNG' and check.size==(1280,720);check.verify()
    if not dst.exists():
        assert not stage.exists();stage.mkdir()
        for f in frames:shutil.copy2(src/(f['scene']+'.png'),stage/(f['scene']+'.png'))
        os.replace(stage,dst)
    else:
        for f in frames:assert (dst/(f['scene']+'.png')).read_bytes()==(src/(f['scene']+'.png')).read_bytes()
    clean={'run':run,'completed_at':latest['completed_at'],'frames':[{'scene':f['scene']} for f in frames]};tmp=public/'latest.json.pending';tmp.write_text(json.dumps(clean,ensure_ascii=False),encoding='utf8');os.replace(tmp,dest_manifest)
    print('GAME_ONLY_PREVIEW_SYNCED',run,len(frames),flush=True)
    return clean
if __name__=='__main__':publish_latest(Path(sys.argv[1]) if len(sys.argv)>1 else PUBLIC)
