---
name: autorun-smoke-test
description: Run Unity gameplay or UI smoke-test cases. Reuse matching Autorun C# scripts or generate missing steps, capture labeled Game View clips around each feature's critical actions, assemble them with FFmpeg when available, and summarize outcomes in chat.
---

# Unity Autorun Smoke Test

## Select cases and scripts

- Use the requested cases and acceptance criteria. If the request names features, identify their critical user actions and visible results from host sources and runtime evidence. For each case, keep its name, starting state, parameters, action window and expected result in the working context.
- Read `get_script_guidance`, check `unity_status` and look up candidate scripts with `list_scripts` and `get_script(includeSource=true)`. Reuse a valid exact match for the start, actions, parameters and assertions. Where the catalog has gaps, follow the `auto-run` workflow to compose matching dependencies and author only the missing steps under `Assets/Editor/AutorunScripts/`. Compile and verify registration while the editor and runner are idle. Preserve reused scripts. An unavailable catalog blocks discovery.
- Prepare the required scene, test data and navigation before recording. If a matching script includes setup away from the hotspot, use existing matching step scripts or a case driver that preserves their declared contracts and can run the hotspot from its precise prepared state. Preserve end-to-end assertions. If the trigger occurs before Game View can render, report that recording gap.

## Capture and verify each case

1. In unpaused Play Mode with Game View visible, call the built-in `start_recording` with the exact case name in `caseName`, a fresh recording UUID and a distinct ordered `.mp4` path for that hotspot. Poll `get_recording_status` for `data.recording.state=recording` and confirm the returned `caseName` before triggering the action.
2. Run the case or hotspot script with `start_script`, a fresh `runId` and explicit parameters. Use `get_script_status` and the requested assertions to capture the action and observable outcome. Keep the clip focused on execution and the result. Stop with the same recording UUID after the outcome, including after a failed execution. End the clip before preparing the next hotspot, compiling, or intentionally stopping Play Mode.
3. Keep the `outputPath` from each `completed` recording and check that clips cover the intended action and result. Track the result of each case and any recording gap independently. Continue independent cases when a case fails or is blocked.

## Deliver evidence and summarize

With FFmpeg available, pass the successfully saved clips in case and hotspot order to the bundled helper. It preserves aspect ratios and normalizes different recording sizes and frame rates for stitching:

```text
python <skill-directory>/scripts/concat_clips.py --output <smoke-test.mp4> <first.mp4> <second.mp4>
```

When FFmpeg is unavailable or stitching fails, deliver the ordered individual clips. Report partial coverage when any intended clip is missing. In the conversation, summarize the cases, observed outcomes and pass/fail/blocked counts, and link to the assembled MP4 or its available clips. Keep that summary in the conversation only.
