#!/usr/bin/env python3
"""Create original seamless aged surfaces and normal maps. NumPy and Pillow required."""
from pathlib import Path
import numpy as np
from PIL import Image
out=Path(__file__).resolve().parent.parent/'game/Assets/Surfaces'
out.mkdir(parents=True,exist_ok=True)
size=512;y,x=np.mgrid[:size,:size];rng=np.random.default_rng(1979)
def noise(period):
 # Periodic Fourier noise: exact tiling, no downloaded assets.
 field=np.zeros((size,size))
 for i in range(12):
  a=int(rng.integers(1,period+1));b=int(rng.integers(1,period+1));phase=rng.random()*np.pi*2
  field+=np.sin((x*a+y*b)*2*np.pi/size+phase)/12
 return field
cloud=noise(5);fine=noise(43);pore=rng.random((size,size))-.5
for kind in ('plaster','wood','wallpaper','fabric'):
 base=.80+cloud*.30+fine*.055+pore*.035;h=cloud*.10+fine*.05+pore*.025
 if kind=='wood':
  grain=np.sin(x*2*np.pi/8+np.sin(y*2*np.pi/512)*5+cloud*9)
  seams=(y%128<2)|((x+(y//128%2)*256)%512<2)
  base+=grain*.055+np.sin(x*2*np.pi/3)*.014;base[seams]*=.35;h+=grain*.02;h[seams]-=.3
 elif kind=='wallpaper':
  stripes=np.cos(x*2*np.pi/64)*.025
  petals=(np.cos(x*2*np.pi/64)*np.sin(y*2*np.pi/128))**8
  stain=np.maximum(cloud-.04,0)
  base+=stripes-petals*.06-stain*.55;h+=petals*.025
 elif kind=='fabric':
  weave=(np.sin(x*np.pi/2)+np.sin(y*np.pi/2))*.025
  border=(x%128<8)|(y%128<8);base+=weave;base[border]*=.78;h+=weave
 shade=np.clip(base,.1,1)
 rgb=np.stack((shade,shade*.97,shade*.90),axis=-1)
 Image.fromarray((rgb*255).astype('uint8')).save(out/(kind+'.png'))
 dx=(np.roll(h,-1,1)-np.roll(h,1,1))*2;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*2
 normal=np.stack((-dx,dy,np.ones_like(h)),axis=-1);normal/=np.linalg.norm(normal,axis=-1)[:,:,None]
 Image.fromarray(((normal*.5+.5)*255).astype('uint8')).save(out/(kind+'-normal.png'))
 print(kind)
