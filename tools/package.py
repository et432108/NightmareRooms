#!/usr/bin/env python3
"""Create local source/handoff and Mac ZIPs without publishing anything."""
from pathlib import Path
import hashlib, json, shutil, subprocess, zipfile
root=Path(__file__).resolve().parent.parent
out=root/'outputs';out.mkdir(exist_ok=True)
files={}
for folder in ('game','src','tests','tools','docs','references'):
 for p in (root/folder).rglob('*'):
  if p.is_file() and not any(part in ('.godot','bin','obj','__pycache__') for part in p.relative_to(root).parts) and p.name!='.DS_Store':files[str(p.relative_to(root))]=p.read_bytes()
for name in ('README.md','AI_AGENT_PROMPT.md','AGENTS.md','NuGet.Config','NightmareRooms.sln','global.json','.gitignore'):
 files[name]=(root/name).read_bytes()
for p in (out/'nightmare-rooms-handoff').rglob('*'):
 if p.is_file():files['handoff/'+str(p.relative_to(out/'nightmare-rooms-handoff'))]=p.read_bytes()
for name in ('title-screen.png','monster-preview.png','crawler-motion.gif','settings.png','gameplay.png','dark-room.png','flashlight-off.png'):
 files['previews/'+name]=(out/name).read_bytes()
manifest={'format':1,'scope':'source/handoff ZIP; inventory excludes itself','references':{'current_crawler_images':4,'current_face_images':2,'original_conversation_images_available':0,'original_conversation_images_expected':7},'files':[{'path':name,'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest()} for name,data in sorted(files.items())]}
files['INVENTORY.json']=json.dumps(manifest,indent=2).encode()
source=out/'nightmare-rooms-source-handoff.zip'
with zipfile.ZipFile(source,'w',zipfile.ZIP_DEFLATED) as z:
 for name,data in sorted(files.items()):
  info=zipfile.ZipInfo('NightmareRooms/'+name);info.external_attr=((0o100755 if name.startswith('tools/') and name.endswith(('.sh','.py')) else 0o100644)<<16);info.compress_type=zipfile.ZIP_DEFLATED;z.writestr(info,data)
with zipfile.ZipFile(source) as z:
 assert z.testzip() is None
 for row in manifest['files']:assert hashlib.sha256(z.read('NightmareRooms/'+row['path'])).hexdigest()==row['sha256']
mac=out/'nightmare-rooms-mac.zip'
subprocess.run(['/usr/bin/ditto','-c','-k','--sequesterRsrc','--keepParent',str(out/'Nightmare Rooms.app'),str(mac)],check=True)
with zipfile.ZipFile(mac,'a',zipfile.ZIP_DEFLATED) as z:
 for name in ('PLAY-README.txt','THIRD_PARTY_NOTICES.txt'):z.write(out/name,name)
with zipfile.ZipFile(mac) as z:assert z.testzip() is None
shutil.copy2(root/'README.md',out/'README.md')
shutil.copy2(root/'AI_AGENT_PROMPT.md',out/'AI_AGENT_PROMPT.md')
(out/'SOURCE-INVENTORY.json').write_text(json.dumps(manifest,indent=2))
(out/'SHA256SUMS.txt').write_text(''.join(hashlib.sha256(p.read_bytes()).hexdigest()+'  '+p.name+'\n' for p in (source,mac,out/'AI_AGENT_PROMPT.md',out/'monster-preview.png',out/'crawler-motion.gif')))
print('Source ZIP:',len(manifest['files']),'files;',source.stat().st_size,'bytes; inventory verified')
print('Mac ZIP:',mac.stat().st_size,'bytes; archive CRC verified')
