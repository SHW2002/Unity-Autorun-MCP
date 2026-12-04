using System.Text.Json.Nodes;

namespace UnityAutorun.Mcp
{
    public static class McpTools
    {
        public static JsonArray All()
        {
            var tools = new JsonArray
            {
                Tool("get_unity_bridge_port", "Get the dynamically published Unity bridge endpoint for diagnostics."),
                Tool("unity_status", "Check Unity play and compilation state, compiler messages, scriptRunStateAvailable and hasActiveScriptRun. Before changing source, refreshing, or stopping Play Mode for a self-test, confirm data.scriptRunStateAvailable=true, data.hasActiveScriptRun=false and data.isCompiling=false. Wait for temporarily unavailable state and report persistent unavailability."),
                Tool("unity_play", "Request Unity Editor to enter Play Mode."),
                Tool("unity_stop", "Request exit from Unity Play Mode. For self-tests, collect evidence first and confirm the runner is idle before stopping. Poll unity_status to confirm data.isPlaying=false and the runner is ready."),
                Tool("list_buttons", "List current Unity UI buttons with optional filtering and bounded output.", ("framework", Enum("ugui", "fairygui", "all")), ("query", "string"), ("exact", "boolean"), ("limit", "integer"), ("namesOnly", "boolean")),
                Tool("is_ui_view_open", "Check one target UI view without returning the complete runtime hierarchy.", ("targetViewId", "string"), ("query", "string")),
                Tool("get_ui_state", "Read runtime uGUI and optional TextMeshPro values with paths, visibility and interactability. Password fields are masked unless includeSensitive=true.", ("query", "string"), ("scope", "string"), ("exact", "boolean"), ("types", StringArray()), ("limit", "integer"), ("includeInactive", "boolean"), ("includeSensitive", "boolean")),
                Tool("wait_for_ui_state", "Wait until a filtered UI property satisfies a comparison; prefer observable assertions to fixed sleeps.", ("query", "string"), ("scope", "string"), ("exact", "boolean"), ("types", StringArray()), ("property", "string"), ("comparison", Enum("exists", "notExists", "equals", "notEquals", "contains", "notContains", "startsWith", "endsWith", "greaterThan", "greaterThanOrEqual", "lessThan", "lessThanOrEqual", "isEmpty", "isNotEmpty")), ("expected", "string"), ("timeoutMs", "integer"), ("pollMs", "integer"), ("limit", "integer"), ("includeInactive", "boolean"), ("includeSensitive", "boolean")),
                Tool("click_button", "Click a Unity UI button by name or text.", ("name", "string"), ("text", "string"), ("framework", Enum("ugui", "fairygui"))),
                Tool("run_sequence", "Run a sequence of AutoRun button actions.", ("actions", "array")),
                Tool("start_recording", "Start Unity Autorun's built-in Game View recording in unpaused Play Mode with the Game View visible. Saves silent, watermarked MP4. Optional caseName is burned into the top-left corner (single line, at most 120 characters). Poll get_recording_status until state=recording before actions to capture. Use a caller-generated UUID for safe retries. Optional path is a project-relative .mp4 and defaults to Temp/UnityAutorunTool/Recordings. fps defaults to 30 (1–60). maxSeconds defaults to 60 (1–600).", ("recordingId", "string"), ("path", "string"), ("fps", "integer"), ("maxSeconds", "integer"), ("caseName", "string")),
                Tool("get_recording_status", "Read data.recording by UUID. Report outputPath as saved evidence only when state=completed.", ("recordingId", "string")),
                Tool("stop_recording", "Stop and finalize this Game View recording by UUID. Leaves Play Mode and game state intact. Returns the final recording state and output path.", ("recordingId", "string")),
                Tool("get_script_guidance", "Get the current C# script contract, templates, built-in IDs, source path and workflow. Read before using auto-run, edit-script or autorun-smoke-test."),
                Tool("list_scripts", "List compiled business and basic scripts, root preparePlayMode metadata, ordered Dependencies used for script reuse and the logic graph, and validation errors. Inspect exact matches with get_script before running them or composing missing steps. An unavailable catalog blocks discovery.", ("kind", Enum("business", "basic", "all")), ("query", "string")),
                Tool("get_script", "Get compiled script metadata, including root preparePlayMode and ordered Dependencies used for reuse and the logic graph, and optionally its source. Inspect preconditions and the complete flow before reusing a script.", ("scriptId", "string"), ("includeSource", "boolean")),
                Tool("create_script", "Create a new host-project C# file under Assets/Editor/AutorunScripts. Use a path relative to that folder. Existing files are protected from replacement. For auto-run, use this only for missing coverage in the requested flow after checking existing scripts. Honor run-only requests.", ("path", "string"), ("source", "string")),
                Tool("refresh_scripts", "Refresh Unity assets and report compilation state/messages. Do not refresh while a script is running. Wait for compilation to finish, then list/get the compiled script before running. Edited scripts require a fresh self-test runId and affected-caller regression."),
                Tool("start_script", "Start a tracked C# script and return immediately. parameters accepts a string-valued JSON object or its JSON string; parametersJson is an alternative. ensurePlayMode defaults to false; caller true or root script preparePlayMode=true prepares Play Mode before preconditions/actions. Dependency metadata does not request preparation. timeoutSeconds defaults to 120. Reuse runId for retries; conflicting runId is rejected.", ("scriptId", "string"), ("parameters", Parameters()), ("parametersJson", "string"), ("ensurePlayMode", "boolean"), ("timeoutSeconds", "number"), ("runId", "string")),
                Tool("get_script_status", "Get one script run including terminal/state, logs, call stack and artifacts. waitMs optionally polls up to 30000 ms; terminal failure keeps the full result.", ("runId", "string"), ("waitMs", "integer"), ("pollMs", "integer")),
                Tool("cancel_script", "Cancel a tracked script, unwind child scripts and release resources while preserving the game state.", ("runId", "string"))
            };
            Require(tools, "get_script", "scriptId");
            Require(tools, "create_script", "path", "source");
            Require(tools, "start_script", "scriptId");
            Require(tools, "get_script_status", "runId");
            Require(tools, "cancel_script", "runId");
            Require(tools, "start_recording", "recordingId");
            Require(tools, "get_recording_status", "recordingId");
            Require(tools, "stop_recording", "recordingId");
            return tools;
        }

