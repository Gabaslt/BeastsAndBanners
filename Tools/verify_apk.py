"""Verify a native ARM64 Unity APK's CRCs, package structure, and signature.
This does not establish in-engine correctness or device compatibility.
"""
import argparse, hashlib, os, pathlib, re, shutil, subprocess, zipfile

def signing_tool():
    direct=shutil.which("apksigner")
    if direct:return direct
    roots=[os.environ.get("ANDROID_HOME"),os.environ.get("ANDROID_SDK_ROOT")]
    if os.environ.get("UNITY_EDITOR"):
        editor=pathlib.Path(os.environ["UNITY_EDITOR"]).resolve().parent
        roots.extend([editor/"Data/PlaybackEngines/AndroidPlayer/SDK",editor/"PlaybackEngines/AndroidPlayer/SDK"])
    candidates=[]
    for root in roots:
        if root:
            for tool in pathlib.Path(root).glob("build-tools/*/apksigner"):
                if os.access(tool,os.X_OK):candidates.append(tool)
    if not candidates:return None
    return str(max(candidates,key=lambda t:tuple(map(int,re.findall(r"\d+",t.parent.name))) or (0,)))

def verify(path,strict):
    if not path.is_file():raise SystemExit(f"Missing APK: {path}")
    with zipfile.ZipFile(path) as apk:
        bad=apk.testzip()
        if bad:raise SystemExit(f"Corrupted member: {bad}")
        names=set(apk.namelist())
        if len(names)!=len(apk.namelist()):raise SystemExit("Duplicate archive members")
        if "AndroidManifest.xml" not in names or "classes.dex" not in names:raise SystemExit("Missing Android launcher data")
        for lib in ("libunity.so","libil2cpp.so"):
            n=f"lib/arm64-v8a/{lib}"
            if n not in names:raise SystemExit(f"Missing ARM64 {lib}")
            with apk.open(n) as f:
                header=f.read(20)
                # ELF64, little endian, AArch64 e_machine = 183.
                if len(header)<20 or header[:6]!=b"\x7fELF\x02\x01" or int.from_bytes(header[18:20],"little")!=183:
                    raise SystemExit(f"Invalid ARM64 ELF header: {lib}")
        if not any(n.startswith("assets/bin/Data/") for n in names):raise SystemExit("Missing Unity game data")
    print("APK archive and native ARM64 content checks passed.")
    sha=hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda:f.read(1024*1024),b""):sha.update(block)
    print("SHA256",sha.hexdigest())
    signer=signing_tool()
    if signer:subprocess.run([signer,"verify","--verbose","--print-certs",str(path)],check=True)
    elif strict:raise SystemExit("apksigner unavailable; artifact signature is unverified.")
    else:print("WARNING: apksigner absent; signature not independently verified.")
if __name__=="__main__":
    ap=argparse.ArgumentParser()
    ap.add_argument("path",nargs="?",type=pathlib.Path,default=pathlib.Path("Builds/Android/BeastsAndBanners.apk"))
    ap.add_argument("--require-signature",action="store_true")
    args=ap.parse_args();verify(args.path,args.require_signature)
