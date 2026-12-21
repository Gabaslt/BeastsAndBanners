"""Non-compiling static checks. Run Unity editor checks for actual C# and engine validation."""
import pathlib, re, json, wave, sys
root=pathlib.Path(__file__).resolve().parents[1]
scripts=list((root/'Assets').rglob('*.cs'))
for f in scripts:
    s=f.read_text()
    # Text and comments are ignored, not C# parsed.
    s=re.sub(r'//[^\n]*|/\*.*?\*/|"(?:\\.|[^"\\])*"', '', s, flags=re.S)
    stack=[]
    for c in s:
        if c in '([{':stack.append(c)
        elif c in ')]}':
            if not stack or '([{'.index(stack.pop())!=')]}'.index(c):
                raise SystemExit(f'Unbalanced delimiter in {f}')
    if stack:raise SystemExit(f'Unbalanced delimiter in {f}')
manifest=json.loads((root/'Packages/manifest.json').read_text())
for dep in ('com.unity.ugui','com.unity.modules.audio','com.unity.modules.physics','com.unity.modules.jsonserialize','com.unity.modules.ui'):
    assert dep in manifest['dependencies'],dep
version=(root/'ProjectSettings/ProjectVersion.txt').read_text()
assert '157d81624ddf' in version and 'placeholder' not in version
world=(root/'Assets/Scripts/Core/WorldCatalog.cs').read_text()
ids=re.findall(r'new WorldSite\("([^"]+)"',world)
assert len(ids)==15 and len(set(ids))==len(ids)
quests=(root/'Assets/Scripts/Core/QuestCatalog.cs').read_text()
ids=re.findall(r'new QuestDefinition\("([^"]+)"',quests)
assert len(ids)==16 and len(set(ids))==len(ids)
for asset in ('frontier_theme','tap','confirm','march','battle_round'):
    with wave.open(str(root/('Assets/Resources/Audio/'+asset+'.wav')),'rb') as f:
        assert f.getnchannels()==1 and f.getsampwidth()==2 and f.getnframes()>0
models=root/'Assets/Resources/Models'
if models.exists():
    all_assets=[]
    for folder in ('Wolf','City','Troops','Realm'):
        entries=json.loads((models/folder/'model_manifest.json').read_text())
        for item in entries:
            path=models/folder/item['file'];assert path.is_file() and path.stat().st_size>1000,path
            with path.open('rb') as f:assert f.read(21).startswith(b'Kaydara FBX Binary'),path
            all_assets.append(folder+'/'+item['file'])
    assert len(all_assets)==29 and len(set(all_assets))==29
    report=root/'Docs/Art/fbx_roundtrip_validation.json'
    if report.exists():
        actual=json.loads(report.read_text())
        assert set(x['asset'] for x in actual['assets'])==set(all_assets)
        print('29 authored model files and Blender import validation manifest checked.')
print(f'{len(scripts)} C# files: delimiter checks passed; 15 sites, 16 quest IDs, audio, manifest and editor revision checked.')
print('Not a C# compiler, Unity renderer, Android APK check, or device playtest.')

scene=(root/'Assets/Scenes/Main.unity').read_text()
scene_meta=(root/'Assets/Scenes/Main.unity.meta').read_text()
script_meta=(root/'Assets/Scripts/UI/MainGame.cs.meta').read_text()
build_settings=(root/'ProjectSettings/EditorBuildSettings.asset').read_text()
guid=lambda x:re.search(r'(?m)^guid: ([a-f0-9]{32})$',x).group(1)
assert guid(script_meta) in scene and guid(scene_meta) in build_settings
assert 'Assets/Scenes/Main.unity' in build_settings
assert 'public static void PrepareCloudAndroid()' in (root/'Assets/Editor/BuildCommand.cs').read_text()
print('Bootstrap scene, stable script/scene GUIDs and cloud pre-export method checked structurally.')
