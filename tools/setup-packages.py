#!/usr/bin/env python3
"""Cache pinned build dependencies from official hosts. No uploads or system installs."""
from pathlib import Path
import argparse, os, re, shutil, subprocess, zipfile, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent.parent
os.chdir(root)
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--export',action='store_true',help='Also cache matching macOS export template and runtime packs')
args=parser.parse_args()
feed=root/'work/package-feed';feed.mkdir(parents=True,exist_ok=True)
def download(url,dest):
 if dest.exists():return
 temp=dest.with_suffix(dest.suffix+'.part')
 subprocess.run(['curl','--fail','--location','--silent','--show-error','--retry','2',url,'-o',str(temp)],check=True)
 temp.replace(dest)
godot=Path(os.environ.get('GODOT','/Applications/Godot_mono.app/Contents/MacOS/Godot'))
bundled=godot.parent.parent/'Resources/GodotSharp/Tools/nupkgs'
if bundled.exists():
 for package in bundled.glob('*.nupkg'):shutil.copy2(package,feed/package.name.lower())
queue=[(name,'4.7.2') for name in ('Godot.NET.Sdk','Godot.SourceGenerators','GodotSharp','GodotSharpEditor')]
queue += [('Microsoft.NET.Test.Sdk','17.11.1'),('xunit','2.9.2'),('xunit.runner.visualstudio','2.8.2')]
if args.export:queue += [(f'Microsoft.{kind}.App.Runtime.osx-{arch}','8.0.31') for kind in ('NETCore','AspNetCore') for arch in ('x64','arm64')]
def rank(tf):
 tf=tf.lower().replace(' ','')
 if tf in ('net8.0','.netcoreapp8.0'):return 100
 if tf in ('net6.0','.netcoreapp6.0'):return 90
 if 'netcoreapp' in tf:return 80
 if tf in ('netstandard2.0','.netstandard2.0'):return 70
 if 'netstandard' in tf:return 60
 return 50 if not tf else 0
seen=set()
while queue:
 name,version=queue.pop(0);key=(name.lower(),version)
 if key in seen:continue
 seen.add(key);p=feed/f'{key[0]}.{version}.nupkg'
 download(f'https://api.nuget.org/v3-flatcontainer/{key[0]}/{version}/{key[0]}.{version}.nupkg',p)
 with zipfile.ZipFile(p) as archive:
  spec=ET.fromstring(archive.read(next(n for n in archive.namelist() if n.endswith('.nuspec'))))
 strip=lambda tag:tag.split('}')[-1]
 deps=next((x for x in spec.iter() if strip(x.tag)=='dependencies'),None)
 if deps is not None:
  groups=[g for g in deps if strip(g.tag)=='group'];direct=[d for d in deps if strip(d.tag)=='dependency']
  if groups:direct+=list(max(groups,key=lambda x:rank(x.attrib.get('targetFramework',''))))
  for dep in direct:
   v=re.match(r'[\[\(]?\s*([0-9]+(?:\.[0-9A-Za-z-]+)+)',dep.attrib.get('version',''))
   if v:queue.append((dep.attrib['id'],v[1]))
 print('Ready:',name,version)
if args.export:
 target=root/'work/export-templates/macos.zip'
 if not target.exists():
  archive=root/'work/godot-templates.tpz'
  download('https://downloads.godotengine.org/?version=4.7.2&flavor=stable&slug=mono_export_templates.tpz&platform=templates',archive)
  target.parent.mkdir(parents=True,exist_ok=True)
  with zipfile.ZipFile(archive) as z:target.write_bytes(z.read('templates/macos.zip'))
 print('Ready: macOS Godot 4.7.2 .NET export template')
