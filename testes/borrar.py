# Borra as notificações da foto: dá para conferir o desenho sem ler o que está escrito.
import sys
from PIL import Image
a=Image.open(sys.argv[1]).crop((480,360,1440,1080)); r=(484,20,920,655); l=a.crop(r)
a.paste(l.resize((l.width//9,l.height//9),Image.BOX).resize(l.size,Image.BICUBIC),r); a.save(sys.argv[2])
