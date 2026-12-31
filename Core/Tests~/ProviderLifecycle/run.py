#!/usr/bin/env python3
"""Offline provider-lifecycle regression. Reads package source; writes only --out.
Requires Python 3.9+, installed Roslyn csc.dll/dotnet and .NET Framework 4.x.
No Unity Editor, SDK binary, NuGet restore, network, or source instrumentation.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import shutil
import sys

HERE = Path(__file__).resolve().parent

def sha(data):
    return hashlib.sha256(data).hexdigest()

def masked(text):
    # Preserve offsets/newlines while hiding C# comments, strings and chars.
    token = re.compile(r'//[^\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'')
    return token.sub(lambda m: ''.join('\n' if c == '\n' else ' ' for c in m[0]), text)

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--packages', required=True, type=Path, help='Parent of com.riseon.ads* directories (read-only)')
    ap.add_argument('--out', required=True, type=Path, help='New artifact directory, outside all package directories')
    ap.add_argument('--dotnet', type=Path)
    ap.add_argument('--csc', type=Path)
    ap.add_argument('--framework', type=Path, default=Path(os.environ.get('WINDIR', 'C:/Windows'))/'Microsoft.NET/Framework64/v4.0.30319')
    args = ap.parse_args()
    root, out = args.packages.resolve(), args.out.resolve()
    if root == out or root in out.parents:
        ap.error('--out must be outside the source package root')
    if out.exists():
        ap.error('--out already exists; choose a new directory to preserve receipts')
    # Discover installed compiler files only; never invoke Unity, restore or install.
    def version_key(p):
        return tuple(int(x) for x in re.findall(r'\d+', str(p)))
    sdks = list(Path('C:/Program Files/Unity/Hub/Editor').glob('*/Editor/Data/DotNetSdk'))
    installed = shutil.which('dotnet')
    dotnet = args.dotnet or (Path(installed) if installed else (sorted(sdks,key=version_key)[-1]/'dotnet.exe' if sdks else Path('dotnet.exe')))
    compilers = list(dotnet.parent.glob('sdk/*/Roslyn/bincore/csc.dll'))
    csc = args.csc or (sorted(compilers,key=version_key)[-1] if compilers else Path('csc.dll'))
    for tool in [dotnet, csc, args.framework/'mscorlib.dll']:
        if not tool.is_file():
            ap.error('Missing compiler/runtime dependency: '+str(tool))
    out.mkdir(parents=True)
    env = os.environ.copy()
    for key in ['TEMP', 'TMP', 'DOTNET_CLI_HOME', 'NUGET_PACKAGES', 'LOCALAPPDATA', 'APPDATA']:
        dest = out/'env'/key
        dest.mkdir(parents=True, exist_ok=True)
        env[key] = str(dest)
    env.update(DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1', DOTNET_CLI_TELEMETRY_OPTOUT='1', DOTNET_NOLOGO='1', PYTHONDONTWRITEBYTECODE='1')
    evidence = []
    inputs = {}
    def read(rel):
        data = (root/rel).read_bytes()
        inputs[rel] = dict(sha256=sha(data), bytes=len(data))
        return data.decode('utf-8-sig')
    def extract(rel, text, signature):
        clean = masked(text)
        matches = list(re.finditer(re.escape(signature), clean))
        if len(matches) != 1:
            raise RuntimeError(f'Expected unique {signature!r} in {rel}, got {len(matches)}')
        start = matches[0].start()
        brace = clean.index('{', start)
        depth = 1
        end = brace+1
        while depth:
            if end >= len(clean):
                raise RuntimeError('Unbalanced method: '+signature)
            depth += (clean[end] == '{') - (clean[end] == '}')
            end += 1
        value = text[start:end]
        evidence.append(dict(source=rel, signature=signature, line=text.count('\n',0,start)+1,
                             sha256=sha(value.encode()), characters=len(value)))
        return value
    common = 'using System; using System.Collections.Generic; using System.Threading; using RiseOn.Ads; using Unity.Services.LevelPlay; using UnityEngine;\n'
    def methods(rel, text, names):
        return '\n'.join(extract(rel, text, n) for n in names)
    ar = 'com.riseon.ads.admob/Runtime/AdMobMediation.cs'
    br = 'com.riseon.ads.admob/Runtime/AdMobMediation.Banners.cs'
    lr = 'com.riseon.ads.levelplay/Runtime/LevelPlayMediation.cs'
    mr = 'com.riseon.ads.max/Runtime/MaxMediation.cs'
    a, b, l, m = [read(r) for r in [ar, br, lr, mr]]
    (out/'AdMobMediation.Banners.cs').write_bytes((root/br).read_bytes())
    startup = '''public void Begin(bool completed) {
        context = new Context(); lifetime = new CancellationTokenSource();
        if (!completed) return;
        IsInitialized = true; START
    }
    public bool Wanted => bannerShown;
    public bool Active => IsInitialized;
'''
    ad = common+'''namespace RiseOn.Ads.AdMob { internal sealed partial class AdMobMediation : IProbe {
        private IAdMediationContext context; private CancellationTokenSource lifetime; public bool IsInitialized;
        public const string MediationId="admob";public AdMobMediation(){Trace.Provider="AdMob";}
        private void DisposeFullScreen(){} private void DisposeNative(){}
        private void LogNoUnitId(AdFormat f){} private void ReportPaid(AdFormat f,string u,GoogleMobileAds.Api.AdValue v,GoogleMobileAds.Api.ResponseInfo r){}
        private GoogleMobileAds.Api.AdRequest NewRequest()=>new();
        private void RetryLater(ref int n,Action a){Trace.Retry.Add(a);}
        private void StartNativeInFeed(){} private void StartNativeMRec(){} private void StartNativeCollapsible(){} private void StartFullScreen(AdFormat f){}
'''+startup.replace('START','StartFormat(AdFormat.Banner); StartFormat(AdFormat.MRec);')+methods(ar,a,['public void Dispose()', 'private void StartFormat(AdFormat format)', 'private static LoadedAd ReadLoaded('])+'}}'
    level = common+'''namespace RiseOn.Ads.LevelPlay { internal sealed class LevelPlayMediation : IProbe {
        private IAdMediationContext context; private CancellationTokenSource lifetime; public bool IsInitialized;
        private LevelPlayBannerAd bannerAd,mRecAd; private LevelPlayFullScreenAd interstitialAd,rewardedAd;
        private AdUnitId banner,mRec,interstitial,rewarded; private bool bannerShown;
        private const string LogTag="LevelPlay"; private const string MediationId="levelplay";
        private static RiseOn.Core.ResultError Failure(string o,int c,string m)=>new(o,m);
        public LevelPlayMediation(){Trace.Provider="LevelPlay";}
        private void ReportPaid(AdFormat f,string n,string u,double v){}
        private class FullScreenEvents {public FullScreenEvents(LevelPlayMediation c,AdFormat f){}}
'''+startup.replace('START','StartFormat(this,AdFormat.Banner); StartFormat(this,AdFormat.MRec);')+methods(lr,l,[
        'public void Dispose()', 'public void RefreshBanner()', 'public void ShowBanner()', 'public void HideBanner()',
        'static LevelPlayBannerAd CreateBanner(', 'static void StartFormat(LevelPlayMediation context, AdFormat format)'])
    for sig in ['public void ShowMRec()', 'public void HideMRec()']:
        found = list(re.finditer(re.escape(sig)+r'\s*=>[^;]+;', l))
        if len(found)!=1: raise RuntimeError('Expected one LevelPlay expression: '+sig)
        original=found[0][0]
        level+='\n'+original
        evidence.append(dict(source=lr,signature=sig,line=l.count('\n',0,found[0].start())+1,sha256=sha(original.encode())))
    level+='}}'
    maxsrc = common+'''namespace RiseOn.Ads.Max { internal sealed class MaxMediation : IProbe {
        private IAdMediationContext context; private CancellationTokenSource lifetime; public bool IsInitialized;
        private string bannerId,mRecId; private bool bannerShown,bannerCreated;
        private AdUnitId banner,mRec,interstitial,rewarded,appOpen;
        private Dictionary<AdFormat,FullScreenUnit> fullScreenUnits;
        private const string LogTag="MAX";
        public MaxMediation(){Trace.Provider="MAX";}
        private void Load(AdFormat f){}
        private sealed class FullScreenUnit{public FullScreenUnit(AdFormat f,string u){}}
'''+startup.replace('START','StartFormat(this,AdFormat.Banner); StartFormat(this,AdFormat.MRec);')+methods(mr,m,[
        'public void Dispose()', 'public void RefreshBanner()', 'public void ShowBanner()', 'public void HideBanner()',
        'public void ShowMRec()', 'public void HideMRec()', 'private static MaxSdkBase.AdViewPosition ToMax(',
        'private static float SlotHeight(', 'private static bool HasUnitId(', 'static void StartFormat(MaxMediation context, AdFormat format)'])
    # Callback unsubscription remains the exact Dispose body; SDK callback/event types are no-op stubs.
    dispose = extract(mr,m,'public void Dispose()')
    handlers = sorted(set(re.findall(r'-= context\.(\w+)',dispose)))
    maxsrc += '\n'.join('private void '+h+'(){}' for h in handlers)+'}}'
    for name, text in [('AdMobProjection.cs',ad),('LevelPlayProjection.cs',level),('MaxProjection.cs',maxsrc)]:
        (out/name).write_text(text, encoding='utf-8')
    sources = [out/n for n in ['AdMobProjection.cs','LevelPlayProjection.cs','MaxProjection.cs','AdMobMediation.Banners.cs']]
    sources += [HERE/'Stubs.cs', HERE/'Cases.cs']
    def run(cmd):
        rec = subprocess.run([str(x) for x in cmd],cwd=out,env=env,capture_output=True,text=True,encoding='utf-8',errors='replace',timeout=60)
        return dict(command=[str(x) for x in cmd],exit=rec.returncode,stdout=rec.stdout,stderr=rec.stderr)
    command = [dotnet,csc,'/nologo','/noconfig','/nostdlib+','/langversion:latest','/target:exe','/out:'+str(out/'Lifecycle.exe')]
    command += ['/reference:'+str(args.framework/(n+'.dll')) for n in ['mscorlib','System','System.Core']]
    command += sources
    compile_proof = run(command)
    (out/'compile.json').write_text(json.dumps(compile_proof,indent=2),encoding='utf-8')
    (out/'extraction.json').write_text(json.dumps(dict(inputs=inputs,methods=evidence,tooling={n:sha((HERE/n).read_bytes()) for n in ['run.py','Stubs.cs','Cases.cs']}),indent=2),encoding='utf-8')
    if compile_proof['exit']:
        print(compile_proof['stdout'],compile_proof['stderr'])
        return 2
    proof = run([out/'Lifecycle.exe'])
    (out/'run.json').write_text(json.dumps(proof,indent=2),encoding='utf-8')
    print(proof['stdout'],end='')
    if proof['stderr']: print(proof['stderr'],file=sys.stderr)
    drift = [r for r,v in inputs.items() if sha((root/r).read_bytes())!=v['sha256']]
    if drift: raise RuntimeError('Source changed during run: '+repr(drift))
    return proof['exit']

if __name__ == '__main__':
    sys.exit(main())
