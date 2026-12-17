# Ads generator collision regression

This offline executable runs the actual Ads generator against real `RiseOn.Ads` and Unity metadata references. It does not start Unity or any ad provider. Compile `Program.cs` for .NET 8 with cached Microsoft.CodeAnalysis and Microsoft.CodeAnalysis.CSharp **4.3.0**, then execute it with these positional arguments:

1. JSON array of absolute reference DLL paths from a real `RiseOn.Ads.Editor.rsp`.
2. Original generator C# source path.
3. Original generator DLL path.
4. Patched generator C# source path.
5. Patched generator DLL path.
6. Second patched generator DLL path (the separate candidate afterimage).
7. Directory for retained consumer input and generated output sources.
8. JSON report path.

The original inputs must be the version preceding the collision fix. They reproduce the compiler failure and check that original source and DLL agree. The two patched DLLs must be built from their matching source. All input implementations are emitted before generation; the generator output is emitted afterward. Controls must remain byte-identical, actual original collisions must become `RISEONADS008` without generated compiler cascades, and previous diagnostic behavior must be unchanged. Each observation repeats to check deterministic output and ordered diagnostics. This is 54 cases and 540 observations across the five source/DLL variants.

The companion packet's `overlay/run_checks.py` records exact reference hashes and response files, builds the DLLs with the unchanged `Generator~/build.sh` compiler contract, runs this executable, and then validates 15 focused cases with Unity's actual C# compiler `/analyzer` route. It uses only cached dependencies, hidden processes and an account-state guard; no restore or network access is needed.

For any dotnet invocation set `DOTNET_GENERATE_ASPNET_CERTIFICATE=false`, `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`, `DOTNET_CLI_TELEMETRY_OPTOUT=1`, `DOTNET_NOLOGO=1`, and isolate `DOTNET_CLI_HOME`, `TEMP`, `TMP`, and all NuGet caches. Keep `GIT_OPTIONAL_LOCKS=0`. The test's generated files belong in a disposable directory outside a real project. Compiler/Unity DLLs are metadata inputs only; no synthetic Ads or Unity contracts are substituted.
