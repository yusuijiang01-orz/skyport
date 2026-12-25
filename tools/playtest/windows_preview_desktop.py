"""Run only an explicitly requested preview process on a transient Win32
desktop, never switch the physical input desktop or change OS settings.
"""
import ctypes as c
from ctypes import wintypes as w
import os,subprocess,time
u=c.WinDLL("user32",use_last_error=True)
k=c.WinDLL("kernel32",use_last_error=True)
HANDLE=w.HANDLE
def prototype(name,args,result):
 f=getattr(u,name);f.argtypes=args;f.restype=result;return f
create=prototype("CreateDesktopW",[w.LPCWSTR,w.LPCWSTR,c.c_void_p,w.DWORD,w.DWORD,c.c_void_p],HANDLE)
close=prototype("CloseDesktop",[HANDLE],w.BOOL)
open_input=prototype("OpenInputDesktop",[w.DWORD,w.BOOL,w.DWORD],HANDLE)
get_station=prototype("GetProcessWindowStation",[],HANDLE)
info=prototype("GetUserObjectInformationW",[HANDLE,c.c_int,c.c_void_p,w.DWORD,c.POINTER(w.DWORD)],w.BOOL)
window_pid=prototype("GetWindowThreadProcessId",[w.HWND,c.POINTER(w.DWORD)],w.DWORD)
ENUM=c.WINFUNCTYPE(w.BOOL,w.HWND,w.LPARAM)
enum=prototype("EnumDesktopWindows",[HANDLE,ENUM,w.LPARAM],w.BOOL)
def obj_name(h):
 buf=c.create_unicode_buffer(256);n=w.DWORD()
 if not info(h,2,buf,c.sizeof(buf),c.byref(n)):raise c.WinError(c.get_last_error())
 return buf.value
def input_name():
 h=open_input(0,False,1)
 if not h:raise c.WinError(c.get_last_error())
 try:return obj_name(h)
 finally:close(h)
def windows_of(h,pid):
 found=[]
 @ENUM
 def callback(hwnd,_):
  p=w.DWORD();tid=window_pid(hwnd,c.byref(p))
  if p.value==pid:found.append(int(hwnd))
  return True
 enum(h,callback,0);return found
# Capture exactly an owned window on the isolated desktop; NEVER read the
# global display DC, foreground window or Photoshop. This is not a fake game frame.
import threading,pathlib,json,datetime
g=c.WinDLL("gdi32",use_last_error=True)
rect=prototype("GetWindowRect",[w.HWND,c.POINTER(w.RECT)],w.BOOL)
visible=prototype("IsWindowVisible",[w.HWND],w.BOOL)
title=prototype("GetWindowTextW",[w.HWND,w.LPWSTR,c.c_int],c.c_int)
own_thread_desktop=prototype("SetThreadDesktop",[HANDLE],w.BOOL)
print_window=prototype("PrintWindow",[w.HWND,HANDLE,w.UINT],w.BOOL)
def gd(name,args,result):
 f=getattr(g,name);f.argtypes=args;f.restype=result;return f
class BITMAPINFOHEADER(c.Structure):
 _fields_=[("size",w.DWORD),("width",w.LONG),("height",w.LONG),("planes",w.WORD),("bitcount",w.WORD),("compression",w.DWORD),("sizeimage",w.DWORD),("xppm",w.LONG),("yppm",w.LONG),("colors",w.DWORD),("important",w.DWORD)]
