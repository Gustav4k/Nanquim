"""Abre o menu de cada app da bandeja e guarda uma foto só do menu. Uso: menus.py [nome|todos]"""
import subprocess,sys,re,ctypes,os; from PIL import ImageGrab
ctypes.windll.user32.SetProcessDPIAware(); os.makedirs('dados-teste/menus',exist_ok=True)
p=subprocess.Popen([os.path.abspath('bin/Release/net11.0-windows10.0.22621.0/win-x64/Nanquim.exe'),'--bandeja',(sys.argv+['todos'])[1]],stdout=subprocess.PIPE); nome=''
for l in p.stdout:
    l=l.decode('utf-8','replace').rstrip(); print(l)
    if '\t' in l: nome=re.sub(r'\W','',l.split('\t')[1])
    for k,m in enumerate(re.findall(r'(-?\d+),(-?\d+),(-?\d+),(-?\d+)\]',l)):
        x,y,X,Y=map(int,m); x,y=max(0,x),max(0,y)
        if X-x<900 and Y-y<900: ImageGrab.grab((x,y,X,Y)).save(f'dados-teste/menus/{nome}{k}.png')
