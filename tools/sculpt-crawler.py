#!/usr/bin/env python3
"""Original implicit-surface creature sculpt. Requires NumPy; writes local GLB meshes.
No reference pixels or third-party model geometry are used. Regeneration is optional.
"""
from pathlib import Path
import json, struct
import numpy as np
ROOT=Path(__file__).resolve().parent.parent
OUT=ROOT/'game/Assets/Crawler'; OUT.mkdir(parents=True,exist_ok=True)

def ell(p,c,r):
 return (np.linalg.norm((p-np.array(c))/r,axis=-1)-1)*min(r)
def merge(a,b,k=.03):
 h=np.maximum(k-np.abs(a-b),0)/k
 return np.minimum(a,b)-h*h*k*.25

def head(p):
 d=ell(p,(0,.075,.015),(.158,.195,.158))
 d=merge(d,ell(p,(0,-.095,-.018),(.126,.20,.13)),.055)
 d=merge(d,ell(p,(.006,-.255,-.025),(.092,.092,.09)),.035)
 for s in [-1,1]:
  d=merge(d,ell(p,(s*.105,-.035,-.08),(.062,.062,.065)),.025)
  d=merge(d,ell(p,(s*.098,.096,-.102),(.065,.018,.035)),.018)
  d=merge(d,ell(p,(s*.16,-.012,.01),(.029,.071,.033)),.015)
 # narrow nasal bridge, downturned tip and nostrils
 d=merge(d,ell(p,(.004,-.008,-.136),(.027,.086,.055)),.016)
 d=merge(d,ell(p,(.004,-.072,-.171),(.03,.035,.031)),.012)
 for s in [-1,1]:
  d=np.maximum(d,-ell(p,(s*.072,.042,-.151),(.049,.044,.058)))
  d=np.maximum(d,-ell(p,(s*.019,-.085,-.175),(.011,.012,.025)))
 # sunken cheeks and a long, slack mouth, no smiling muzzle
 for s in [-1,1]:
  d=np.maximum(d,-ell(p,(s*.114,-.125,-.126),(.038,.058,.042)))
 d=np.maximum(d,-ell(p,(.004,-.197,-.139),(.038,.043,.083)))
 x,y,z=np.moveaxis(p,-1,0)
 wrinkle=.0015*np.sin(y*180+x*70)*np.sin(x*91-z*13)
 return d+wrinkle

def torso(p):
 d=ell(p,(0,.01,-.12),(.275,.215,.44))
 d=merge(d,ell(p,(0,-.09,.30),(.175,.175,.40)),.09)
 d=merge(d,ell(p,(0,-.045,.62),(.25,.175,.24)),.06)
 d=merge(d,ell(p,(0,-.11,-.53),(.12,.16,.23)),.055)
 for s in [-1,1]:
  d=merge(d,ell(p,(s*.265,.015,-.32),(.105,.11,.14)),.06)
  # taut scapula edges and hips under skin, not exposed bone rods
  d=merge(d,ell(p,(s*.145,.20,-.20),(.085,.035,.18)),.055)
  d=merge(d,ell(p,(s*.18,.08,.57),(.09,.085,.17)),.035)
 for i in range(10):
  z=-.43+i*.108
  d=merge(d,ell(p,(0,.21-.10*max(0,z),z),(.032,.04,.034)),.025)
 x,y,z=np.moveaxis(p,-1,0)
 ribs=.009*np.cos((z+.40)*52)*np.exp(-((z+.12)/.34)**6)*np.clip(np.abs(x)/.26,0,1)
 return d+ribs

def skin_color(p,kind):
 x,y,z=np.moveaxis(p,-1,0)
 n=(np.sin(x*91+y*43+np.sin(z*61))*np.sin(z*73-y*31)+np.sin(y*117-z*23)*.35)
 blotch=np.sin(x*17+np.sin(z*11))*np.cos(y*21+z*8)
 c=np.tile(np.array([.59,.54,.48],np.float32),(len(p),1))
 c+=(n*.008+blotch*.025)[:,None]
 vein=np.exp(-np.abs(np.sin(x*43+np.sin(z*19)*1.5+y*23))*30)*.055
 c-=vein[:,None]*np.array([.42,.68,.52])
 if kind=='Head':
  sockets=np.zeros(len(p))
  for s in [-1,1]:
   sockets=np.maximum(sockets,np.exp(-(((x-s*.072)/.052)**2+((y-.043)/.047)**2)*1.5)*np.clip((-z-.045)/.07,0,1))
  mouth=np.exp(-(((x-.004)/.043)**4+((y+.197)/.048)**4))*np.clip((-z-.025)/.065,0,1)
  cheeks=np.exp(-((np.abs(x)-.108)/.035)**2-((y+.12)/.09)**2)*np.clip((-z-.03)/.07,0,1)
  c*= (1-sockets*.8-mouth*.86-cheeks*.24)[:,None]
  c[:,0]+=mouth*.04
 else:
  crease=np.maximum(np.cos((z+.4)*52),0)**6*np.exp(-((z+.12)/.35)**6)*np.clip(np.abs(x)/.24,0,1)
  c*= (1-crease*.15)[:,None]
 return np.clip(np.column_stack((c,np.ones(len(p)))),0,1).astype('<f4')

