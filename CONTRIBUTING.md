# Creating and contributing RiseOn packages

Authors and reviewers follow revision 1 of the [UPM contribution rules](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/CONTRIBUTING.md), [code standard](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/docs/standards/code.md), [Editor UI standard](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/docs/standards/editor-ui.md), [documentation standard](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/docs/standards/documentation.md), and [release runbook](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/docs/standards/release.md).

Use PascalCase constants, lowerCamelCase private/internal fields, short American English comments, and C# BOM/CRLF without a final newline. Public extension points need a real caller. Review SDK failure paths and reject fallbacks that hide errors. Breaking API/data changes require migration instructions and a major version; compatible API additions are minor, and bug/documentation/byte corrections are patch. UI changes use Utils with interaction/capture evidence. Lint does not prove UX or native runtime behavior.

## Preparation

Install Git, Python 3.11+, Unity Hub, Unity 6000.3.19f1 with Android/iOS modules, and a valid Unity license. The Odin profile requires a licensed SDK. Publishers need repository/Actions access; registry maintainers approve source ownership before indexing. Consult the [access guide](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/docs/access.md) for missing access, modules, or licenses.

Use a read-only PackageTemplate clone with full history so init can read exact SHA blobs. Run commands from that clone and choose a new empty destination outside it. Init does not convert a placeholder clone in place.

```powershell
$source = (Get-Location).Path
$templateSha = git rev-parse HEAD
$toolingSha = (Get-Content -Raw riseon-tooling.json | ConvertFrom-Json).commit
$bundle = python tools/riseon.py bootstrap | ConvertFrom-Json
python -m pip install -r $bundle.requirements
$destination = Join-Path (Split-Path $source -Parent) 'Studio Toolkit'
```

Bootstrap downloads an immutable SHA, verifies its digest, and reports requirements. The launcher caches .riseon-cache/<SHA> and rejects changed bytes. A local UPM clone may be supplied with --tooling-root only when both HEAD and bytes match the pin. Update riseon-tooling.json and both workflows' uses/with.tooling-sha together after review. The UPM revision must be public before a new machine or Actions can download it; local validation alone does not prove that.

## Verify the pin before handoff

Test a copy containing only the launcher and pin to avoid hiding download errors behind the current cache:

```powershell
$probe = Join-Path ([IO.Path]::GetTempPath()) ('riseon-bootstrap-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path "$probe/tools" | Out-Null
Copy-Item -LiteralPath tools/riseon.py -Destination "$probe/tools/riseon.py"
Copy-Item -LiteralPath riseon-tooling.json -Destination "$probe/riseon-tooling.json"
python "$probe/tools/riseon.py" bootstrap
if ($LASTEXITCODE -ne 0) { throw 'Pinned tooling bootstrap failed; integration is incomplete.' }
$pin = Get-Content -Raw riseon-tooling.json | ConvertFrom-Json
$remote = "https://raw.githubusercontent.com/$($pin.repository)/$($pin.commit)"
foreach ($relative in @('CONTRIBUTING.md', 'docs/standards/code.md', 'docs/standards/editor-ui.md', 'docs/standards/documentation.md', 'docs/standards/release.md', 'docs/access.md', 'docs/sandbox.md', '.github/workflows/pack-lint.yml', '.github/workflows/pack-release.yml')) {
    Invoke-WebRequest -Uri "$remote/$relative" -Method Head -ErrorAction Stop | Out-Null
}
```

Retain bootstrap/link output with the checked SHA. HTTP 404 blocks handoff until the authorized publisher makes the reviewed revision available. A revision update reviews the bundle and updates SHA/digest, both workflow references, and documentation links together. Successful bootstrap/HEAD requests do not prove Actions passed; verify both caller workflows at the same revision in an authorized CI task.

## Root package

Choose the repository independently from the package ID and namespace:

```powershell
python tools/riseon.py init --root "$destination" --repo riseongamestudio/StudioToolkit --package com.riseon.widget --namespace RiseOn.Widget --path . --description 'Reusable widget controls for Unity' --template-root "$source" --template-sha $templateSha --tooling-sha $toolingSha --dry-run
python tools/riseon.py init --root "$destination" --repo riseongamestudio/StudioToolkit --package com.riseon.widget --namespace RiseOn.Widget --path . --description 'Reusable widget controls for Unity' --template-root "$source" --template-sha $templateSha --tooling-sha $toolingSha --apply
```

