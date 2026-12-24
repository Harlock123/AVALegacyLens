# AGENTS.md

Notes for anyone, human or AI agent, changing this code. `README.md` covers what the program does; this file covers
how the code is put together and the rules that keep it working.

## What this is

A legacy system analyzer in C# on .NET 10 and Avalonia 11.3: it scans a folder of old code (VB.NET, C#, VB6, T-SQL,
config files) and optionally a live SQL Server's schema into a system map of nodes and links, and shows it. It is the
first step of a re-implementation: find out what the old system does, then rebuild it (and prove parity with AVAParityCheck).

## Commands

```bash
dotnet build AVALegacyLens.slnx
dotnet test AVALegacyLens.slnx
dotnet run --project src/AVALegacyLens [folder | file.lens]
LENS_DUMP=/tmp/map.txt dotnet test --filter Dump      # every node and link of the sample, as text
LENS_SHOTS=/tmp/shots dotnet test --filter Screenshots # the README's pictures, headless
LENS_TEST_MSSQL="Server=localhost,11435;User Id=sa;Password=…;TrustServerCertificate=True" dotnet test   # live SQL Server test
dotnet run --project src/AVALegacyLens -- --mcp --root samples/ClinicLegacy        # the MCP server on stdio
dotnet run --project src/AVALegacyLens -- install-desktop                          # Linux: add it to the app launcher
LENS_LIVE_SERVER=http://localhost:11434 LENS_LIVE_MODEL=qwen3:1.7b dotnet test --filter LiveModelTests
LENS_UIDESIGNER=…/AVAUIDesigner LENS_PARITYCHECK=…/AVAParityCheck dotnet test --filter HandoffTests   # the hand-offs open in the other apps
```

`dotnet test | head` stalls: write the output to a file and grep it.

## Layout

- `Directory.Build.props`: net10.0, nullable on, for everything. `src/AVALegacyLens.Core` also has warnings as errors.
- `src/AVALegacyLens.Core/`: scanning, with no Avalonia code.
  - `Model/SystemMap.cs`: `Node` (id, kind, name, parent, file and lines, props), `Edge` (from, to, kind, certainty,
    where it was seen), `SystemMap` (lookups both ways, children, paths). `Model/LensFile.cs`: the .lens file (JSON).
  - `Scanning/SourceFiles.cs` (finding projects and files; reading project files; reading text that may be
    Windows-1252), `LineCounter.cs`, `DotNetReader.cs` (Roslyn, VB.NET and C#; raises `TypeRead` and `MemberRead` for
    the readers that add to it), `WinFormsReader.cs` (controls from `InitializeComponent`, handlers from `Handles`,
    `AddHandler` and `+=`, control uses), `Scanner.cs` (puts it together).
  - `Sql/`: `SqlNames` (ids `db:schema.name`, lower case; display names), `SqlReader` (ScriptDom: definitions from
    scripts split at GO, then `AnalyzeModules` reads bodies; `AnalyzeSql` reads SQL from code; a rough regex reading,
    marked Guessed, for dynamic SQL), `EmbeddedSqlReader` (SQL strings in VB/C#, concatenation → Guessed and
    `sqlBuiltByHand`; procedure names given to a *Command), `DatabaseReader` (a live SQL Server's catalog: never rows).
  - `Vb6/Vb6Reader.cs`: VB6 projects (.vbp), forms' controls from their headers (twips → pixels, containers, control
    arrays), procedures read line by line (logical lines, comments stripped), handlers by name (`cmdSave_Click`), calls
    and `New` matched by name across the project (always `ByName`), SQL and connection strings in strings, risks
    (`On Error Resume Next`, `GoTo`, hard-coded passwords and shares).
  - `Secrets.cs`: `Mask` runs over every snippet and note the map keeps.
  - `Config/ConfigReader.cs`: connection strings (password never kept), settings (secrets masked), outside systems
    (shares, web addresses) and code that uses them.
  - `Inventory.cs`: counts, lines by language, project sizes, the most complex methods. `Usage.cs`: writers and readers.
    `Neighbourhood.cs`: an item's neighbourhood in columns, for the Graph tab.
  - `Handoff/`: `ParityPlan` (an AVAParityCheck suite: a check per table the live code writes and per procedure that
    returns rows; connections named "old" and "new", never connection strings), `AxamlDraft` (an old screen as an
    Avalonia window for AVAUIDesigner: a Canvas with the same places and sizes, events in comments).
  - `Findings/`: `Finding` (rule, dead code or risk; its `Id` is kind|category|node|line so marks survive a rescan),
    `DotNetRules` (validations, notices, decisions, limits in VB.NET/C#), rules in `SqlReader` (RAISERROR/THROW in IF,
    CASE, CHECK) and `Vb6Reader` (MsgBox/Exit, guards, Select Case), `Analysis` (reachability from entry points →
    dead code; risks from the props readers set), `Estimate` (person-days from stated weights, dead code left out),
    `Report` (HTML page and Excel workbook).
  - `Trace.cs`: forward (screen → controls → handlers → calls…) and backward (code → callers → handlers → controls →
    screens → whatever opens them), breadth first, cut at a depth and a step count, repeats marked.
