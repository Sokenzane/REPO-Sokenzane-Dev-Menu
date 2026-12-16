import sys
from PIL import Image
d=sys.argv[1]; names=['TaxmanContracts','CursedValuables','BlackMarket','DevHub']
ims=[Image.open(f'{d}/{n}.png').convert('RGBA') for n in names]
W=Image.new('RGBA',(4*256+5*24, 256+24*3+128),(34,34,38,255))
for i,im in enumerate(ims):
  x=24+i*280; W.paste(im,(x,24),im)
  s=im.resize((96,96),Image.LANCZOS); W.paste(s,(x,24+256+24),s)
  t=im.resize((48,48),Image.LANCZOS); W.paste(t,(x+120,24+256+24+48),t)
W.save(sys.argv[2])
