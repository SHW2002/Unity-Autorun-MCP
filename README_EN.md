# Unity Autorun Tool

[中文（默认）](./README.md) | [English](./README_EN.md)

Unity Autorun Tool automates Unity Editor workflows using reusable C# business scripts. An external AI reads the host project's sources and runtime evidence, Unity compiles and executes the scripts, and MCP exposes script management, tracked results, UIState, and basic interactions.

## Recent updates (0.3.x)

The current package version is **0.3.20**. Workflows use compiled C# scripts with explicit starting conditions and observable assertions.

- `0.3.20` refreshes script run status immediately and collapses failure notices after 8 seconds. Full reports remain available in run details.

- `0.3.19` adds `autorun-smoke-test`, built-in case labels on Game View clips, and optional FFmpeg stitching.

- `0.3.18` lays out the script graph as compact cards with collapsible right-angle branches.

- `0.3.17` shows reuse relationships across the whole script catalog and marks cold-start business flows in the picker.

- `0.3.16` corrects the version reported in Bridge status.

- `0.3.15` adds a script logic graph with ordered sibling dependencies and collapsible child dependencies.

- `0.3.14` combines script generation and execution in `auto-run`. It reuses matching scripts, composes uncovered steps, and can leave Play Mode when a self-test requires it.

- `0.3.13` fixes upside-down Game View recordings by correcting frame orientation before applying the watermark.

- `0.3.12` simplifies the script picker to two levels: business category and script. Filter labels and default categories are in Chinese.

- `0.3.11` adds built-in Game View recording from the editor, MCP, and CLI. It saves silent, watermarked MP4 files. The three script Skills prefer it for requested video evidence.

- `0.3.7`: Align UPM package metadata with the Bridge and MCP versions, including the script-result and service-recovery fixes from 0.3.6.

- `0.3.6`: Run summaries and errors follow the selected script; historical details never replace its latest status. Bridge startup failures retry in the background, and explicitly running a script restores the service automatically.

- `0.3.5`: Bridge starts automatically with the editor and restores after reload. Retaining the legacy `_scriptSearch` serialized field prevents existing configuration windows from aborting before applying run parameters. Configuration generation, validation, and UPM release rules are clarified.

- `auto-run` reuses existing scripts, fills gaps, and self-tests the flow. `edit-script` maintains a specified existing script. The self-test rules can be installed in the host's `AGENTS.md`.
- The script panel brings together run actions, step logs, and results. Cold-start scripts declaring `PreparePlayMode=true` support `Start Game & Run`; completion and failure preserve the game state.
- Scripts can declare a host configuration menu and expose an “打开配置界面” (Open configuration) action before a run.
- Default screenshots use a temporary directory with cleanup on later default captures. Specify a save path when evidence needs to be retained.

## Quick installation

