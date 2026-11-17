from pathlib import Path
import subprocess,re,json
root=Path(__file__).resolve().parents[3]
removed=subprocess.check_output(['git','diff','--name-only','--diff-filter=D'],cwd=root,text=True).splitlines()
guids={}
for name in removed:
 if name.endswith('.meta'):
  old=subprocess.check_output(['git','show','HEAD:'+name],cwd=root,text=True)
  match=re.search(r'^guid: (\w+)',old,re.M)
  if match:guids[match.group(1)]=name
broken=[]
for folder in [root/'CodeWars2/Assets/Game',root/'CodeWars2/Assets/ThirdParty/UBlockly/UserData']:
 for p in folder.rglob('*'):
  if p.suffix not in {'.prefab','.unity','.asset','.cs','.json'}:continue
  data=p.read_bytes()
  for guid,name in guids.items():
   if guid.encode() in data:broken.append({'file':str(p.relative_to(root)),'removed':name})
assert not broken,broken
assert not subprocess.check_output(['git','diff','--name-only','--','PRD.md'],cwd=root,text=True).strip(),'PRD changed'
report={'removed_assets_checked':len(guids),'references_to_removed_assets':broken,'PRD_unchanged':True}
artifacts=Path(__file__).parent/'Artifacts';artifacts.mkdir(exist_ok=True)
(artifacts/'asset-audit.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
