# Agent Instructions

> **Last updated:** 2026-12-05

Script Tray puts Script Runner and Project Launcher in the Windows notification area. It runs entries you save in the app or read from a connected scripts repository. It is a WinForms app in C# 5 on .NET Framework 4.x, compiled by the `csc.exe` that ships with Windows. GitHub Releases distributes the portable exe and an Inno Setup installer. Run commands from the repository root in PowerShell.

Script Tray is built on the same base as [Snapshot](../snapshot) and [Display Control](../display-control) (window chrome, controls, display scaling, design rules). Its `Ui/` files, `Common/DisplayScale.cs` and `DESIGN.md` were copied from Snapshot, but it is not part of their shared-code check; see [Directory placement patterns](ARCHITECTURE.md#directory-placement-patterns).

## Documentation ownership

Each topic has one authoritative source. Read the relevant source before changing its area; follow its requirements and link to it rather than copying its rules into other documents.

| Source | Owns |
| --- | --- |
| [AGENTS.md](AGENTS.md) | Agent workflow, required reads, verification and document maintenance |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Features and their code, the notification-area design, data flow, file placement, what the app writes to disk and the registry, decisions and limits, testing and building |
| [DESIGN.md](DESIGN.md) | Visual design rules shared with the author's other apps: colour, typography, icons, spacing, layout, controls, behaviour and writing. Copied from Snapshot |
| [docs/overview.md](docs/overview.md) | Thai reader summary of `AGENTS.md` and `ARCHITECTURE.md`; not a source of truth |
| [CHANGELOG.md](CHANGELOG.md) | What changed in each version, for the user |
| [PRIVACY.md](PRIVACY.md) | What the app stores and runs; must change with any new file, registry value or process |
| [RELEASING.md](RELEASING.md) | Versioning, building release packages and publishing to GitHub |
| [README.md](README.md) | Build and use; links to the sources above and is not a source of truth |

These documents define the target standard. Existing code does not override a requirement: if code conflicts with a document, point out the discrepancy rather than weakening the rule to match the code. When documents disagree, follow the owning source and correct the duplicate within the task's scope.

## Updating these documents

- Choose the owning document from [Documentation ownership](#documentation-ownership) and update only it and the references to it. Keep one-off values in code.
- Do not add, remove or materially change a rule, section or contract on your own initiative; propose it and ask first. Keeping existing entries accurate after an authorized change (paths, file maps, renamed values) needs no approval.
- `DESIGN.md` is the family's shared design document: change it in Snapshot and Display Control first, following their `docs/shared-code.md`, then copy it here.
- Update the visible `Last updated` date in each changed `AGENTS.md`, `ARCHITECTURE.md` or `docs/` document to the Asia/Bangkok date of the edit (`YYYY-MM-DD`). `DESIGN.md` has no date. Do not change dates in untouched documents.
- Whenever `AGENTS.md` or `ARCHITECTURE.md` changes, update the matching part of [docs/overview.md](docs/overview.md) in the same task, in Thai and kept brief, and refresh its date.
- When a file is added, moved or removed, update the file map in [Directory placement patterns](ARCHITECTURE.md#directory-placement-patterns) in the same task.
- Verify local links and anchors before completing a documentation change.

## Before changing code

- For changes that affect responsiveness or RAM, read [Performance](ARCHITECTURE.md#performance) and time the affected action before and after on the same workload. Check idle CPU separately. Report elapsed time and, where relevant, CPU time, private bytes and working set, with the test machine or input and any gaps.
- Read the relevant sections of [ARCHITECTURE.md](ARCHITECTURE.md) before changing structure, and its [Directory placement patterns](ARCHITECTURE.md#directory-placement-patterns) before adding a file. Dependencies flow one way, as that section shows.
- Before changing a file in `Ui/` or `Common/DisplayScale.cs`, check whether Snapshot's copy has moved on; prefer copying its newer version over editing here, so the apps keep looking the same. A fix made here belongs in Snapshot and Display Control too: say so.
- Before changing UI, read [DESIGN.md](DESIGN.md). Sizes are written in 96-DPI pixels through `DisplayScale`, fonts come from `Theme`, and controls come from `src/Ui/`; do not create fonts or colours in a feature.
- Before changing the tray icons, their menus or anything that opens from them, read [Notification area](ARCHITECTURE.md#notification-area). The menus are `ContextMenuStrip`s that Windows opens and closes; do not replace them with a custom window or custom dismiss logic.
- Before changing how entries are listed or run, read [Decisions and limits](ARCHITECTURE.md#decisions-and-limits): `launchers.js` in the scripts repository owns the `menu.txt` and `commands.txt` formats, and this app does not parse them.
- Before changing the installer or anything the app writes or starts, read [Runtime footprint](ARCHITECTURE.md#runtime-footprint) and [Uninstall](ARCHITECTURE.md#uninstall), and update [PRIVACY.md](PRIVACY.md) with any new file, registry value or process.
- Every user-visible string goes through `Loc.T` and exists in English and Thai.
- The compiler is C# 5: no `?.`, `$""` or `=>` members.
- A change the user can notice gets a line in the top section of [CHANGELOG.md](CHANGELOG.md).

## Commands and verification

| Command | Purpose |
| --- | --- |
| `.\build.ps1 -Test` | Compile and run `tests/SelfTests.cs`; renders windows and menus to `tests/out/*.png`. Needs Node.js on `PATH` |
| `.\build.ps1` | Build `ScriptTray.exe` in the repository root |
| `.\build.ps1 -Output dist\x.exe` | Build elsewhere, for example while the app is running |
| `& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\ScriptTray.iss` | Build the installer into `dist\` from `ScriptTray.exe` (build that first). Needs Inno Setup 6; run from PowerShell, not Git Bash, which rewrites its `/` arguments |

- Run `.\build.ps1 -Test` after every code change. For a UI change, look at the affected renders in `tests/out/` in both themes and both languages.
- New logic gets a self-test. A bug fix gets a test that fails without the fix. Never weaken or delete a test to make it pass.
- Report what the self-tests cannot cover (see [Testing](ARCHITECTURE.md#testing)) and whether you tried it by hand.
