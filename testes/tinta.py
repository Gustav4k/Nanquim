"""Abre a janela da tinta fora do monitor, fotografa e mede CPU, placa e memória. Uso: tinta.py segundos"""
import subprocess,sys,time,ctypes,os
from ctypes import wintypes as w; from PIL import Image
E=os.path.abspath('bin/Release/net11.0-windows10.0.22621.0/win-x64/Nanquim.exe'); s=int(sys.argv[1]); u=ctypes.windll.user32; g=ctypes.windll.gdi32
u.SetProcessDPIAware(); u.FindWindowW.restype=u.GetDC.restype=w.HWND; g.CreateCompatibleDC.restype=g.CreateCompatibleBitmap.restype=ctypes.c_void_p
p=subprocess.Popen([E,'--mar',str(s)]); time.sleep(4)
ps=lambda n:subprocess.run(['powershell','-NoProfile','-Command',f"$t=0;(Get-Counter '\\GPU Engine(pid_{p.pid}_*)\\Utilization Percentage' -MaxSamples {n} -ErrorAction SilentlyContinue).CounterSamples|%{{$t+=$_.CookedValue}};[math]::Round($t/{n},2)"],capture_output=True,text=True).stdout.strip()
def foto(n):
    h=u.FindWindowW('NanquimTinta',None); r=w.RECT(); u.GetWindowRect(w.HWND(h),ctypes.byref(r)); W,H=r.right-r.left,r.bottom-r.top
    d=u.GetDC(None); m=ctypes.c_void_p(g.CreateCompatibleDC(w.HDC(d))); b=ctypes.c_void_p(g.CreateCompatibleBitmap(w.HDC(d),W,H)); g.SelectObject(m,b); ok=u.PrintWindow(w.HWND(h),m,2)
    class I(ctypes.Structure): _fields_=[('s',w.DWORD),('w',w.LONG),('h',w.LONG),('p',w.WORD),('b',w.WORD),('c',w.DWORD),('i',w.DWORD),('x',w.LONG),('y',w.LONG),('u',w.DWORD),('m',w.DWORD)]
    i=I(40,W,-H,1,32); q=ctypes.create_string_buffer(W*H*4); g.GetDIBits(m,b,0,H,q,ctypes.byref(i),0)
    im=Image.frombytes('RGB',(W,H),q.raw,'raw','BGRX'); im.save(f'dados-teste/{n}.png'); e=im.convert('L').getextrema(); print(n,'em',r.left,'tons',e,'ok' if ok and e[1]-e[0]>60 else 'VAZIA')
foto('mar1'); time.sleep(5); print('placa em descanso %',ps(2)); time.sleep(2.5); print('placa agitada %',ps(2)); foto('mar2'); p.wait(40)
