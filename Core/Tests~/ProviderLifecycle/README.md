# Provider visibility lifetime regression

Offline behavioral test for AdMob, LevelPlay and MAX. These provider packages have no test assemblies; this cross-provider script ships with Core under `Tests~/ProviderLifecycle`, excluded from Unity imports.

Requires Windows, Python 3.9+, installed .NET Framework 4.x and a Roslyn compiler with its dotnet host. Discovers an existing dotnet SDK or Unity-bundled compiler. Override `--dotnet`, `--csc` and `--framework` when needed. Never installs/restores dependencies or starts Unity/native SDKs.

```powershell
python -B <script-dir>/run.py --packages <parent-of-com.riseon.ads-packages> --out <new-artifact-directory-outside-packages>
```

Use a new output directory for each run. Exit 0: all behavioral cases passed; 1: regression assertion failed; 2: CLI/compiler failure. `compile.json`, `run.json` and `extraction.json` preserve exact commands, outputs, input and tooling SHA256, method locations and hashes. All child-process temporary/cache locations point inside `--out`; package input is read-only and checked for drift after execution.

The test compiles the complete original AdMob banner partial, exact Dispose/Refresh/Show/Hide methods and exact successful format-start branches from all providers. LevelPlay CreateBanner is extracted too, including display-on-load=false. Initialization is a controlled seam that sets context/lifetime/IsInitialized before invoking those branches; unfinished initialization stops before the success branch. Fullscreen helpers, Core settings and native SDKs are stubs. The test does not compile entire providers, run original async SDK initialization or prove native device callback timing/rendering.

32 cases cover fresh hidden startup, explicit Show, same-lifetime banner rotation (three replacements), Hide across rotation, initialized/cold/unfinished-init Dispose, double Dispose, reuse without new Show, explicit Show in a new lifetime, three reuse cycles, MRec isolation and recreation, AdMob retry and callbacks/retries queued across Dispose. SDK stubs record every view creation, Show and Destroy; assertions require zero unsolicited Show calls, not only a false visibility flag. Test failures accumulate so one bug does not hide others.

Keep the script and both C# files together. It reads the supplied package source on every run; no stored extracted method is used as a test substitute. No production API, SDK contract, package dependency or assembly definition is added.
