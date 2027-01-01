"""Turn colored subclass art into grey/silver medallions matching existing subclass icons.
usage: silverSubclassArt.py <Subclasses dir> <name> [<name>...]   (converts in place)
       silverSubclassArt.py --check <Subclasses dir>              (lists colored icons)"""
import sys, os
from PIL import Image, ImageOps
import numpy as np
if sys.argv[1]=='--check':
    bad=0
    for f in sorted(os.listdir(sys.argv[2])):
        if not f.endswith('.png'): continue
        a=np.array(Image.open(os.path.join(sys.argv[2],f)).convert('RGBA')).astype(float)
        px=a[...,:3][a[...,3]>10]; mx=px.max(1); mn=px.min(1)
        s=((mx-mn)/np.maximum(mx,1)).mean()
        if s>0.05: print(f'COLORED {f} saturation={s:.2f}'); bad+=1
    sys.exit(1 if bad else 0)
d=sys.argv[1]
ref=Image.open(os.path.join(d,'DomainWar.png')).convert('RGBA')  # reference silver medallion rim
S=256; c=(S-1)/2; R_IN=114
yy,xx=np.mgrid[0:S,0:S]; r=np.hypot(xx-c,yy-c)
ring=np.array(ref).copy()
for n in sys.argv[2:]:
    p=os.path.join(d,n+'.png')
    im=Image.open(p).convert('RGB')
    g=ImageOps.autocontrast(ImageOps.grayscale(im),cutoff=1)
    # slight lift so dark art isn't crushed, matching existing icons
    a=np.array(g).astype(float)/255; a=a**0.85
    g=Image.fromarray((a*255).astype('uint8')).resize((2*R_IN+4,2*R_IN+4),Image.LANCZOS)
    canvas=Image.new('L',(S,S),0); off=(S-g.width)//2; canvas.paste(g,(off,off))
    out=np.array(ref).copy()
    inner=r<R_IN
    v=np.array(canvas)
    for ch in range(3): out[...,ch][inner]=v[inner]
    out[...,3][inner]=255
    # keep ring pixels (r>=R_IN) from reference; soften seam
    Image.fromarray(out,'RGBA').save(p,optimize=True)
    print('wrote',n)
