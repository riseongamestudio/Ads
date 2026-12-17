# Contribute RiseOn Ads

Authors and reviewers read standard revision 1 at [CONTRIBUTING ](https://github.com/riseongamestudio/upm/blob/ed32a530e5db9a8f6454b83b15f16caea7460dd0/CONTRIBUTING.md) , [code ](https://github.com/riseongamestudio/upm/blob/ed32a530e5db9a8f6454b83b15f16caea7460dd0/docs/standards/code.md) , [Editor UI ](https://github.com/riseongamestudio/upm/blob/ed32a530e5db9a8f6454b83b15f16caea7460dd0/docs/standards/editor-ui.md) , [documentation ](https://github.com/riseongamestudio/upm/blob/ed32a530e5db9a8f6454b83b15f16caea7460dd0/docs/standards/documentation.md) ] and [release ](https://github.com/riseongamestudio/upm/blob/ed32a530e5db9a8f6454b83b15f16caea7460dd0/docs/standards/release.md) .

The author keeps the C# UTF-8 BOM, CRLF, no final newline, const PascalCase, private/internal field lowerCamelCase and US English comments. Helper has only one owner which is static local at the end of owner; The context parameter passes the instance explicitly. The author changed the API directly, recorded the upgrade method in CHANGELOG [Unreleased] and suggested semver; Do not add shim or manually increase version. UI editors use Utils and check real images/actions; lint has not yet proven native runtime or UX.

## Check local

Testers need Git, Python 3.11+, Unity 6000.3.19f1 with Android/iOS module and licensed Odin. The tester runs from the root of the repo, placing all output outside the repo:

```powershell
$bundle = python tools/riseon.py bootstrap | ConvertFrom-Json
python -m pip install -r $bundle.requirements
python tools/riseon.py check --all --worktree --json-output D:/Temp/Ads-worktree.json
python tools/riseon.py check --all --ref HEAD --json-output D:/Temp/Ads-ref.json
```

The tester uses [sandbox recipe ](https://github.com/riseongamestudio/upm/blob/ed32a530e5db9a8f6454b83b15f16caea7460dd0/docs/sandbox.md) , copies all five packages into a test project outside the repo. Tester runs Unity batchmode with finite timeout, has Odin for Editor/Android/iOS and lacks Odin to confirm only Requirements reports errors. JNI editor checks consumer rules through Gradle to minified app; Lifecycle fixer runs late callbacks, cancellation, Dispose and recovery SDK. The person lacking the module/license reads [authorization ](https://github.com/riseongamestudio/upm/blob/ed32a530e5db9a8f6454b83b15f16caea7460dd0/docs/access.md) and writes the unchecked part.

The maintainer only changed the pin after review, synchronized the SHA/digest in riseon-tooling.json with uses/with.tooling-sha of lint and release. Recipient pin checks bootstrap from empty cache and canonical links at the same revision before handover; Local check does not confirm Actions have run. The committer properly stages their file, checks the raw Git/archive with core.autocrlf=false and keeps the file with a different owner. Publishers follow a common runbook, each tag has one package and one push; Issuing rights are assigned separately.

## Check naming and spelling on source

The C# editor runs the Roslyn checker before committing. The tester reads all five packages, including the disabled `#if` branch: right const PascalCase; The name is owned by the preview and the comment uses Gray/gray. The rich-text string and external API name are preserved. The checker does not replace compile Unity.

People with .NET SDK 8 run:

```powershell
dotnet run --project tools/SourcePolicy -- --self-test
dotnet run --project tools/SourcePolicy -- . --worktree -
dotnet run --project tools/SourcePolicy -- . --ref HEAD
```

Unity-only users use the included compiler, placing output outside the repo:

```powershell
python tools/check_source.py --unity-data "C:/Program Files/Unity/Hub/Editor/6000.3.19f1/Editor/Data" --workdir D:/Temp/Ads-source-policy
python tools/check_source.py --unity-data "C:/Program Files/Unity/Hub/Editor/6000.3.19f1/Editor/Data" --workdir D:/Temp/Ads-source-policy --ref HEAD
```

The reviewer checks the raw commit, not using candidates or edited copies, to conclude that HEAD passes. Job `source-policy` in lint runs fixture and checks HEAD; The author keeps the owner's diff other than the index when committing a separate edit.