        private static JsonObject Tool(string name, string description, params (string Name, object Schema)[] properties)
        {
            var props = new JsonObject();
            foreach ((string propName, object schema) in properties)
                props[propName] = schema is JsonNode node ? node : JsonUtil.Obj(("type", schema.ToString()));
            return JsonUtil.Obj(("name", name), ("description", description),
                ("inputSchema", JsonUtil.Obj(("type", "object"), ("properties", props), ("additionalProperties", false))));
        }

        private static void Require(JsonArray tools, string name, params string[] fields)
        {
            foreach (JsonNode tool in tools)
                if (tool["name"].GetValue<string>() == name)
                    tool["inputSchema"]["required"] = Strings(fields);
        }

        private static JsonObject Enum(params string[] values)
        {
            return JsonUtil.Obj(("type", "string"), ("enum", Strings(values)));
        }

        private static JsonArray Strings(string[] values)
        {
            var array = new JsonArray();
            foreach (string value in values) array.Add(value);
            return array;
        }

        private static JsonObject Parameters()
        {
            return JsonUtil.Obj(("oneOf", new JsonArray
            {
                JsonUtil.Obj(("type", "object"), ("additionalProperties", JsonUtil.Obj(("type", "string")))),
                JsonUtil.Obj(("type", "string"))
            }));
        }

        private static JsonObject StringArray()
        {
            return JsonUtil.Obj(("type", "array"), ("items", JsonUtil.Obj(("type", "string"))));
        }
    }
}