## Monorepo

Declare each child package explicitly with its path, package ID, and namespace rather than deriving namespaces from repository names. Root documentation lists the child packages. Keep only instructions relevant to the actual package and complete the description, dependency table, examples, and changelog. Skeletons do not ship shared .meta GUIDs: Unity gives each new package its own GUIDs.

Tooling/configuration files excluded from package exports include CONTRIBUTING.md, riseon-pack.json, riseon-tooling.json, tools, .editorconfig, .gitattributes, and .gitignore. Preserve their export-ignore declarations.

## Sandbox and precommit checks

Follow the [public sandbox recipe](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/docs/sandbox.md), with a fresh output outside the repository and a finite timeout:

```powershell
$checks = Join-Path ([IO.Path]::GetTempPath()) ('riseon-check-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $checks | Out-Null
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.3.19f1/Editor/Unity.exe'
python tools/riseon.py sandbox create --output "$checks/no-odin" --source "$destination" --profile no-odin --unity "$unity" --timeout 900
python tools/riseon.py sandbox check --project "$checks/no-odin" --timeout 900
python tools/riseon.py sandbox create --output "$checks/odin" --source "$destination" --profile odin --odin-source 'C:/licensed/Sirenix' --unity "$unity" --timeout 900
python tools/riseon.py sandbox check --project "$checks/odin" --targets Editor,Android,iOS --timeout 900
python tools/riseon.py check --root "$destination" --all --worktree --json-output "$checks/worktree.json"
```

For a monorepo, pass each child with --source (for example Core and RemoteConfig). SDKs needing Unity.Mathematics declare its exact recipe dependency. The CLI copies sources to LocalPackages, and Unity creates missing metadata only there. Review the inventory/diff, then copy missing package/file/directory .meta files back, retaining existing GUIDs and avoiding cross-pack duplicates. Do not copy metadata for excluded tooling files. Never upload the sandbox or licensed SDK.

Initialize Git at the destination, stage reviewed paths explicitly, and follow the repository's commit prefix. Check immutable bytes with `python tools/riseon.py check --root <destination> --all --ref HEAD`. Online --network verifies served dependencies; an offline pass does not. Placeholder skeletons remain blocked and must never be tagged/published.

Publishers review SemVer/dependencies and follow the runbook. Root packages use v<version>; monorepos use <package-id>/<version>, one pushed tag at a time. Confirm release assets, indexing, and served receipts. Skeleton work updates Unreleased without creating release versions or links to unpublished tags. PackageTemplate's temporary root/monorepo fixtures validate init contracts on Windows/Linux; licensed Unity import/compile remains a separate sandbox check.

## Sorting order

Game UI uses 0-9999; Scene covers use 10000-19999 (default 15000, configured on the Scene page); Unity Debug UI uses 20000-29999; Editor native/OS simulation uses 30000-32767. Each pack validates/documents only its own range.

## Boot steps

Copy the [step template](Templates~/BootStep.cs.txt) and [settings template](Templates~/BootStepSettings.cs.txt) into the pack's runtime assembly as .cs files. Replace #SCRIPTNAME# consistently (for example Widget/WidgetSettings) and #NAMESPACE# with the selected init namespace, matching riseon-pack.json and rootNamespace. Namespace is independent from script/repository/package names; rootNamespace does not wrap C# code automatically.

Declare com.riseon.bootstrapper in package.json and RiseOn.Bootstrapper in the runtime asmdef references. Preserve ODIN_INSPECTOR constraints; a UPM dependency does not create an assembly reference. Implement ExecuteAsync and required stages/settings before enabling the step. Keep SDK/stage/step/settings in the pack namespace and BootStepSettings in the pack's settings asset.

Bootstrapper's generator retains the exact static SDK step. Developers create settings assets in Resources outside the package. Boot configuration is drawn only on Project Settings > RiseOn > Bootstrapper; pack pages link to the step. Add tests using RiseOn.Bootstrapper.Testing and its PrebuildSetup. Unity does not compile Templates~ automatically.
