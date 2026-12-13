<div align="center">
  <img src="assets/gimdeks-mark.png" width="120" alt="GimDeks logo" />
  <h1>GimDeks: Game Collection Manager for Excel Power Users</h1>
  <p><b>Track a game collection across every drive with automatic capacity totals,<br/>storage limits, and one-click Excel import and export. Offline by default.</b></p>
  <a href="https://github.com/nekonaru/gimdeks/releases/latest"><img src="https://img.shields.io/github/v/release/nekonaru/gimdeks?style=flat-square" alt="Release" /></a>
  <a href="https://github.com/nekonaru/gimdeks/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/nekonaru/gimdeks/ci.yml?branch=main&style=flat-square" alt="CI" /></a>
  <a href="https://github.com/nekonaru/gimdeks/releases/latest"><img src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square" alt=".NET" /></a>
  <a href="https://github.com/nekonaru/gimdeks/releases/latest"><img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?style=flat-square" alt="Platform" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green?style=flat-square" alt="License" /></a>
  <img src="https://img.shields.io/badge/status-active-brightgreen?style=flat-square" alt="Status" />
</div>

<br />

**English** | [Bahasa Indonesia](README.id.md)

> [!NOTE]
> GimDeks is built for one person managing a personal game collection on a Windows PC. It replaces the Koleksi_Game.xlsx spreadsheet with an app that reads and writes the same file. It works fully offline; the only network feature is the opt-in Steam cover fetch.

---

## Table of Contents

