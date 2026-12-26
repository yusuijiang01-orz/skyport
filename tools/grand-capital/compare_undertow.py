"""Compare two ordinary-guest WebGL captures. Left is baseline, right is candidate.
Usage: python tools/grand-capital/compare_undertow.py beforeSpin-v1 polishSpin-v1
The capture rate is measured from WebM timestamps. No frame interpolation.
"""
from pathlib import Path
import json, re, subprocess, sys
from PIL import Image, ImageDraw

base = Path(__file__).resolve().parents[2] / 'LocalPreviewQA'
old, new = sys.argv[1:]
assert all(re.fullmatch(r'[A-Za-z0-9_-]+', tag) for tag in (old, new))
out = base / ('Compare-' + new)
out.mkdir(exist_ok=True)
results = {}
for case in ('hit', 'miss'):
    videos = []
    starts = []
    for tag in (old, new):
        folder = base / ('NormalGrowthLoop-' + tag + case)
        video = folder / 'undertow-actual.webm'
        videos.append(video)
        events = json.loads((folder / 'undertow-direct-touch.json').read_text())
        assert bool(events['damage']) == (case == 'hit')
        assert events['cast']['auto'] == '0'
        trace = events['trace']
        assert any(e['event'] == 'play-Run' for e in trace)
        pts = [float(t) for t in subprocess.check_output([
            'ffprobe', '-v', 'error', '-select_streams', 'v:0', '-show_entries',
            'frame=pts_time', '-of', 'csv=p=0', video], text=True).splitlines()]
        durations = [b-a for a,b in zip(pts,pts[1:])]
        # At 844x390 with normal device insets, the existing second skill tile
        # changes from the ready atlas to pressed, then to a dim cooldown.
        tile = subprocess.check_output(['ffmpeg','-loglevel','error','-i',video,
            '-vf','crop=42:42:628:164,format=gray','-fps_mode','passthrough','-f','rawvideo','-'])
        bright = [sum(v>175 for v in tile[i:i+1764]) for i in range(0,len(tile),1764)]
        press = next(i for i,v in enumerate(bright) if 300 < v < 402)
        assert bright[0]>405 and min(bright[press:press+9])<130
        starts.append(max(0,pts[press]-.15))
        results[tag + case] = dict(pressed_frame=press,pressed_time=pts[press],frames=len(pts), elapsed=pts[-1]-pts[0],
            captured_fps=round(len(durations)/(pts[-1]-pts[0]),2),
            max_gap_ms=round(max(durations)*1000), trace=trace)
        # Inspect every decoded frame, preserving order and source timestamps.
        raw = subprocess.check_output(['ffmpeg','-loglevel','error','-i',video,
            '-vf','crop=540:304,scale=270:152','-fps_mode','passthrough',
            '-pix_fmt','rgb24','-f','rawvideo','-'])
        size=270*152*3
        assert len(raw)==len(pts)*size
        for start in range(0,len(pts),24):
            sheet=Image.new('RGB',(1080,6*170),(9,18,26))
            draw=ImageDraw.Draw(sheet)
            for i in range(start,min(start+24,len(pts))):
                x,y=(i%4)*270,((i-start)//4)*170
                sheet.paste(Image.frombytes('RGB',(270,152),raw[i*size:(i+1)*size]),(x,y))
                draw.text((x+5,y+153),f'{tag} {case}   #{i}   {pts[i]:.3f}s',fill='white')
            sheet.save(out/f'{tag}-{case}-{start}.jpg',quality=92)
        print(tag,case,press,pts[press],len(pts),results[tag+case]['captured_fps'],results[tag+case]['max_gap_ms'])
    subprocess.run(['ffmpeg','-loglevel','error','-y','-ss',str(starts[0]),'-i',videos[0],'-ss',str(starts[1]),'-i',videos[1],
        '-filter_complex','[0:v]fps=30[l];[1:v]fps=30[r];[l][r]hstack=shortest=1',
        '-an','-c:v','libx264','-crf','16','-pix_fmt','yuv420p','-movflags','+faststart',
        out/(case+'.mp4')],check=True)
(out/'metrics.json').write_text(json.dumps(results,indent=2),encoding='utf8')