Requires Unity 2021.3 or newer, [Git](https://git-scm.com/downloads), and the [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0).

1. Open `Window > Package Manager` in Unity.
2. Select `+ > Add package from git URL...` and enter:

   ```text
   https://github.com/SHW2002/Unity-Autorun-MCP.git
   ```

3. Wait for import and compilation, then open `Window > Auto Run Window`.
4. Expand `Connection > MCP Settings & Diagnostics`, then press `Tools > Publish MCP` to build the current server.
5. Under `Install` in the expanded section, select the project's `.codex` or Claude Code `.claude` directory, then press `Install MCP` and `Install Skills`.
6. To make agents check existing scripts before game/UI self-tests, press `Install Agent Rules` in the separate `Agent Rules` row. It writes instructions to `AGENTS.md` at the current host Unity project root, independently of the client directory and `Install Skills`.
7. Reconnect the AI client. Confirm `Bridge` is `Running` and `Processes` shows its MCP process. Check the MCP and Skill versions and installation states under `Versions`.

Bridge starts automatically with the Unity Editor once compilation and asset importing finish. It restores after assembly reload and retains the selected port for the current session. A manual `Stop` remains in effect for that session; manual `Start` or the next Unity launch enables it again.

`Install Skills` installs `auto-run`, `edit-script`, and `autorun-smoke-test` into `.agents/skills/` beside the selected `.codex` directory, or into `.claude/skills/` for Claude Code. It validates and stages the whole batch before replacing installed versions, rolls back the entire batch on an exchange failure, and stops when a newer version is already installed.

For Claude Desktop, select the directory containing `claude_desktop_config.json` and install MCP only. The Desktop target does not load filesystem Skills from that directory.

Click `查看脚本逻辑图` at the bottom of the script panel to see relationships across all registered scripts. Follow a branch down to its callers. A ↗ card references a script shown in another branch. Click a card to inspect its call chain in `Dependencies` order. The picker marks validated business scripts that declare `PreparePlayMode=true` with ★.

![Unity Autorun Tool 0.3.4 MCP, Skills, and host Agent Rules installation](./Documentation~/images/autorun-install-0.3.4.png)

## Upgrade from an older version

Implement and release tool fixes in this tool repository. Host projects receive them only through UPM (Unity Package Manager), using a published Git tag or registry version. Do not deploy changes into host `LocalPkg`, `LocalPackages`, embedded packages, `Assets`, or `Library/PackageCache`; do not overwrite package sources or DLLs, or substitute `file:` paths or directory links for a version update. Report unpublished fixes and unverified UPM updates explicitly instead of treating local patches as a released fix.

After updating the Unity package and waiting for compilation, run `Publish MCP` again, update the Skills at the original client target, and use `Update Agent Rules` or `Install Agent Rules` as needed. Reconnect the client and check each component's state. The package, MCP, Bridge, and Skills report versions separately.

The installer preserves existing `unity-autorun`, `gen-script`, and `run-script` installations. Review customizations and remove the retired Skills manually when upgrading. Navigation maps, `gen-nav`, and manual XML navigation are retired. Existing navigation data, legacy script directories, and old screenshots remain in place.

## Host Agent Rules and self-test selection

The `Agent Rules` row shows the host `AGENTS.md` as `Not installed`, `Update available`, `Current`, or a read/marker error, with a refresh action. Use `Install Agent Rules` or `Update Agent Rules` to write the instructions; an unchanged block shows `Agent Rules Current`. Writing requires clicking install or update. The selected client directory never changes the host destination.

Fixed markers `<!-- unity-autorun:agent-instructions:begin -->` and `<!-- unity-autorun:agent-instructions:end -->` surround a versioned block. A missing file or block is created/appended. An update replaces only the managed block and preserves all user rules outside it. Duplicate markers, a missing counterpart, incorrect ordering, or a newer block version return an error without overwriting the file.

The instructions route gameplay and UI self-tests to `auto-run`. Inspect existing scripts with `list_scripts` and `get_script(includeSource=true)`. Report unavailable MCP, Unity, or Bridge calls as discovery blockers. If a matching script is invalid or the required start is unreachable, report the actual cause and evidence.

## Run and self-test a flow

```text
$auto-run From the home UI after starting the game, open inventory, assert that the currency text is nonempty, and save a screenshot
```

`auto-run` directly runs an existing script when its starting state, complete flow, parameters, assertions, and dependencies match. When coverage is incomplete, it reuses matching business and basic steps and writes only the missing steps and any connecting root under `Assets/Editor/AutorunScripts/`. Declared `Dependencies`, ordered `context.Call` calls, and explicit child parameters connect the flow tree. Unity compiles the result before an end-to-end self-test. The default allows up to three repair rounds for code generated in the current task.

Scripts in the previous `Assets/AutorunScripts/Editor/` directory remain discoverable, readable, and manageable. New sources use the Editor directory. Existing files are not moved automatically; use `AssetDatabase` to preserve their `.meta` and GUID when moving them.

Reuse requires the entire business segment to match: its starting conditions, actions, and outputs must be identical. A common destination is insufficient. Reused scripts are never edited to fit the new task. Different starting states or flows to the same target receive different script IDs and source files.

Every business script declares `Preconditions` and overrides `CheckPreconditions`. A wrong starting state fails before actions; the script does not silently select another flow. Cold-start scripts declare `PreparePlayMode = true` in their attribute: the runner enters Play Mode before checking the actual starting scene/UI, without a GUI toggle or caller flag. Declare and call the `start-play-mode` basic script to reuse preparation verification. Other scripts may explicitly use caller `ensurePlayMode=true`, whose default remains false. A child's preparation declaration never starts its parent flow or switches Play Mode during execution.

When a cold-start test, rerun, or final assertion requires a stopped editor, collect any existing results and evidence, then call `unity_stop` while the runner is idle. Use `unity_status` to verify the stopped and idle state before checking the next test's declared start.

Use `$auto-run` for a specific existing script too, as in `$auto-run Only run business.open-inventory and verify its final UI state`.

## Edit an existing script

```text
$edit-script Fix currency text reading in business.open-inventory while preserving its starting state, inventory-opening flow and nonempty-currency assertion; compile, self-test and inspect affected callers
```

`edit-script` inspects the requested existing business source, dependencies, and reverse callers. Before changing code or refreshing, it checks `unity_status.data.scriptRunStateAvailable=true`, `data.hasActiveScriptRun=false`, and `data.isCompiling=false`. It waits for active runs, compilation, or temporarily unavailable state and reports persistent unavailability as a blocker. It edits only the requested script and preserves its starting state, complete flow, and goal contract. Use `auto-run` with a separate ID and file when the user requests a different start, flow, or goal.

After editing, refresh Unity, check compilation and registration errors, self-test with a new `runId`, and regression-test affected callers from their own declared starts. The default allows up to three repair rounds with the original preconditions and assertions. Follow the same procedure when testing requires leaving Play Mode. Report unavailable starting conditions, Unity/Bridge failures, and blocked caller regressions.

Use `$autorun-smoke-test` to run a smoke-test suite. The Skill reuses matching scripts or fills gaps, records each case's critical actions with its name burned into the top left, stitches the clips when FFmpeg is available, and summarizes results in chat. [auto-run](./skill~/auto-run/) · [edit-script](./skill~/edit-script/) · [autorun-smoke-test](./skill~/autorun-smoke-test/)

## Editor script management

The `Autorun Scripts` panel includes:

The default view shows the selected script, the run action, and a short result. The script selector spans the full row and wraps long names. The native Unity menu uses the first directory below the script root as a business category and lists scripts directly inside it. For example, scripts in `牵手/游泳` appear under `牵手`. Scripts declaring `PreparePlayMode=true` show an automatic startup hint and `Start Game & Run` in Edit Mode. Other scripts expose `Start game first` beside the run action. Active runs show their latest step log. Completed runs append their final result to Console. Starting a new run updates the summary immediately, and failure notices clear 8 seconds after the run completes. Expand `Script Details` for descriptions, starting conditions, sources, and dependencies. Expand `Run Options` for parameters and timeout, and `Result Details` or `Recent Runs` for full errors, calls, logs, artifacts, and history. The cancel button is visible during a run. MCP settings and Console start collapsed.

![Unity Autorun Tool 0.3.4 Autorun Scripts panel](./Documentation~/images/autorun-scripts-0.3.4.png)

The catalog and filtered choices are cached and updated after compilation or an explicit refresh. Focusing the window does not rescan the project, and idle run history does not trigger continuous repaints. Process and binary version queries run in the background; periodic process queries stop while MCP settings are collapsed.

- One level of submenus grouped by source directory, business/basic type filtering, IDs for duplicate names, and source opening.
- Declared starting conditions, ordered dependency reuse trees, the separate script logic graph, callers, and missing dependency, duplicate ID, cycle, or registration errors.
- Host configuration menu access, string-valued parameter JSON, explicit Play Mode preparation, timeout, run, and cancellation.
- Recent results, nested invocation states, logs, and screenshot artifacts.
- Business source deletion through `AssetDatabase` after dependency checks and user confirmation. Basic scripts cannot be deleted from the panel.

Success, failure, timeout, and cancellation preserve the current game state and Play Mode, releasing only resources owned by the script. Stop the game through an explicitly requested `unity_stop` or `stop-play-mode` action.

The old navigation map, graph preview and route calculation, `gen-nav`, and manual XML navigation presets have been removed. Existing host-project data is not automatically migrated or deleted; future workflows use scripts.

### Open a script's configuration (Configure)

Select a script in the panel. If it declares a configuration menu, “打开配置界面” (Open configuration) appears above the run action. Clicking it invokes an existing host Unity menu. The host supplies the configuration UI and its save behavior. `Run Options` still controls this run's string-valued parameters and timeout.

The menu only opens a window; it does not pass saved host settings to a run. The host window must explicitly apply parameter JSON and timeout, then save its settings. Inspect the installed tool's actual API first. If `SerializedObject` integration is needed, call `Update()` before lookup, validate all required properties, and null-check optional search/filter/foldout properties so removed fields cannot abort parameter application. Verify the real configuration/apply path and read back `Run Options`; manually passing MCP parameters does not validate the window.

The tool retains the legacy `_scriptSearch` serialized field for existing configuration windows that still access it while applying parameters. It no longer filters scripts; new integrations should not depend on it.

To expose an entry for your business script, add a `public static string ConfigurationMenuPath` property to the script class, replacing the example with an existing host `[MenuItem]` path. Compile, then refresh the script list.

```csharp
public static string ConfigurationMenuPath => "Tools/My Project/Autorun Settings";
```

![Actual configuration window supplied by the isolated demo project](./Documentation~/images/autorun-configuration-0.3.4.png)

This window is supplied by the demo project to demonstrate the menu integration; it contains no host business data.

The property needs a public static getter. Omitted or empty paths hide the action. An invalid detected property type/getter or a getter failure produces a registration error; an unexecutable menu path reports the failed path.

## C# script contract

Use MCP `get_script_guidance` for the current contract and template. Inspect the host `.asmdef` layout before generating: scripts need an Editor assembly that references `UnityAutorunTool.Editor` and the actual host API assemblies. If host APIs live in predefined `Assembly-CSharp`, keep scripts in predefined `Assembly-CSharp-Editor`; a new `.asmdef` cannot reference `Assembly-CSharp`. Public types are in `UnityAutorun.Scripting`:

```csharp
using System.Collections;
using UnityAutorun.Scripting;

[AutoRunScript("business.check-current-ui", "Check current UI", AutoRunScriptKind.Business,
    Description = "Assert that the declared starting UI exists.",
    Preconditions = "Play Mode; query identifies the expected current UI.")]
public sealed class CheckCurrentUi : AutoRunScript
{
    public override string CheckPreconditions(AutoRunScriptContext context)
    {
        if (!context.Host.IsPlaying) return "Play Mode is required.";
        if (string.IsNullOrWhiteSpace(context.GetString("query"))) return "Provide query.";
        var state = context.Host.EvaluateUiState(new AutoRunScriptUiStateQuery
        {
            Query = context.GetString("query"), Exact = true, Comparison = "exists"
        });
        return state != null && state.Ok && state.Matched ? null : "Starting UI does not match.";
    }
    public override IEnumerator Execute(AutoRunScriptContext context)
    {
        context.Log("Starting UI assertion passed.");
        yield break;
    }
}
```

Supported yields are null, nested `IEnumerator`, `context.Wait`, `context.WaitUntil`, and `context.Call`. `WaitForSeconds`, `WaitForEndOfFrame`, and Unity Coroutine handles are unsupported. Read parameters with `GetString/GetInt/GetNumber/GetBool`; dependency parameters must be passed explicitly and are not inherited.

Declare every `context.Call` target in the attribute's `Dependencies`. Missing dependencies, duplicate IDs, cycles, and undeclared calls fail. `OnExit` releases subscriptions and temporary objects owned by the script without resetting the scene or stopping Play Mode.

`start_script(ensurePlayMode=true)` saves the initial preparation request while no actions have executed, so it can continue across the Domain Reload caused by entering Play Mode. After preparation, it checks the declared starting state and runs the business script once. An already running C# iterator cannot be restored across Domain Reload; do not directly toggle Play Mode or trigger recompilation from a business iterator. Unexpected reload during execution retains a terminal failure rather than replaying completed actions.

| Built-in ID | Purpose | Common parameters (string values) |
| --- | --- | --- |
| `start-play-mode` | Prepare initial Play Mode entry before a root run, then verify startup; a business root declares `PreparePlayMode=true` | None |
| `click-button` | uGUI/FairyGUI button click | `name`, `text`, `objectPath`, `scope`, `framework`, `matchPolicy` |
| `wait` | Real Editor time delay | `seconds` |
| `wait-for-ui-state` | Wait for an observable assertion | `query`, `scope`, `property`, `comparison`, `expected`, `timeoutSeconds` |
| `screenshot` | Capture Game View and record a saved artifact | Optional `path`, `timeoutSeconds` |
| `stop-play-mode` | Explicit game stop | None |
| `log` | Run log entry | `message` |

uGUI requires a button name or text, with observed paths/scopes narrowing candidates; prefer unique matches. Clicks check the current `EventSystem`, interactability, and raycast target before dispatching pointer events. FairyGUI supports only a unique button name and rejects text/path/scope selectors.

## Screenshots and evidence retention

The `screenshot` basic script requires Play Mode and a rendering Game View. It waits for a complete PNG before recording the artifact. Omitting `path` saves to the host project's `Temp/UnityAutorunTool/Screenshots/` with a timestamp and unique ID.

Before each default capture, cleanup removes temporary files last written more than **24 hours** ago and makes room for the new image, aiming to keep the latest **20 files**. The next default capture triggers cleanup. Locked files or insufficient permissions can leave files behind, and temporary artifact paths in run history may become unavailable after later cleanup.

For documentation, regression comparisons, or long-term evidence, explicitly pass a project-relative `.png` path outside the tool's temporary directory, such as `AutorunEvidence/inventory-20261015.png`. These paths are not included in that cleanup. An existing destination fails rather than being overwritten, so choose a new filename. The old `AutorunToolData/Screenshots/` directory is not automatically migrated or cleaned.

## Game View recording

In Play Mode, keep the Game View tab visible. Open `Window > Auto Run Window`, expand `Game View Recording`, and select `Start Recording`. Dock the windows side by side if they share a tab group. Select `Stop & Save MP4` when done. The silent MP4 burns the right-aligned `UNITY AUTORUN` and `Produced by Hanwen` watermark into each frame's bottom-right corner in translucent, bold white lettering. A thin black strip along the bottom shows the centered GitHub address `https://github.com/SHW2002/Unity-Autorun-MCP` in white.

When a script needs video evidence, prefer `start_recording` with a caller-generated UUID as `recordingId`. Check `get_recording_status` until `data.recording.state` is `recording` before performing the actions, then call `stop_recording` with the same ID. When the state is `completed`, `data.recording.outputPath` is the saved video. One recording can run at a time. Stopping the recording preserves Play Mode. Leaving Play Mode, changing the Game View resolution, or reaching the duration limit attempts to save the frames already captured.

Recording defaults to 30 fps and a 60-second limit. Files are saved under the project's `Temp/UnityAutorunTool/Recordings/` by default. MCP accepts a project-relative `.mp4` path, `fps` (1–60), and `maxSeconds` (1–600). The same tools are available from the CLI as `start-recording --recording UUID`, `recording-status --recording UUID`, and `stop-recording --recording UUID`.

## MCP and CLI

Script tools are `get_script_guidance`, `list_scripts`, `get_script`, `create_script`, `refresh_scripts`, `start_script`, `get_script_status`, and `cancel_script`. Use live schemas. Bridge endpoints are discovered dynamically through the host project's `Library`; diagnostic port discovery is usually unnecessary.

The optional `UNITY_AUTORUN_BRIDGE_PROFILE` environment variable isolates endpoint discovery for a Bridge instance:

| Setting | Endpoint file relative to the host project root |
| --- | --- |
| Unset or empty string | `Library/UnityAutorunTool/bridge-endpoint.json` |
| Simple name such as `preview` | `Library/UnityAutorunTool/profiles/preview/bridge-endpoint.json` |

A profile is 1–64 ASCII letters, digits, hyphens, or underscores; whitespace and directory paths are rejected. Configure the same profile for Unity before the Bridge's first initialization and for the MCP process. Unity stores the first profile used in this Editor session, including an empty value, in `SessionState` separately for each Bridge assembly. It remains unchanged across Domain Reload, so later environment changes do not redirect that assembly's Bridge publication or cleanup. An invalid profile, or a missing or stale endpoint for the selected profile, returns an error without falling back to the default or an older instance's endpoint.

`create_script.path` is relative to `Assets/Editor/AutorunScripts/` and existing files are never overwritten. After `refresh_scripts`, wait for `unity_status.isCompiling=false`, inspect `compilerMessages`, and check registration errors before execution.

Asset refresh, script-service initialization, and Bridge restoration after reload are scheduled on the main thread through `EditorApplication.update`. An unfocused Editor does not need an Inspector update to trigger `delayCall`. Refresh requests return before the subsequent Editor update handles them; wait for compilation and asset import to finish before inspecting the actual result.

`start_script` takes `scriptId`, string-valued `parameters` or `parametersJson` (choose one), `timeoutSeconds`, `ensurePlayMode`, and optional `runId`. Transport retries of one execution reuse its ID; conflicting retries are rejected. Intentional new runs and self-tests after repair use new IDs because an old ID returns the retained result. `get_script_status.data.scriptRun` contains state, code, message, call stack, logs, and artifacts, including on failure. A preliminary observation of a wrong start can be reported without execution; do not claim a runner-generated failure when no run was started.

```powershell
dotnet run --project mcp~/UnityAutorun.Mcp -- help
dotnet run --project mcp~/UnityAutorun.Mcp -- status
dotnet run --project mcp~/UnityAutorun.Mcp -- script-guidance
dotnet run --project mcp~/UnityAutorun.Mcp -- list-scripts --kind business
dotnet run --project mcp~/UnityAutorun.Mcp -- get-script --script business.check-current-ui
dotnet run --project mcp~/UnityAutorun.Mcp -- start-script --script business.check-current-ui --parameters-file parameters.json
dotnet run --project mcp~/UnityAutorun.Mcp -- script-status --run <runId>
dotnet run --project mcp~/UnityAutorun.Mcp -- cancel-script --run <runId>
```

UI tools remain available: `unity_status`, `unity_play`, `unity_stop`, `list_buttons`, `click_button`, `run_sequence`, `is_ui_view_open`, `get_ui_state`, and `wait_for_ui_state`. UIState covers uGUI Text, InputField, Toggle, Slider, Dropdown, Scrollbar, ScrollRect, Button, Image, RawImage, and optional TextMeshPro controls. It exposes values, paths, activity, visibility, and interactability; it does not replace pixel layout or animation review. Password fields are masked by default.

## Build and publish

```powershell
dotnet build mcp~/UnityAutorun.Mcp -c Release
dotnet run --project mcp~/UnityAutorun.Mcp.Tests -c Release
dotnet publish mcp~/UnityAutorun.Mcp -c Release
```

Published MCP files are under `mcp~/UnityAutorun.Mcp/bin/Release/net8.0/publish/`. Release archives are under that project's `bin/Release-Archives/`, named `UnityAutorun.Mcp-platform-packageType-yymmdd-hhmmss.zip`.

The Editor `Publish MCP` action matches MCP processes by their full binary path, stops those processes, waits for DLL unlock, publishes, and checks client reconnection. Unrelated `dotnet` processes are preserved. Direct `dotnet publish` does not manage existing MCP processes; disconnect the affected client or use the Editor action when a published DLL is locked.

The .NET tests do not compile Unity Editor code or generated host scripts. Host compilation, self-tests, screenshot capture, and actual starting-state assertions still require Unity validation.

## Troubleshooting

- Compilation pending: inspect `unity_status` and Unity Console, wait, then refresh scripts.
- Script missing: check the host `Assets/Editor/AutorunScripts/` path, public class, attribute, parameterless constructor, IDs, and dependency errors.
- Wrong start: prepare the exact declared starting state or generate a separate flow; do not edit shared scripts to hide the difference.
- Click failure: inspect hierarchy, blockers, interactability, EventSystem, and selector precision.
- Reload or Play Mode stopped during execution: inspect the retained terminal result. The runner does not restore arbitrary iterators or replay completed actions.
- If a Skill still calls retired tools, install `auto-run`, update `edit-script` and the Agent Rules, then review customizations before removing retired Skills.
- Agent Rules error: inspect paired, unique begin/end markers in the host root `AGENTS.md`, preserving user content outside them; a newer rules version needs a tool version that supports it.
- Missing configuration action: check that the selected script declares a nonempty public static string `ConfigurationMenuPath` property and has been compiled and refreshed. For an open failure, verify the host `[MenuItem]` path.
- Missing historical screenshot: default captures are temporary and later default captures clean up by age and count. Use an explicit path outside the temporary directory to retain evidence.
