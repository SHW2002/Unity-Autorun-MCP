---
name: edit-script
description: Repair or optimize a user-specified existing Unity Autorun C# business script while preserving its ID, starting state, flow, parameters and results. Compile, self-test and check affected callers. Use auto-run for execution or new flows.
---

# Edit Unity Autorun Scripts

Maintain the existing business script that the user has authorized you to edit. Read `get_script_guidance` once and [references/edit-contract.md](references/edit-contract.md) for source, execution and compilation details; live tool schemas and guidance take precedence. This installed Skill contains its own reference and does not require another Skill's files.

## Locate and preserve the contract

Use `list_scripts` and `get_script(includeSource=true)` to uniquely identify the requested script, its `sourcePath`, implementation and declared dependencies. Sources normally live under `Assets/Editor/AutorunScripts/`; existing sources under `Assets/AutorunScripts/Editor/` remain supported in place. For a compilation or registration failure, inspect the actual source and attribute instead of assuming the last loaded assembly represents the current file. Resolve duplicate IDs, ambiguous source paths or missing source before writing.

If the requested script is absent, report the missing maintenance target. Route requested execution, routine self-testing and new flows to `auto-run`.

Record the existing ID, post-preparation starting state, `PreparePlayMode`, business actions, parameter names/types/defaults and observable result assertions. Keep these contracts unchanged when repairing their implementation. A requested change to the start, route, preparation behavior, parameters or result defines a new flow with its own ID and file through `auto-run`. Preserve the preconditions and assertions during repairs.

Read candidate callers' source and dependency metadata to determine which directly or transitively call or reuse the target and whether they rely on behavior affected by the repair. `Dependencies` is the reuse declaration and ordered logic-graph edge list. Preserve those IDs and their order unless the requested repair explicitly changes the flow. Limit edits to the user-specified business source file(s). Protect dependencies, callers, built-in scripts and unrelated project code; do not repair them opportunistically or relocate existing files. A target source file containing other script classes does not authorize changing those classes. Use verified host APIs and evidence from actual source, prefabs and runtime state; keep host business behavior out of the generic tool core.

## Edit, compile and verify

1. Read `unity_status`; first require `data.scriptRunStateAvailable=true`, then confirm `data.hasActiveScriptRun=false` and `data.isCompiling=false` before changing source or triggering asset refresh. When run state is unavailable, wait for the next status; if it remains unavailable or the connection omits these fields, report the missing evidence and leave source unchanged. If a run is pending/running, poll status until it ends; use `get_script_status` for its known `runId` when available, and do not cancel without authorization. Recheck immediately before each edit/refresh; recompilation during a run loses arbitrary C# iterators and must never trigger automatic replay.
2. Inspect the failing implementation and relevant host APIs, then make the smallest repair that preserves the recorded behavior contract. Declare every `context.Call` dependency; changes to internal dependency composition are allowed only when they retain the same complete business behavior. Do not change a reused dependency to make the target pass. Release only resources owned by the edited script in its exit paths.
3. Call `refresh_scripts`; poll `unity_status` until compilation and asset refresh have finished, inspect `compilerMessages`, then confirm the edited script and affected callers have no registration/dependency `validationError`. A written source or an old loaded assembly is not compilation success. If unrelated project errors prevent compilation, report them without editing unrelated code.
4. Self-test the edited script with explicit string-valued parameters and timeout using `start_script`. Use a new `runId` for each intentional test after edits/compilation and reuse it only for transport retries of that same request. Poll `get_script_status` until `terminal=true` and inspect the full result, declared assertions, dependency calls, logs and artifacts. Observe the required starting state. When a self-test requires a stopped editor, follow the stop and verification procedure in the editing contract.
5. Regress the affected callers with their own starts and parameters and new run IDs, sequentially after the preceding run finishes. Check their observable outcomes, not merely registration. If a caller's start or required parameters are unavailable, identify that caller as unverified and explain the missing evidence; do not claim full regression coverage.
6. Diagnose failures and make at most three repair rounds, changing only the originally specified business source file(s), recompiling and retesting each time. Preserve the editing scope, flow and assertions. Report exhausted repair rounds or an unavailable start as incomplete.

## Exit and report

When the user requests video evidence for a self-test or regression, prefer Unity Autorun's built-in Game View recorder. In unpaused Play Mode with the Game View visible, call `start_recording` with a UUID and poll `get_recording_status` until `data.recording.state=recording` before the actions to capture. Stop with `stop_recording` using the same UUID, including after a failed run. Report `data.recording.outputPath` after state `completed`. If recording is unavailable, report the blocker. Keep recording orchestration outside the edited business code.

The runner preserves game state on exit. `OnExit` cleans owned resources, subscriptions or temporary objects and must tolerate partial initialization. Keep self-test stops outside the business iterator.

Report the changed script ID/source and implementation, preserved start/flow/parameters/results, affected callers, actual compilation outcome, each self-test/regression `runId` and concrete assertion evidence. Distinguish verified runs, failed runs and callers that could not be tested. Missing evidence, compilation failure or an exhausted repair budget is not success.