create_dc=gd("CreateCompatibleDC",[HANDLE],HANDLE)
delete_dc=gd("DeleteDC",[HANDLE],w.BOOL)
create_dib=gd("CreateDIBSection",[HANDLE,c.POINTER(BITMAPINFOHEADER),w.UINT,c.POINTER(c.c_void_p),HANDLE,w.DWORD],HANDLE)
select_object=gd("SelectObject",[HANDLE,HANDLE],HANDLE)
delete_object=gd("DeleteObject",[HANDLE],w.BOOL)
def capture_window(hwnd):
 from PIL import Image
 r=w.RECT()
 if not rect(hwnd,c.byref(r)):return None
 width,height=r.right-r.left,r.bottom-r.top
 if width<450 or height<300 or width>6000 or height>3600:return None
 dc=create_dc(None)
 if not dc:return None
 bits=c.c_void_p();header=BITMAPINFOHEADER();header.size=c.sizeof(header);header.width=width;header.height=-height;header.planes=1;header.bitcount=32
 bitmap=create_dib(dc,c.byref(header),0,c.byref(bits),None,0)
 if not bitmap or not bits.value:
  delete_dc(dc);return None
 old=select_object(dc,bitmap)
 try:
  if not print_window(hwnd,dc,2):return None
  im=Image.frombytes("RGB",(width,height),c.string_at(bits,width*height*4),"raw","BGRX")
  im.thumbnail((1600,1000))
  samples=im.resize((80,50));colors=samples.getcolors(4000)
  if not colors or len(colors)<24 or max(cnt for cnt,_ in colors)>3920:return None
  name=c.create_unicode_buffer(512);title(hwnd,name,512)
  return im,name.value,width,height
 finally:
  select_object(dc,old);delete_object(bitmap);delete_dc(dc)
def mirror_worker(h,pid,desktop,stop,root):
 # A fresh thread may bind to an inactive desktop without giving it input.
 root=pathlib.Path(root);root.mkdir(exist_ok=True,parents=True)
 if not own_thread_desktop(h):return
 frame=0
 while not stop.is_set():
  candidates=[]
  for hwnd in windows_of(h,pid):
   r=w.RECT()
   if visible(hwnd) and rect(hwnd,c.byref(r)):candidates.append(((r.right-r.left)*(r.bottom-r.top),hwnd))
  for _,hwnd in sorted(candidates,reverse=True)[:2]:
   try:
    result=capture_window(hwnd)
    if result is None:continue
    im,label,width,height=result;frame+=1
    tmp=root/"desktop-live.tmp.png";im.save(tmp);os.replace(tmp,root/"desktop-live.png")
    meta={"mode":"actual isolated Unity window mirror","desktop":desktop,"title":label,"process_pid":pid,"frame":frame,"captured_at":datetime.datetime.now(datetime.timezone.utc).isoformat(),"source_size":[width,height],"running":True}
    tm=root/"desktop-live.tmp.json";tm.write_text(json.dumps(meta,ensure_ascii=False),encoding="utf8");os.replace(tm,root/"desktop-live.json")
    break
   except Exception:continue
  stop.wait(.6)
 if frame:
  try:
   p=root/"desktop-live.json";meta=json.loads(p.read_text(encoding="utf8"));meta["running"]=False
   tm=root/"desktop-live.tmp.json";tm.write_text(json.dumps(meta,ensure_ascii=False),encoding="utf8");os.replace(tm,p)
  except Exception:pass
# subprocess STARTUPINFO does not forward lpDesktop on this Python build.
# Use actual Win32 CreateProcessW and pointer-sized structures instead.
class STARTUPINFOW(c.Structure):
 _fields_=[("cb",w.DWORD),("lpReserved",w.LPWSTR),("lpDesktop",w.LPWSTR),("lpTitle",w.LPWSTR),
 ("dwX",w.DWORD),("dwY",w.DWORD),("dwXSize",w.DWORD),("dwYSize",w.DWORD),
 ("dwXCountChars",w.DWORD),("dwYCountChars",w.DWORD),("dwFillAttribute",w.DWORD),("dwFlags",w.DWORD),
 ("wShowWindow",w.WORD),("cbReserved2",w.WORD),("lpReserved2",c.POINTER(c.c_ubyte)),
 ("hStdInput",HANDLE),("hStdOutput",HANDLE),("hStdError",HANDLE)]
class PROCESS_INFORMATION(c.Structure):
 _fields_=[("hProcess",HANDLE),("hThread",HANDLE),("dwProcessId",w.DWORD),("dwThreadId",w.DWORD)]