- `src/AVALegacyLens.Mcp/`: the MCP server, no Avalonia.
  - `LensTools.cs` (the tools: every map read runs on the host's thread through `OnMap`, which scans the working folder
    first if nothing is open; `Write` writes only new files through `Workspace`), `LensTools.Orchestration.cs` (batch,
    steps files, checkpoints of the scan, its marks and the view).
  - `Hosting.cs`: `ViewState`, `ViewPicture` and `IViewPainter`, `IExplorerSession` (the view, the map, the databases
    the person added, which agents use but never see), `ExplorerHost`, `HeadlessSession`.
  - `LensServer.cs`: the instructions every agent is told, the argument checks, the recording of calls. `Recipes.cs`:
    the 8 recipes. `LiveListener`, `LiveBridge`, `NetworkListener`, `McpCommandLine`, `Workspace` and `Json` are
    AVAHL7Explorer's (and AVAQueryBuilder's) with the names changed: fix them together.
- `src/AVALegacyLens/`: the window, built in code with no XAML (`MainWindow.cs`, `MainWindow.Trace.cs`,
  `MainWindow.Findings.cs` with `FindingsView`, `MainWindow.Graph.cs` with `GraphView`, `MainWindow.Agents.cs`,
  `ConnectionDialog.cs`, `ViewPainter.cs`, `Look.cs`). `Agents/`: `Chat/` and `ChatPanel.cs` are copies of
  AVAHL7Explorer's (themselves AVA Modeler's `AVAModeler.Chat`) with this app's wording: a fix there may be wanted here. `LiveAgents.cs` (`WindowSession`: agents
  work on the window's map), `AgentMain.cs` (`--mcp`: Avalonia headless with Skia), `AgentSettings.cs`.
- `tests/AVALegacyLens.Tests/`: xUnit v3 on Avalonia.Headless. `Samples.cs` scans the sample once for every test.
  `Agents/AgentTests` (every tool, the no-leak test, every recipe, the chat on `FakeModelServer` and
  `FakeMessagesServer`), `LiveAgentTests` (the pipe and network doors), `HandoffTests`, `Screenshots` and
  `Agents/LiveModelTests` (opt-in).
- `Screenshots/`: the README's pictures (`LENS_SHOTS`; the hand-off drafts come from `HandoffTests` with
  `LENS_UIDESIGNER` set too).
- `samples/ClinicLegacy/`: the invented sample system.

## Rules that keep it working

- **Core stays free of Avalonia.** Everything worked out from code belongs in Core, where tests check it without a window.
- **The scan is deterministic and done by code.** The same folder gives the same map. A model may explain the map; it
  never makes it up.
- **Ids are stable.** Code nodes are `<project key>:<documentation id>` (`ClinicApp:M:ClinicApp.BillingRules.PostCharge(…)`);
  files `file:<relative path>`; projects `project:<relative path>`; controls `<form id>#<name>`. Marks kept in a .lens file depend on them.
