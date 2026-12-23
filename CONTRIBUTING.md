# Contribute RiseOn Ads

Authors and reviewers follow standard revision 1: [CONTRIBUTING](https://github.com/riseongamestudio/upm/blob/422b91cb6ffd30371ef12b862f6ba5b99ddd7e7a/CONTRIBUTING.md), [code](https://github.com/riseongamestudio/upm/blob/422b91cb6ffd30371ef12b862f6ba5b99ddd7e7a/docs/standards/code.md), [Editor UI](https://github.com/riseongamestudio/upm/blob/422b91cb6ffd30371ef12b862f6ba5b99ddd7e7a/docs/standards/editor-ui.md), [documentation](https://github.com/riseongamestudio/upm/blob/422b91cb6ffd30371ef12b862f6ba5b99ddd7e7a/docs/standards/documentation.md) and [release](https://github.com/riseongamestudio/upm/blob/422b91cb6ffd30371ef12b862f6ba5b99ddd7e7a/docs/standards/release.md).

As an author:

- Keep the C# files' UTF-8 BOM, CRLF line endings and no final newline. Use PascalCase for constants, lowerCamelCase for private and internal fields, and US English comments.
- A single-caller helper is a static local function at the end of its caller; pass the instance explicitly.
- Change APIs directly. Record how to upgrade in CHANGELOG `[Unreleased]` and suggest the semver step. Do not add shims or bump the version by hand.
- Editor UI uses Core. Check real images and actions; lint does not prove native runtime or UX.

## Check local

You need Git, Python 3.11+, Unity 6000.7.0f1 with the Android and iOS modules, and a licensed Odin. Run from the repo root and write all output outside the repo:

```powershell
$bundle = python tools/riseon.py bootstrap | ConvertFrom-Json
python -m pip install -r $bundle.requirements
python tools/riseon.py check --all --worktree --json-output D:/Temp/Ads-worktree.json
python tools/riseon.py check --all --ref HEAD --json-output D:/Temp/Ads-ref.json
```

Follow the [sandbox recipe](https://github.com/riseongamestudio/upm/blob/422b91cb6ffd30371ef12b862f6ba5b99ddd7e7a/docs/sandbox.md): copy all five packages into a test project outside the repo and run Unity in batchmode with a finite timeout. With Odin, check Editor, Android and iOS. Without Odin, only confirm that Requirements reports the errors. Check through Gradle that the JNI consumer rules reach a minified app. The lifecycle test runs late callbacks, cancellation, Dispose and SDK recovery. If you lack a module or license, read [authorization](https://github.com/riseongamestudio/upm/blob/422b91cb6ffd30371ef12b862f6ba5b99ddd7e7a/docs/access.md) and write down what you did not check.

Maintainers change the pin only after review and keep the SHA and digest in `riseon-tooling.json` in sync with `uses` and `with.tooling-sha` in the lint and release workflows. Before handover, the pin recipient checks that bootstrap works from an empty cache and that the canonical links point at the same revision. A local check does not confirm that Actions have run. Stage only your own files, check the raw Git archive with `core.autocrlf=false`, and leave files owned by others alone. Publish by the shared runbook, one package and one push per tag; release rights are granted separately.

## Check naming and spelling on source

Before committing, run the Roslyn checker. It reads all five packages, including disabled `#if` branches: constants must be PascalCase, names belong to the preview, and comments spell Gray/gray. Rich-text strings and external API names are kept as they are. The checker does not replace a Unity compile.

With .NET SDK 8:

```powershell
dotnet run --project tools/SourcePolicy -- --self-test
dotnet run --project tools/SourcePolicy -- . --worktree -
dotnet run --project tools/SourcePolicy -- . --ref HEAD
```

With Unity only, use its bundled compiler and write output outside the repo:

```powershell
python tools/check_source.py --unity-data "C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Data" --workdir D:/Temp/Ads-source-policy
python tools/check_source.py --unity-data "C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Data" --workdir D:/Temp/Ads-source-policy --ref HEAD
```

Reviewers judge whether HEAD passes on the raw commit, not on a candidate or edited copy. The `source-policy` job in lint runs the fixtures and checks HEAD. When you commit a separate edit, keep other owners' unstaged changes out of the index.
