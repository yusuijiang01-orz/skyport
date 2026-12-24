#!/usr/bin/env python3
"""Render headless MineHUD draw commands over a supplied existing art image.
This is an independent UI layout preview, NOT a Unity screenshot or gameplay.
Generate commands with tests/mine-hud/MineHud.Tests.csproj width height stage output.json.
Uses Chromium via Playwright and the exact shipped font and icon atlas.
"""
import argparse,base64,json,os,pathlib
from playwright.sync_api import sync_playwright
ROOT=pathlib.Path(__file__).resolve().parents[2]
P=argparse.ArgumentParser();P.add_argument('commands',type=pathlib.Path);P.add_argument('art',type=pathlib.Path);P.add_argument('output',type=pathlib.Path);P.add_argument('--width',type=int,default=844);P.add_argument('--height',type=int,default=390);args=P.parse_args()
RES=ROOT/'SkyportUnity/Assets/Resources'
data=lambda p,m:'data:'+m+';base64,'+base64.b64encode(p.read_bytes()).decode()
font=data(RES/'NotoSansCJKsc.otf','font/otf');atlas=data(RES/'HarborGlyphs.png','image/png');touch=data(RES/'TouchActionAtlas.png','image/png');bg=data(args.art,'image/png')
# JSON exported from DrawMineHUD, not an independently hand-designed mock layout.
cmd=json.loads(args.commands.read_text()); w,h=args.width,args.height;scale=min(w/1180,h/720)
html='''<!doctype html><meta charset=utf-8><style>@font-face{font-family:Skyport;src:url("''' + font + '''")}*{margin:0}body{background:#10171e}canvas{display:block}</style><canvas></canvas><script>const cmds='''+json.dumps(cmd,ensure_ascii=False)+''';const c=document.querySelector('canvas'); c.width='''+str(w)+''';c.height='''+str(h)+''';const ctx=c.getContext('2d'); const scale='''+repr(scale)+''';
const load=(src)=>new Promise((resolve,reject)=>{let i=new Image;i.onload=()=>resolve(i);i.onerror=reject;i.src=src;});const color=c=>`rgba(${c.slice(0,3).map(x=>Math.round(255*x)).join(',')},${c[3]})`;
(async()=>{let [bg,glyphs,touch]=await Promise.all([load("'''+bg+'''"),load("'''+atlas+'''"),load("'''+touch+'''")]);await document.fonts.load("20px Skyport");let s=Math.max(c.width/bg.width,c.height/bg.height);ctx.drawImage(bg,(c.width-bg.width*s)/2,(c.height-bg.height*s)/2,bg.width*s,bg.height*s);ctx.scale(scale,scale);for(const v of cmds){if(v.type==='box'){ctx.beginPath();ctx.roundRect(v.x,v.y,v.w,v.h,Math.min(v.radius,v.w/2,v.h/2));if(v.border){ctx.strokeStyle=color(v.color);ctx.lineWidth=v.border;ctx.stroke();}else{ctx.fillStyle=color(v.color);ctx.fill();}}else if(v.type==='text'){ctx.font=`${v.size}px Skyport`;ctx.textAlign=v.center?'center':'left';ctx.textBaseline='middle';let x=v.x+(v.center?v.w/2:0);ctx.fillStyle='rgba(0,0,0,.46)';ctx.fillText(v.text,x+1,v.y+1);ctx.fillStyle=color(v.color);ctx.fillText(v.text,x,v.y);} else if(v.type==='touch-atlas'){let col=v.glyph%4,row=Math.floor(v.glyph/4);ctx.drawImage(touch,col*256,row*256,256,256,v.x,v.y,v.w,v.h);} else if(v.type==='glyph'){let col=v.glyph%3,row=Math.floor(v.glyph/3);ctx.drawImage(glyphs,col*256,row*256,256,256,v.x,v.y,v.w,v.h);}}window.renderDone=true;})();</script>'''
# Command recorder serializes public record properties using PascalCase; normalize to the
# matching renderer fields if required (current record names are lower-case already).
with sync_playwright() as p:
    browser=p.chromium.launch(executable_path=os.environ.get('BROWSER_BIN','/usr/bin/chromium'),headless=True,args=['--no-sandbox','--disable-dev-shm-usage'])
    page=browser.new_page(viewport={'width':w,'height':h},device_scale_factor=2)
    page.set_content(html);page.wait_for_function('window.renderDone===true');page.screenshot(path=str(args.output));browser.close()
print('Independent canvas UI fixture screenshot:',args.output)