def sculpt(name,field,lo,hi,step):
 axes=[np.arange(a,b+step,step,dtype=np.float32) for a,b in zip(lo,hi)]
 grid=np.stack(np.meshgrid(*axes,indexing='ij'),axis=-1); f=field(grid)
 offsets=np.array([[x,y,z] for x in (0,1) for y in (0,1) for z in (0,1)])
 vals=np.stack([f[x:f.shape[0]-1+x,y:f.shape[1]-1+y,z:f.shape[2]-1+z] for x,y,z in offsets],axis=-1)
 active=(vals.min(axis=-1)<=0)&(vals.max(axis=-1)>0)
 cells=np.argwhere(active); v=vals[active]
 points=np.array(lo,dtype=np.float32)+(cells[:,None,:]+offsets[None,:,:])*step
 triangles=[]
 for ids in [[0,5,1,7],[0,1,3,7],[0,3,2,7],[0,2,6,7],[0,6,4,7],[0,4,5,7]]:
  tv=v[:,ids]; tp=points[:,ids]; patterns=((tv<0)*np.array([1,2,4,8])).sum(axis=1)
  for code in range(1,15):
   mask=patterns==code
   if not mask.any():continue
   a=tp[mask]; b=tv[mask]
   inside=[i for i in range(4) if code&(1<<i)]; outside=[i for i in range(4) if not code&(1<<i)]
   def edge(i,j):
    t=b[:,i]/(b[:,i]-b[:,j]);return a[:,i]+(a[:,j]-a[:,i])*t[:,None]
   if len(inside)==1: poly=[edge(inside[0],j) for j in outside]
   elif len(inside)==3:poly=[edge(outside[0],j) for j in inside]
   else:
    i,j=inside;k,l=outside;poly=[edge(i,k),edge(i,l),edge(j,l),edge(j,k)]
   triangles.append(np.stack(poly[:3],axis=1))
   if len(poly)==4:triangles.append(np.stack([poly[0],poly[2],poly[3]],axis=1))
 tris=np.concatenate(triangles).reshape(-1,3)
 vertices,inverse=np.unique(np.round(tris,6),axis=0,return_inverse=True)
 normals=np.stack([(field(vertices+np.eye(3)[i]*.001)-field(vertices-np.eye(3)[i]*.001)) for i in range(3)],axis=1)
 normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-9)
 faces=inverse.reshape(-1,3)
 a,b,c=vertices[faces[:,0]],vertices[faces[:,1]],vertices[faces[:,2]]
 flip=(np.cross(b-a,c-a)*normals[faces[:,0]]).sum(axis=1)<0
 faces[flip]=faces[flip][:,[0,2,1]]
 # glTF expects linear vertex color; values above are the desired sRGB skin palette.
 colors=skin_color(vertices,name);colors[:,:3]=np.where(colors[:,:3]<=.04045,colors[:,:3]/12.92,((colors[:,:3]+.055)/1.055)**2.4)
 blob=bytearray();views=[];access=[]
 def add(data,typ,component,minimum=None,maximum=None):
  while len(blob)%4:blob.append(0)
  off=len(blob);raw=data.tobytes();blob.extend(raw);views.append({'buffer':0,'byteOffset':off,'byteLength':len(raw)})
  desc={'bufferView':len(views)-1,'componentType':component,'count':len(data),'type':typ}
  if minimum is not None:desc['min']=minimum;desc['max']=maximum
  access.append(desc);return len(access)-1
 pos=add(vertices.astype('<f4'),'VEC3',5126,vertices.min(axis=0).tolist(),vertices.max(axis=0).tolist())
 nor=add(normals.astype('<f4'),'VEC3',5126);col=add(colors,'VEC4',5126);ind=add(faces.astype('<u4').reshape(-1),'SCALAR',5125)
 doc={'asset':{'version':'2.0','generator':'Nightmare Rooms original implicit sculpt'},'scene':0,'scenes':[{'nodes':[0]}],'nodes':[{'name':name,'mesh':0}],
 'meshes':[{'name':name,'primitives':[{'attributes':{'POSITION':pos,'NORMAL':nor,'COLOR_0':col},'indices':ind,'material':0}]}],
 'materials':[{'name':'Pallid skin','pbrMetallicRoughness':{'baseColorFactor':[1,1,1,1],'metallicFactor':0,'roughnessFactor':.79}}],
 'buffers':[{'byteLength':len(blob)}],'bufferViews':views,'accessors':access}
 js=json.dumps(doc,separators=(',',':')).encode();js+=b' '*((-len(js))%4);blob+=b'\0'*((-len(blob))%4)
 data=struct.pack('<III',0x46546c67,2,12+8+len(js)+8+len(blob))+struct.pack('<II',len(js),0x4e4f534a)+js+struct.pack('<II',len(blob),0x004e4942)+blob
 (OUT/(name.lower()+'.glb')).write_bytes(data)
 print(name,len(vertices),'vertices',len(faces),'triangles',len(data),'bytes')

sculpt('Head',head,(-.215,-.37,-.235),(.215,.345,.20),.011)
sculpt('Torso',torso,(-.43,-.32,-.82),(.43,.32,.9),.024)