def kernel(name,args,result):
 f=getattr(k,name);f.argtypes=args;f.restype=result;return f
create_proc=kernel("CreateProcessW",[w.LPCWSTR,w.LPWSTR,c.c_void_p,c.c_void_p,w.BOOL,w.DWORD,c.c_void_p,w.LPCWSTR,c.POINTER(STARTUPINFOW),c.POINTER(PROCESS_INFORMATION)],w.BOOL)
wait_proc=kernel("WaitForSingleObject",[HANDLE,w.DWORD],w.DWORD)
exit_proc=kernel("GetExitCodeProcess",[HANDLE,c.POINTER(w.DWORD)],w.BOOL)
terminate=kernel("TerminateProcess",[HANDLE,w.UINT],w.BOOL)
close_handle=kernel("CloseHandle",[HANDLE],w.BOOL)
thread_desktop=prototype("GetThreadDesktop",[w.DWORD],HANDLE)
def run_isolated(cmd,env,timeout=220):
 station=obj_name(get_station())
 if station.lower()!="winsta0":raise RuntimeError("Executor not in interactive window station; do not switch sessions")
 before=input_name()
 name="SkyportPreview_"+str(os.getpid())
 h=create(name,None,None,0,0x01FF,None)
 if not h:raise c.WinError(c.get_last_error())
 si=STARTUPINFOW();si.cb=c.sizeof(si);si.lpDesktop=station+chr(92)+name
 pi=PROCESS_INFORMATION();launched=False;seen=0;verified_thread=False;worker=None;stop=threading.Event()
 try:
  line=c.create_unicode_buffer(subprocess.list2cmdline(cmd))
  env=env.copy();env["SKYPORT_EXPECTED_DESKTOP"]=name
  block=c.create_unicode_buffer(chr(0).join(k+"="+v for k,v in sorted(env.items(),key=lambda x:x[0].upper()))+chr(0)*2)
  if not create_proc(cmd[0],line,None,None,False,0x00004400,c.cast(block,c.c_void_p),os.getcwd(),c.byref(si),c.byref(pi)):raise c.WinError(c.get_last_error())
  launched=True
  mirror=env.get("SKYPORT_DESKTOP_MIRROR")
  if mirror:
   worker=threading.Thread(target=mirror_worker,args=(h,pi.dwProcessId,name,stop,mirror),daemon=True);worker.start()
  deadline=time.monotonic()+timeout
  while wait_proc(pi.hProcess,0)==258:
   desktop=thread_desktop(pi.dwThreadId)
   if desktop and obj_name(desktop)==name:verified_thread=True
   seen=max(seen,len(windows_of(h,pi.dwProcessId)))
   if time.monotonic()>deadline:
    terminate(pi.hProcess,1);wait_proc(pi.hProcess,20000);raise RuntimeError("Isolated GUI process did not finish")
   time.sleep(.15)
  code=w.DWORD()
  if not exit_proc(pi.hProcess,c.byref(code)):raise c.WinError(c.get_last_error())
  if code.value!=0:raise subprocess.CalledProcessError(code.value,cmd)
  after=input_name()
  if before!=after:raise RuntimeError("Physical input desktop differed during test; cannot assert no switch")
  if seen<1:raise RuntimeError("GUI process had no verified window on the created desktop")
  return {'desktop':name,'window_station':station,'input_before':before,'input_after':after,'process_pid':pi.dwProcessId,'max_process_windows_observed':seen,'thread_desktop_verified':verified_thread,'switched_input':False}
 finally:
  stop.set()
  if worker is not None:worker.join(timeout=4)
  if launched:
   if wait_proc(pi.hProcess,0)==258:terminate(pi.hProcess,1);wait_proc(pi.hProcess,20000)
   close_handle(pi.hThread);close_handle(pi.hProcess)
  close(h)
def run_preview(cmd,env,timeout=220):
 # Actual full GUI Editor, on the proven native desktop, not batchmode.
 result=run_isolated([a for a in cmd if a!="-batchmode"],env,timeout)
 result['gui_editor']=True
 return result