- **Every link says how sure it is.** `Resolved` when the compiler bound it, `ByName` when matched by name, `Guessed`
  for anything worked out from strings. Never present a guess as a fact.
- **Findings are bounded by tests.** `FindingsTests` lists every rule, dead item and risk the sample has: a change
  that finds more (a false hit) or fewer fails it. Add to the sample and the list together.
- **Readers set facts, Analysis judges.** Readers put facts on nodes (`sqlBuiltByHand`, `onErrorResumeNext`,
  `hardCodedPassword`, `override`…); `Analysis.Run` turns them into findings after every scan.
- **No secret reaches an agent.** Every snippet, note, property and source line an agent gets goes through
  `Secrets.Mask`; connection strings the person added are never in an answer. `AgentTests.No_tool_result_…` calls
  every tool on the sample (with a database password in the session) and reads every file they write: a new tool goes
  into it, and a new kind of secret into `Secrets` and the test's list.
- **New tools** need `[Description]` on the tool and every parameter (snake_case names), the right `ReadOnly`
  annotation (the chat takes a reply checkpoint before the first call that isn't read-only), a place in
  `AgentTests.ToolNames`, a test, and a line in the README. Recipes are run call by call by `AgentTests`.
- **No real model, keys or user settings in tests.** `SettingsIsolation` points `AgentSettings.FolderOverride` at a
  temporary folder; chat tests answer from the fake servers.
- **Hand-offs are proved in the apps that take them.** `HandoffTests` opens every draft in AVAUIDesigner and the
  parity plan in AVAParityCheck, through their own MCP servers, when their paths are given: run it after changing
  either format.
- **Every link joins two nodes**: `SystemMap.RemoveDangling` runs at the end of a scan.
- **Paths in the map are relative to the scanned folder**, with forward slashes; lines count from 1.
- **Schema, never data.** `DatabaseReader` queries catalog views only; connection strings are never stored (the map
  names a database by server and catalog). Config passwords and secret settings are masked as they're read; a test
  checks no sample password reaches a .lens file.
- **SQL scans in order**: every definition (scripts, then databases) before any body or code is read, so references
  resolve; a stand-in made for a name seen before its definition is replaced, keeping its links.
- **VB6 files are Windows-1252 with CRLF** (`.gitattributes` keeps them byte for byte); read them through
  `SourceFiles.ReadText`.
- **No real code or data in the repository.** The sample is invented; its config's passwords are made up for the tests.
- **The icon** is drawn in `src/AVALegacyLens/Assets/Icon/AppIcon.svg` (and `AppIcon-small.svg` for 16 to 24 px);
  run `Assets/Icon/make-icons.sh` after changing either and commit the `.ico`, `.png` and `.icns` it writes. Every
  window gets the icon from a style in `App.cs`, so new windows and dialogs need nothing. The macOS builds are
  made on a `macos-15` runner: `build.yml` puts the program in `AVALegacyLens.app/Contents/MacOS` with
  `packaging/macos/Info.plist` (`__VERSION__` filled in from `Directory.Build.props`), seals the bundle with an ad hoc
  `codesign`, and starts the arm64 one with `--version`. CI checks every Windows `.exe` embeds the icon
  (`tools/check_exe_icon.py`) and every program is one self-extracting file (`tools/check_single_file.py`); keep both.
  `--version`/`-v` prints `AVALegacyLens <version>` with no window. Tagged releases start their notes with
  `packaging/release-install.md`; each build job attaches its own file to the release (no Actions artifacts: the
  account's artifact storage is full). On Linux, `AVALegacyLens install-desktop` (`DesktopEntry.cs`, run by
  `Program` before any window) writes a desktop entry whose `StartupWMClass` is the window's X11 class, `AVALegacyLens`.

## Making a change

- Run `dotnet test` after any change.
- Pushes to `main` publish builds to the rolling `latest` pre-release; a `v*` tag makes a proper release.
