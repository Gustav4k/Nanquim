"""Uma folha com repouso, meio do caminho e doca dos quatro temas, e um recorte do texto miúdo."""
import sys; from PIL import Image
F='dados-teste/fotos/'; T=['noite','papel','fumaca','mercurio']; o=Image.new('RGB',(1928,1400),(120,120,120)); z=Image.new('RGB',(1300,920))
A=lambda t,e:Image.open(f'{F}{t}-{e}.png').convert('RGB')
for k,t in enumerate(T):
    x,y=k%2,k//2; r=A(t,'1-repouso'); o.paste(r.resize((960,540),3),(x*968,y*548)); z.paste(r.crop((0,620,650,1080)),(x*650,y*460))
    o.paste(A(t,'2a-escorrendo').crop((480,1000,1440,1080)),(x*968,1100+y*150)); o.paste(A(t,'2-doca').crop((440,990,1400,1060)),(x*968,1180+y*150))
o.save('dados-teste/f.png'); z.save('dados-teste/z.png')