- [About](#about)
- [Screenshots](#screenshots)
- [Features](#features)
- [Requirements](#requirements)
- [Installation](#installation)
- [Usage](#usage)
- [Data Sources](#data-sources)
- [Project Structure](#project-structure)
- [Development](#development)
- [Testing](#testing)
- [Security](#security)
- [Continuous Integration](#continuous-integration)
- [FAQ](#faq)
- [Author](#author)
- [License](#license)

---

## About

GimDeks manages a game collection across multiple drives (external HDDs, laptop HDDs, and a laptop SSD) and recalculates every total automatically. Your old Excel file (Koleksi_Game.xlsx) imports in one click with a full preview, and exports back out with the same layout and live total formulas.

> _"Your game shelf, without the spreadsheet."_

---

## Screenshots

<div align="center">
  <img src="assets/screenshots/dashboard.png" width="480" alt="Dashboard on first launch" />
  <img src="assets/screenshots/importexport.png" width="480" alt="Import / Export screen" />
</div>

*Dashboard on first launch, before a collection is imported (left), and the Import / Export screen (right).*

---

## Features

### Importing and exporting Excel

| Feature | Description |
| --- | --- |
| **One-click import** | Reads the Koleksi_Game.xlsx layout (all sheets, both number decimal cultures) in under a second. |
| **Import preview** | Shows detected storages, games, skipped sheets, and warnings before anything is stored. |
| **Two import modes** | `Gabung` (merge, skips duplicates) or `Ganti Semua` (replace everything, with automatic backup first). |
| **Ringkasan verification** | After import, every per-storage count and GB total is compared against the Ringkasan sheet and differences are shown. |
| **Excel export** | Writes the same layout back out: one sheet per storage with a live formula row, plus Ringkasan, Dikecualikan and Game Dieliminasi. |
| **CSV export** | The whole catalog exports to a semicolon-separated UTF-8 CSV with a BOM: same data, plus the storage name and tag list. |
| **Roundtrip safe** | Export, then re-import, yields the same data. Covered by a test. |
| **Drag and drop import** | Drop Koleksi_Game.xlsx anywhere on the window: the path is pre-filled and the preview opens automatically. |

### Managing the collection

| Feature | Description |
| --- | --- |
| **Dashboard** | One card per storage: game count, GB used, remaining space, progress bar, and a badge when the storage is over its limit. |
| **Game list** | Sortable, searchable, filterable table (status, storage, size range) with virtualization for thousands of games. |
| **Undo from log** | Restore previous values, tags, and custom fields from any edit entry. |
| **Draggable widgets** | Reorder dashboard cards by dragging their titles. The order is remembered. |
| **Inline name editing** | Edit game names and versions in place with double-click or F2. |
| **Undo from log** | Restore previous values from any edit entry in the activity log. |
| **Colored tag chips** | Tag colors chosen in Settings are visible as chips in the game grid. |
| **Choose the keeper** | Pick which duplicate survives before merging a group. |
| **Per-game weekly target** | Each game can carry its own weekly minute goal. |
| **Complete highlighting** | Every match, regex match, and fuzzy letter is emphasized in the grid. |
| **Weekly goal progress** | Dashboard tracks minutes played this week against your goal. |
| **Safer launching** | Disconnected linked drives stop a launch with a clear reason. |
| **System tray** | Tray icon with Quick Play, one-click backup, and optional minimize to tray. |
| **Search highlighting** | The matched text is emphasized in the Name and Version columns. |
| **Inline editing** | Edit size, rating and priority directly in the grid. |
| **Launch queue and reminders** | Queue selected games, get reminded on long sessions, and see session statistics. |
| **One-click health fixes** | Fix misplaced games and missing backups from the Health page, then export a report. |
| **Duplicate merge** | Combine tags, play time, and notes into the keeper game. |
| **Tag manager** | Rename or merge tags while keeping the links on games. |
| **Accessibility controls** | UI font scale from 100 to 150 percent and a high contrast mode. |
| **Ignore findings** | Hide known health issues and keep duplicate pairs you want to retain. |
| **Move simulation** | See the target capacity before moving games between storages. |
| **Undo last import** | Restore the automatic snapshot taken before the most recent import. |
| **Export current view** | Export only the rows visible under the active filters. |
| **Dry run launch** | Inspect executable, arguments and working folder before starting anything. |
| **Automation rules** | Define conditions and actions that update local game fields on demand. |
| **Save and mod manager** | Track local save folders and mods per game from the detail window. |
| **Capacity chart** | Dashboard bars show used capacity per storage. |
| **Detached game list** | Ctrl+Shift+D opens the list in a second window for dual monitors. |
| **Fuzzy search** | Short fragments find games by subsequence. |
| **Quick Play window** | Ctrl+M opens an always-on-top favorite launcher with its own random pick. |
| **HTML report** | Export a printable collection report from Statistics. |
| **Activity log** | Every edit is recorded with time and detail in a System page. |
| **Launch profiles** | Several local executables per game, each with a name and arguments. |
| **Custom fields** | Define your own fields in Settings and fill them in the game editor, locally only. |
| **Collection bundle** | Export and import the whole offline collection as a checksum-verified zip. |
| **Cover shelf view** | Switch to a cover grid with grouping and one-click detail. |
| **Sectioned navigation** | Collection, Play, Maintain and System groups keep the sidebar scannable. |
| **Undo and redo** | Reverse edits with Ctrl+Z and repeat them with Ctrl+Y. |
| **Getting started journey** | Dashboard shows the next best step from import to first play session. |
| **CRUD with multi-select** | Add, edit, delete, move between storages, and change status in bulk with confirmation. |
| **Double-click to edit** | Double-click a game row to open the editor. |
| **Mark played through in bulk** | Select several games and toggle their played-through flag at once, right from the toolbar. |
| **Random pick** | Can not decide what to play? The dashboard picks one of your downloaded, unfinished games at random and highlights it in the game list. |
| **Settings and onboarding** | Configure thresholds, retention, theme and language, with a first-run language wizard. |
| **Incremental import** | Preview new and changed rows, then add only new games without overwriting notes. |
| **CSV import** | Import the semicolon CSV exported by GimDeks back into the collection, with backup and duplicate protection. |
| **Capacity trend** | Daily snapshots show how total collection size changed since the last recorded day. |
| **Screenshot gallery** | Add local images to a game and browse them in its detail window. Files stay on disk. |
| **Backup Manager** | Create, preview and restore local database snapshots from one page. |
| **Advanced search and saved filters** | Search by name, regex, notes and size range, then save the filter for later. |
| **Play sessions** | Launching starts a tracked session. Duration and history appear in the game detail panel, and total time is sortable in the list. |
| **Favorites and rating** | Mark favorites, rate games from 0 to 5, set priority, and sort or filter by them. |
| **Quick search** | Press Ctrl+P to find any game or common action from one keyboard-driven palette. |
| **Installed game scanner** | Scan a drive or folder for local `.exe` files and link them to games without a launch path. The scan only reads files and never starts a program. |
| **Health Check** | One page scans for over-limit storages, disconnected drives, duplicates, zero-size games, stale backups, and a missing Excel source, with links straight to each fix. |
| **Local launcher** | Store a game's local `.exe` path and launch it from the toolbar or right-click menu. A play count and last played time are recorded. |
| **Storage management** | Add and edit storages: capacity, per-drive limit (default 900 GB for 1 TB external HDDs), and type. |
| **Over-limit warnings** | Any storage whose counted total passes its limit shows a warning badge. Exactly at the limit is fine. |
| **Excluded and eliminated** | Dedicated screens for online/mobile/free games and eliminated games, with restore to a storage. |
| **Duplicate detection** | Finds duplicate games (case, punctuation and version numbers ignored) and resolves them per group. |
| **Version split** | One action splits a trailing version like `v1.7` out of the game name into the Versi column. |
| **Statistics page** | Collection totals, per-storage share, 10 biggest games, average size, and completion progress. |
| **Tags and completion** | Custom comma-separated tags and a played-through flag per game, both filterable; completion stats on the statistics page. |
| **HDD distribution suggestion** | Proposes a download order that packs Belum Download games into your HDDs without breaking the limit. |
| **History** | Every move between storages is recorded and shown per storage. |
| **Keyboard shortcuts** | `Ctrl+1` to `Ctrl+9` switch pages, `Ctrl+F` searches, `Ctrl+N` adds a game, `Ctrl+E` exports, `Ctrl+T` toggles the theme. |

### App experience

| Feature | Description |
| --- | --- |
| **Offline by default** | Single SQLite file in `%LOCALAPPDATA%\GimDeks`. No account, no telemetry, no required network calls. |
| **Backup and restore** | One-click database backup (or automatic before import) and restore from a `.db` copy. |
| **Dark and light theme** | Toggle in the sidebar; your choice is remembered. |
| **Portable mode** | Move the data folder next to the app with one toggle; the database and settings travel with an external drive. |
| **Steam cover art (opt-in)** | Searches Steam for the game and downloads its header art as the cover; the game title is the only data sent, and nothing happens without an explicit click. |
| **Bilingual UI** | Bahasa Indonesia or English, toggled from the sidebar; the choice is remembered. Numbers follow the active language on screen; the database stays culture-invariant. |
| **Safe by default** | No change is overwritten without a backup and confirmation; deletes always ask first. |

---

## Requirements

### To run (prebuilt)

| Dependency | Minimum Version | Notes |
| --- | --- | --- |
| **Windows** | 10 version 1809 or later, or Windows 11 | x64 |
| **.NET runtime** | None | The release exe is self-contained |
| **Koleksi_Game.xlsx** | Any Koleksi_Game.xlsx in the original layout | Only needed for importing |

> [!TIP]
> Users who do not want to build from source can download `GimDeks-win-x64.zip` from the [latest release](https://github.com/nekonaru/gimdeks/releases/latest).

### Never used a terminal? Start here

<details><summary><b>Open a terminal on Windows</b></summary>

1. Press `Win + R`.
2. Type `powershell` and press Enter.
3. A blue window opens. You can now type commands.
4. Close it with `exit` or the X button.

</details>

### To build from source

| Dependency | Minimum Version | Notes |
| --- | --- | --- |
| **Windows** | 10/11 | Required for WPF |
| **.NET SDK** | 10.0 | Builds the `net10.0` projects |
| **Git** | 2.x | To clone the repo |

---

## Installation

### Option A: Download the executable (easiest)

1. Go to the [latest release](https://github.com/nekonaru/gimdeks/releases/latest).
2. Download `GimDeks-win-x64.zip` and extract it anywhere (it contains `GimDeks.exe` and an `assets` folder; keep both together).
3. Run `GimDeks.exe`. No installation wizard needed.
4. Your data lives in `%LOCALAPPDATA%\GimDeks`. Copy the folder to back up everything manually.

> [!IMPORTANT]
> Windows SmartScreen may warn about an unsigned binary. GimDeks is open source; you can inspect the code on GitHub and build it yourself instead (Option B).

### Option B: Build from source (for development / to read or change the code)

#### 1. Get the code

<details><summary><b>I have Git installed</b></summary>

```bash
git clone https://github.com/nekonaru/gimdeks.git
cd gimdeks
```

</details>

<details><summary><b>I don't have Git</b></summary>

1. Open https://github.com/nekonaru/gimdeks in your browser.
2. Click `Code` then `Download ZIP`.
3. Extract the ZIP and open the folder.

</details>

#### 2. Build and verify

> [!IMPORTANT]
> The solution targets .NET 10. Restore must finish without errors.

```bash
dotnet restore GimDeks.slnx
dotnet test GimDeks.slnx
```

#### 3. Build and run the app

```bash
dotnet build src/GimDeks.App -c Release
dotnet run --project src/GimDeks.App
```

---

## Usage

### First launch

1. Open GimDeks. You land on the Dashboard (empty at first).
2. Click `Import / Export` in the sidebar.
3. Click `Pilih File...` and choose your `Koleksi_Game.xlsx`.
4. Click `Lihat Pratinjau` and check the summary (10 storages, 169 games, verification rows marked Cocok).
5. Click `Impor Sekarang`. A backup is made automatically first.
6. Go back to `Dashboard`. All storages and totals are now there.

> [!NOTE]
> Importing with `Ganti Semua` erases the current collection before importing. Importing with `Gabung` keeps existing games and skips duplicates. Backup happens automatically before any import.

### Everyday use

- **Dashboard**: click any storage card to open its game list.
- **Daftar Game**: search, filter by status/storage/size, add, edit, delete, move, or change status of games, including bulk selection. Double-click a row to open the editor. Your selection survives every refresh.
- **Storage**: manage capacities and limits, see per-storage stats and move history, or move many games at once.
- **Dikecualikan / Dieliminasi**: keep the online and removed games out of capacity math; restore them into a storage when they come back.
- **Duplikat**: find near-identical games and delete or mark them eliminated per group.
- **Saran HDD**: get a size-descending packing plan that keeps every HDD under its limit.
- **Drag and drop import**: drop `Koleksi_Game.xlsx` anywhere on the window. The path is filled in and the preview opens automatically.
- **Export**: write the collection back to `.xlsx` with the original layout and live formulas.
- **Language**: click the `ID` / `EN` button in the lower-left sidebar to switch the whole UI between Bahasa Indonesia and English. The choice is remembered.

---

## Data Sources

| Purpose | Source |
| --- | --- |
| Game collection data | Your `Koleksi_Game.xlsx` (local file, imported by you) |
| App state | SQLite database at `%LOCALAPPDATA%\GimDeks\gimdeks.db` |
| Backups | `%LOCALAPPDATA%\GimDeks\backups\gimdeks-backup-*.db` |
| Settings | `%LOCALAPPDATA%\GimDeks\settings.json` (window size, theme, language) |
| Cover art | `%LOCALAPPDATA%\GimDeks\covers\` (only if you fetch Steam covers) |

> [!NOTE]
> GimDeks works fully offline. The only optional network call is the Steam cover fetch, and only when you explicitly ask for a cover for a game you own. The game title is the only data sent.

---

## Project Structure

```
gimdeks/
  GimDeks.slnx                    # solution
  assets/                         # brand assets (mark, icon, lockups)
  src/
    GimDeks.App/                  # WPF app (Views, ViewModels, DI, Resources/)
    GimDeks.Core/                 # models, rules, interfaces (no WPF, no SQLite)
    GimDeks.Data/                 # SQLite, repositories, migrations, backup
    GimDeks.Excel/                # Excel importer/exporter
  tests/
    GimDeks.Tests/                # xUnit tests (import, capacity rules, roundtrip)
  .github/workflows/              # CI and release pipelines
  README.md                       # English documentation (this file)
  README.id.md                    # Bahasa Indonesia translation
```

---

## Development

### Adding a user-facing string

1. Add or reuse a `Ui_` key. The same key, order and line goes into both `src/GimDeks.App/Resources/Strings.id.xaml` and `Strings.en.xaml`.
2. Bind it in XAML with `{DynamicResource Ui_YourKey}`, or read it in code with `Services.Loc.Get("Ui_YourKey")` / `Services.Loc.Format`.
3. Check the app in both languages before committing. Do not put logic in code-behind files; use the view model.

### Changing the schema

1. Append a new migration to `src/GimDeks.Data/DatabaseInitializer.cs`; never edit an existing one.
2. Bump the `PRAGMA user_version` target accordingly and add tests.

### Changing the import/export layout

1. Read `src/GimDeks.Excel/ExcelImporter.cs` and `ExcelExporter.cs` first.
2. Keep the "read by pattern, not by position" rule.
3. Update the roundtrip test if semantics change.

> [!WARNING]
> Generated files (`.g.cs`, `.baml`) under `obj/` are rebuilt automatically. Never edit them by hand.

---

## Testing

Short intro: tests are xUnit and live in `tests/GimDeks.Tests`. They cover capacity math (including the exact-900-GB edge), decimal parsing on invariant and id-ID cultures, the importer (with an in-memory workbook), export roundtrip, and the schema migrations.

```bash
dotnet test GimDeks.slnx
```

| Check | Requirement |
| --- | --- |
| Unit tests | All pass |
| Analyzer / linter | Zero errors |
| Build (Release) | Zero errors |
| Coverage gate in CI | At least 75% line coverage on Core/Data/Excel |

Lint configuration is the default C# recommended set; the solution builds warning-free.

---

## Security

GimDeks is offline by default: it makes no network requests unless you explicitly fetch a Steam cover, and that call sends only the game title you picked. Your game collection stays on your PC in a single SQLite file under `%LOCALAPPDATA%\GimDeks`, and every import is preceded by an automatic database backup. Dependencies are audited in CI and the release workflow; secrets are scanned before every change merges. The release binary is unsigned; verify the `GimDeks-win-x64.zip` download against `SHA256SUMS.txt`, or build from source with Option B above.

> [!NOTE]
> To report a vulnerability privately, use the route in [`SECURITY.md`](SECURITY.md).

---

## Continuous Integration

| Workflow | Purpose |
| --- | --- |
| `.github/workflows/ci.yml` | Restore, Release build, tests with coverage, dependency audit, secret scan |
| `.github/workflows/release.yml` | On `v*` tags: test, publish self-contained single-file `win-x64`, package zip, generate release notes from changelogs, attach to GitHub Release |

The default branch is protected: CI must pass and the owner merges with 0 required approvals (single-maintainer repo). Releases are cut from green tags only.

---

## FAQ

<details><summary><b>Where is my data stored?</b></summary>

```
%LOCALAPPDATA%\GimDeks\gimdeks.db
%LOCALAPPDATA%\GimDeks\settings.json
%LOCALAPPDATA%\GimDeks\backups\
```

Copy the whole folder to move everything to another PC.

</details>

<details><summary><b>Will it mess up my Excel file?</b></summary>

No. Import reads the file; export writes a new file wherever you choose to save it. Your original is never edited.

</details>

<details><summary><b>Can I import my existing Koleksi_Game.xlsx?</b></summary>

Yes. Use the original file layout. The importer detects sheets by content and reports anything it skipped on the preview screen.

</details>

<details><summary><b>Numbers show as 32,2 on screen but 32.2 in the file. Is that a bug?</b></summary>

No. On screen, numbers use the culture of the active UI language (Indonesian formatting with a decimal comma in Bahasa Indonesia, English formatting in English). In the file and the database, invariant culture is used. Parsing handles both.

</details>

<details><summary><b>Why does it need a WebView/free fonts/network?</b></summary>

It doesn't. GimDeks works fully offline. The only network call is the optional Steam cover fetch, and only when you click to fetch a cover. Everything else runs on your machine.

</details>

<details><summary><b>Is GimDeks on the Windows Store?</b></summary>

Not yet. Download the release zip from GitHub instead.

</details>

---

## Author

<div align="center">

| [![Nicolas Dwi Dharma](https://github.com/nekonaru.png?size=100)](https://github.com/nekonaru) |
|:---:|
| **[Nicolas Dwi Dharma](https://github.com/nekonaru)** |

</div>

---

## License

Distributed under the **MIT License**. See [`LICENSE`](LICENSE) for more information.
