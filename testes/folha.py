# Junta imagens numa folha. Uso: folha.py saida colunas largura img...
import sys
from PIL import Image
o,c,w,f=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4:]
a=[Image.open(x).convert('RGB') for x in f]; a=[x.resize((w,x.height*w//x.width),Image.LANCZOS) for x in a]; h=max(x.height for x in a)
q=Image.new('RGB',(c*(w+8),((len(a)+c-1)//c)*(h+8)),'#777')
for i,x in enumerate(a): q.paste(x,(i%c*(w+8),i//c*(h+8)))
q.save(o)
