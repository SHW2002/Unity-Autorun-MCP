---
name: auto-run
description: Run or self-test a Unity gameplay, UI, or project automation flow. Prefer a matching C# script, compose reusable steps with newly authored pieces where coverage is missing, then compile and verify the complete flow. Use edit-script for authorized maintenance of an existing script.
---

# Auto Run Unity Flows

## Find a matching flow

1. Read `get_script_guidance` and `unity_status`. Establish the requested starting scene/UI, expected Play Mode, actions, string-valued parameters, and observable final assertions from the user, host sources and runtime evidence. For new behavior, verify actual host APIs and selectors against code, prefabs and narrow UI queries. Verify what host state flags mean by reading their getters and assignments.
2. Search the compiled catalog with `list_scripts` and inspect promising candidates with `get_script(includeSource=true)`. Check the exact starting state, complete actions, parameters, assertions, dependencies and registration errors. Follow declared dependencies as needed. For a prepared root, check the business start after Play Mode preparation. If a valid script covers the complete request, run it directly using [the execution workflow](references/execution.md) and preserve its source.
3. When discovery succeeds and shows missing coverage, proceed with composition as part of the requested `auto-run` flow or self-test. Honor run-only requests and requests to execute a specific existing script. A known wrong start, an invalid matching script, or unavailable discovery is a concrete blocker to address or report. A failed run does not establish missing coverage or authorize repair of existing scripts.

## Fill in the missing steps

Read [the C# contract](references/script-contract.md) before creating files. Map the flow as a root script and an ordered hierarchy of child calls. Each child's starting state must follow from the previous step's verified result. Prefer the longest existing business segments whose complete starts, actions, inputs and outputs cover the required steps. Reuse exact basic operations where applicable. Create only missing behavior and the root needed to connect the flow, with separately reusable child scripts where the missing steps have a useful independent contract. A new route or start gets its own ID and file.

Use `create_script` for new files under `Assets/Editor/AutorunScripts/`. Existing scripts in `Assets/AutorunScripts/Editor/` can be inspected and reused in place. `Dependencies` is the script-reuse declaration and the ordered logic-graph edge list. When a new script reuses an existing script, put that existing script ID in the new script's `[AutoRunScript(..., Dependencies = new[] { ... })]` node and call it with `yield return context.Call(...)` and explicit parameters. Keep the dependency order equal to the intended execution chain. Declare every child ID, including conditional calls, and check that the tree has no missing dependencies or cycles. Preserve reused sources. Put evidence-backed host behavior in the host's business scripts. The root checks its declared start before actions and asserts the requested final result.

For a cold-start root, declare `PreparePlayMode=true` and call `start-play-mode`. The runner prepares Play Mode before checking business preconditions. Flows beginning in an already running game use the default `PreparePlayMode=false`.

## Compile and self-test

Before creating or editing source or refreshing assets, check `unity_status` for `scriptRunStateAvailable=true`, `hasActiveScriptRun=false` and `isCompiling=false`. Run `refresh_scripts`, inspect the resulting compiler messages, and verify registration and dependency validation for the root and its children. Wait for the new compilation to finish before relying on catalog results.

Self-test the root end to end with [the execution workflow](references/execution.md). Exit Play Mode when the test needs a stopped editor, such as before a cold-start test or rerun. Diagnose any failure and make up to three repair rounds by default. Edit only files created for this task, preserve the declared start and assertions, recompile, and use a fresh `runId` for each rerun.

Report the root ID and run ID, reused and new scripts in execution order, compilation and terminal results, concrete assertion evidence, and artifacts. Report any blocked or unverified step and the final Play Mode state if the test changed it.
