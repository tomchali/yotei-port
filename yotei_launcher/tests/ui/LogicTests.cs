// The checks of logic.test.js, for the C# rules.
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Avalonia.Input;
using Yotei;
using static Yotei.Strings;

static class LogicTests
{
    static void Same(object? a, object? b, string what = "") { if (!Equals(a, b)) throw new Exception($"{what}: got {a}, expected {b}"); }
    static void Yes(bool ok, string what) { if (!ok) throw new Exception(what); }

    static Dictionary<int, string> Bytes(JsonNode patch)
    {
        var all = new Dictionary<int, string>();
        foreach (var w in patch["mods"]!.AsArray().SelectMany(m => m!["memory"]!.AsArray()))
        {
            string offset = w!["offset"]!.ToString(), off = w["off"]!.ToString(), on = w["on"]!.ToString();
            Same(off.Length, on.Length, offset);
            for (var i = 0; i < on.Length; i += 2) if (off.Substring(i, 2) != on.Substring(i, 2)) all[Convert.ToInt32(offset, 16) + i / 2] = on.Substring(i, 2).ToUpperInvariant();
        }
        return all;
    }
    static Settings With(Action<Settings> change) { var s = new Settings(); change(s); return s; }

    public static string PatchFile(string name, string offset, string on, string version = Logic.GameVersion) =>
        $$"""{"name":"Ghost of Yotei","id":"PPSA26344","version":"{{version}}","process":"eboot.bin","mods":[{"name":"{{name}}","memory":[{"offset":"{{offset}}","off":"{{new string('9', on.Length)}}","on":"{{on}}"}]}]}""";

    public static void PutGame()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Emulator.GameFolder, "sce_sys")).FullName;
        File.WriteAllText(Path.Combine(folder, "..", "eboot.bin"), "");
        File.WriteAllText(Path.Combine(folder, "param.json"), """{"titleId":"PPSA26344","contentVersion":"01.512.000"}""");
    }
    static JsonObject Written(Settings s, JsonObject? over = null, string game = "", bool pad = true) { var to = over ?? []; Config.Write(to, s, game, pad); return Config.Parse(Config.Text(to))!; }

    static void ConfigFile()
    {
        // The start values are those of the contract.
        var plain = Written(new Settings());
        string At(JsonObject from, string path) => path.Split('.').Aggregate((JsonNode?)from, (at, part) => at?[part])?.ToJsonString() ?? "none";
        foreach (var (path, value) in new[]
        {
            ("game.folder", "\"game\""), ("game.patch", "\"game_patch.json\""), ("display.width", "2560"), ("display.height", "1440"), ("display.hideCursor", "true"), ("display.presentMode", "\"Mailbox\""), ("display.reflex", "\"off\""),
            ("upscaling.dlss.enabled", "true"), ("upscaling.dlss.folder", "\"\""), ("upscaling.frameGeneration.maxPercent", "100"), ("upscaling.frameGeneration.method", "\"fsr\""), ("upscaling.frameGeneration.multiplier", "2"), ("upscaling.streamline.folder", "\"\""), ("graphics.skipTextureLevels", "1"), ("shaders.threads", Logic.UsualShaderThreads(Environment.ProcessorCount).ToString()),
            ("shaders.pauseOnCompile.mode", "\"auto\""), ("shaders.pauseOnCompile.auto.waitWords", "90000"), ("shaders.pauseOnCompile.auto.sumWords", "270000"), ("shaders.pauseOnCompile.auto.skipNonPausing", "true"),
            ("audio.3d", "false"), ("controller.lightColor", "\"\""), ("controller.keymap.Square", "\"Mouse:Left\""), ("controller.keymap.MouseLook", "none"), ("log.output", "\"Silent\""), ("arguments", "[]"),
            ("graphics.asyncCompute", "false"), ("graphics.tessellation", "true"), ("graphics.occlusionQueries", "true"), ("shaders.background", "true"), ("advanced.asyncEarlyLabels", "true"), ("advanced.upscaleGuard", "1"), ("advanced.emitterLoads", "3"),
            ("advanced.drawSpin", "100"), ("advanced.protectGapPages", "64"), ("advanced.uploadGapPages", "32"), ("advanced.chunks", "0"),
            ("gpuBackend.deviceBlockMb", "16"), ("gpuBackend.strictBudgetGc", "true"),
            ("gpuBackend.keepRenderTargets", "true"), ("gpuBackend.vramBudgetMb", "0"), ("gpuBackend.memoryPriority", "true"),
            ("gpuBackend.pipeCapacityMb", "16"), ("gpuBackend.pipeSpinUs", "100"), ("gpuBackend.asyncCompute", "true"),
            ("gpuBackend.pushDescriptorMode", "\"off\""), ("gpuBackend.forceDescriptorPool", "false"), ("gpuBackend.imageHeapSlots", "1024"),
            ("gpuBackend.lazyLinearReadback", "true"), ("gpuBackend.imageFills", "true"), ("gpuBackend.trueCardTimes", "false"),
            ("gpuBackend.vmemLateCloses", "true"), ("gpuBackend.vmemProtectMaxGapPages", "64"), ("gpuBackend.vmemLoadInPlace", "true"),
            ("gpuBackend.vmemStoreInPlace", "true"), ("gpuBackend.vmemFastWrites", "true"), ("gpuBackend.gpuProfileGroups", "false"),
            ("gpuBackend.gpuDebugLabels", "false"), ("gpuBackend.cpuSampleStride", "64"),
        }) Same(At(plain, path), value, path);
        Same(At(Written(new Settings(), pad: false), "controller.keymap.MouseLook"), "\"On\"", "mouse look without a controller");

        // Everything comes back as it was.
        var full = new Settings
        {
            EmulatorExe = "versions/0.3.0/kyty_emulator.exe", GameDir = "F:\\Spiele\\Yōtei", UpdateDir = "F:\\Spiele\\new", DlssDir = "D:\\d", FsrDir = "mine/fsr", Output = "1920x1080", Scale = "balanced", Upscaler = "game", DlssPreset = "K", Fps = 30, FrameGen = false, FrameGenMax = 55, FrameGenMethod = "dlss", FrameGenMultiplier = 3, StreamlineDir = "mine/sl",
            RayTracing = false, Detail = "low", TextureSkip = 3, Fullscreen = false, Hdr = true, Stretch = true, PresentMode = "Fifo", Reflex = "boost", FlipsWhenReady = true, MaxFps = 40, FsrModel = "int8", Gpu = 1, MouseLook = "never", MouseSpeed = 1.3, LightMode = "mine", LightColor = "#112233", Vibration = 40, Speaker = 10,
            Backup = false, Minimize = false, Language = 4, Audio = "Headphones", Audio3d = true, SkipIntro = false, Overlay = false, Logs = true, TrophyNotice = false, TrophySeconds = 9, Above = true, Compile = "never", ShaderThreads = 15, AmdCpu = true,
            Extra = "--flush-draws 5 --mic \"My mic\"", CheckUpdates = false, Suggested = true, Patches = ["a.json"], WaitWords = 1000, DrawWords = 2000, SumWords = 3000, LeaveOutDraws = false, SkipNonPausing = false,
            AsyncCompute = true, Tessellation = false, LastParticleCount = true, OcclusionQueries = false, AsyncEarlyLabels = false, FastImageClears = false, NarrowImageStages = false, SkipEmptySubmits = false, LoadInPlace = false, RayTracingEarly = false, UniformDescriptors = false, VectorLoads = false, BackgroundShaders = false,
            UpscaleGuard = 2, EmitterLoads = 1, DrawSpin = 250, ProtectGapPages = 0, UploadGapPages = 48, Chunks = 1,
            GpuDeviceBlockMb = 8, GpuStrictBudgetGc = false, GpuKeepRenderTargets = false, GpuVramBudgetMb = 6144, GpuMemoryPriority = false,
            GpuPipeCapacityMb = 64, GpuPipeSpinUs = 0, GpuAsyncCompute = false, GpuPushDescriptorMode = "verify", GpuForceDescriptorPool = true, GpuImageHeapSlots = 2048,
            GpuLazyLinearReadback = false, GpuImageFills = false, GpuTrueCardTimes = true, GpuVmemLateCloses = false, GpuVmemProtectMaxGapPages = 0, GpuVmemLoadInPlace = false,
            GpuVmemStoreInPlace = false, GpuVmemFastWrites = false, GpuProfileGroups = true, GpuDebugLabels = true, GpuCpuSampleStride = 0,
        };
        full.Keys = new(full.Keys) { ["Cross"] = "=", ["L1"] = "" };
        full.PadKeys = new(full.PadKeys) { ["Cross"] = "East", ["Circle"] = "South" };
        Same(Config.Read(Written(full)).ToJson(), full.ToJson(), "round trip through config.json");
        var standard = new Settings().ToNode();
        Yes(Settings.GpuBackend.Length == 21, "all GPU backend keys");
        foreach (var key in Settings.GpuBackend) Yes(!JsonNode.DeepEquals(full.ToNode()[key], standard[key]), "the round trip changes " + key);
        var older = Config.Read(Config.Parse("""{"graphics":{"asyncCompute":true}}""")!);
        foreach (var key in Settings.GpuBackend) Yes(JsonNode.DeepEquals(older.ToNode()[key], standard[key]), "a file without gpuBackend: " + key);
        Yes(older.AsyncCompute && older.GpuAsyncCompute, "the two async compute switches are apart");
        var low = Config.Read(Config.Parse("""{"gpuBackend":{"deviceBlockMb":1,"vramBudgetMb":-5,"pipeCapacityMb":0,"pipeSpinUs":-1,"imageHeapSlots":1,"vmemProtectMaxGapPages":-1,"cpuSampleStride":-1,"pushDescriptorMode":"Verify","asyncCompute":"no"}}""")!);
        Yes(low is { GpuDeviceBlockMb: 4, GpuVramBudgetMb: 0, GpuPipeCapacityMb: 1, GpuPipeSpinUs: 0, GpuImageHeapSlots: 64, GpuVmemProtectMaxGapPages: 0, GpuCpuSampleStride: 0, GpuPushDescriptorMode: "verify", GpuAsyncCompute: true }, "too low: " + low.ToJson());
        var high = Config.Read(Config.Parse("""{"gpuBackend":{"deviceBlockMb":999,"pipeCapacityMb":17,"pipeSpinUs":99999,"imageHeapSlots":999999,"vmemProtectMaxGapPages":9999,"pushDescriptorMode":"sometimes"}}""")!);
        Yes(high is { GpuDeviceBlockMb: 64, GpuPipeCapacityMb: 32, GpuPipeSpinUs: 10000, GpuImageHeapSlots: 65536, GpuVmemProtectMaxGapPages: 1024, GpuPushDescriptorMode: "off" }, "too high: " + high.ToJson());
        foreach (var key in Settings.Advanced) Yes(!JsonNode.DeepEquals(full.ToNode()[key], standard[key]), "the round trip changes " + key);
        foreach (var look in new[] { "auto", "always", "never" }) foreach (var pad in new[] { false, true })
            Same(Config.Read(Written(With(x => x.MouseLook = look), pad: pad)).MouseLook, look, "mouse look with a controller: " + pad);
        var none = With(x => { x.Keys = x.Keys.ToDictionary(p => p.Key, _ => ""); x.PadKeys = x.PadKeys.ToDictionary(p => p.Key, _ => ""); });
        Yes(Config.Read(Written(none)) is var back && Logic.SameKeys(back.Keys, none.Keys) && Logic.SameKeys(back.PadKeys, none.PadKeys), "no keys at all");

        var developer = Config.Parse("""{"advanced":{"chunks":2}}""")!;
        var checking = Config.Read(developer);
        Yes(checking.Chunks == 2, "a value by hand is read");
        Same(At(Written(checking, developer), "advanced.chunks"), "2", "check mode stays");

        // An edit by hand counts, what nobody here knows stays, and one bad value does not touch the others.
        var hand = Config.Parse("""
            { // mine
              "future": {"a": [1, null]}, "game": {"folder": "D:/g", "userName": "Atsu"}, "display": {"width": 3840, "height": 2160, "fullscreen": true, "hideCursor": false, "gpu": "x", "hdr": true, "vblankFrequency": 120},
              "upscaling": 5, "graphics": {"asyncCompute": true, "asyncCompute": true}, "shaders": {"list": false, "threads": 900, "pauseOnCompile": {"mode": "sometimes", "auto": {"waitWords": 5000, "sumWords": "many"}}},
              "controller": {"keymap": {"Square": "J", "L1": 7, "MouseLook": "On", "TouchCursorImage": "x.png"}}, "log": {"output": "Console"}, "arguments": ["--mic", "a b"], "environment": {"KYTY_X": "1"},
            }
            """)!;
        var read = Config.Read(hand);
        Yes(read is { GameDir: "D:/g", Output: "3840x2160", Gpu: -1, Hdr: true, Upscaler: "dlss", FrameGenMax: 100, ShaderThreads: 64, Compile: "auto", WaitWords: 5000, SumWords: 270000, MouseLook: "always", Logs: true, Suggested: true, Extra: "--mic \"a b\"" }, "by hand: " + read.ToJson());
        Yes(read.Keys["Square"] == "J" && read.Keys["L1"] == "Q" && read.Keys["Cross"] == "" && read.PadKeys["Cross"] == "South", "keys by hand");
        read.Hdr = false;
        var kept = Written(read, hand);
        foreach (var (path, value) in new[]
        {
            ("future", """{"a":[1,null]}"""), ("game.userName", "\"Atsu\""), ("display.vblankFrequency", "120"), ("display.hideCursor", "false"), ("display.hdr", "false"), ("graphics.asyncCompute", "true"), ("shaders.list", "false"),
            ("controller.keymap.TouchCursorImage", "\"x.png\""), ("log.output", "\"Console\""), ("arguments", """["--mic","a b"]"""), ("environment", """{"KYTY_X":"1"}"""), ("upscaling.dlss.enabled", "true"),
        }) Same(At(kept, path), value, "kept " + path);
        Same(Config.Read(Config.Parse("""{"shaders":{"threads":0}}""")!).ShaderThreads, (double)Logic.UsualShaderThreads(Environment.ProcessorCount), "threads left to the emulator");
        Same(string.Join(" ", new[] { 1, 2, 4, 16 }.Select(Logic.UsualShaderThreads)), "1 1 3 4", "shader threads for small and large processors");
        read.Fullscreen = false;
        Same(At(Written(read, hand), "display.hideCursor"), "false", "pointer in a window");
        Same(Config.Read([]).ToJson(), With(x => x.Suggested = true).ToJson(), "an empty file");

        // Once, a file from before gets today's standard values, and keeps what is not about speed.
        var before = Written(full);
        before["launcher"]!.AsObject().Remove("defaults");
        before["gpuBackend"]!["moveBlocks"] = 0;
        before["environment"] = new JsonObject { ["KYTY_X"] = "1" };
        Yes(Config.Renew(before) && Config.Get(before, "gpuBackend") == null && Config.Get(before, "environment") == null, "old values are forgotten");
        var renewed = Config.Read(before);
        Yes(!renewed.Suggested && !renewed.GpuTrueCardTimes && renewed.Extra == "", "they are suggested again");
        foreach (var key in Settings.Advanced.Concat(Settings.GpuBackend)) Yes(JsonNode.DeepEquals(renewed.ToNode()[key], standard[key]), "renewed: " + key);
        foreach (var key in new[] { "gameDir", "updateDir", "dlssDir", "fsrDir", "keys", "padKeys", "language", "uiLanguage", "audio", "vibration", "patches", "hdr", "fullscreen" })
            Yes(JsonNode.DeepEquals(renewed.ToNode()[key], full.ToNode()[key]), "kept: " + key);
        Yes(!Config.Renew(before) && !Config.Renew(Written(new Settings())), "only once");
    }

    // The folder itself: old settings, edits from outside, versions, the game, DLSS and FSR.
    static void Files()
    {
        string Root(string name) => Path.Combine(Emulator.Root, name);
        void Make(string name, string text = "") { Directory.CreateDirectory(Path.GetDirectoryName(Root(name))!); File.WriteAllText(Root(name), text); }
        var e = new Emulator();
        Yes(e.LoadSettings(out _) == null, "nothing there yet");
        Make("settings.json", """{"hdr":true,"gameDir":"F:\\g","emulatorDir":"G:\\e","compile":"never"}""");
        var old = e.LoadSettings(out _)!;
        Yes(old is { Hdr: true, GameDir: "F:\\g", Compile: "never", Suggested: true }, "settings of an older launcher");
        old.GameDir = "";
        e.SaveSettings(old, new Info(), false);
        Yes(!e.Edited && File.Exists(Emulator.PatchFile), "written");
        Make("settings.json", """{"hdr":false}""");
        Yes(new Emulator().LoadSettings(out _)!.Hdr, "taken over only once");
        File.SetLastWriteTimeUtc(Emulator.ConfigFile, DateTime.UtcNow.AddMinutes(-1));
        Yes(e.Edited, "an edit from outside is seen");
        var text = File.ReadAllText(Emulator.ConfigFile);
        Make("config.json", text.Replace("\"version\": 1", "\"version\": 1, \"new\": 7"));
        e.SaveSettings(old, new Info(), false);
        Yes(File.ReadAllText(Emulator.ConfigFile).Contains("\"new\": 7"), "a key added while the launcher is open stays");
        using (new FileStream(Emulator.ConfigFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Yes(new Emulator().LoadSettings(out _) == null, "locked settings");
        Make("config.json", "{oh");
        Yes(new Emulator().LoadSettings(out var broken) == null && broken && File.ReadAllText(Root("config.json.broken")) == "{oh", "a damaged file is kept");

        var s = new Settings();
        Yes(e.Look(s) is { Exes: [], GameOk: false, DlssDir: "", FsrDir: "" }, "an empty folder");
        Make("kyty_emulator_old.exe");
        Directory.CreateDirectory(Root("versions/0.9.0"));
        File.Copy(Environment.ProcessPath!, Root("versions/0.9.0/kyty_emulator.exe")); // has the version 1.0.0
        File.SetLastWriteTimeUtc(Root("versions/0.9.0/kyty_emulator.exe"), DateTime.UtcNow.AddYears(-1));
        Make("versions/empty/readme.txt");
        Yes(e.Look(s).Exes is [{ Name: "versions/0.9.0/kyty_emulator.exe", Version: "1.0.0", MouseLook: true }, { Name: "kyty_emulator_old.exe", Version: "" }], "versions");
        Make("versions/0.2.0/kyty_emulator.exe");
        Same(e.Look(s).Exes[^1].Name, "versions/0.2.0/kyty_emulator.exe", "an old one just installed is not the newest");

        void Game(string folder, string id = "PPSA26344") { Make(folder + "/eboot.bin"); Make(folder + "/sce_sys/param.json", $$"""{"titleId":"{{id}}","contentVersion":"01.512.000"}"""); }
        Game("game/A", "PPSA00000"); Game("game/B");
        Yes(e.Look(s) is { GameOk: true, GameVersion: "01.512.000" } found && found.GameDir == Root("game\\B"), "one folder deeper");
        Same(e.Fill(s, e.Look(s), false)["game"]!["folder"]!.ToString(), "game/B", "the emulator is told where");
        Same(e.Look(With(x => x.GameDir = "game/gone")).GameDir, Root("game\\B"), "renamed inside game");
        // An update next to the game, that sorts in front of it.
        Game("game/1"); File.WriteAllText(Root("game/1/sce_sys/param.json"), """{"titleId":"PPSA26344","contentVersion":"02.002.000"}""");
        var updated = With(x => x.UpdateDir = "game/1");
        Yes(e.Look(updated) is { GameVersion: "02.002.000" } u && u.GameDir == Root("game\\B") && u.UpdateDir == Root("game\\1"), "the update is not the game, and gives the version");
        Make("game/1/sce_sys/pic0.png"); Make("game/B/sce_sys/pic0.png"); Make("game/B/sce_sys/icon0.png");
        Yes(e.Look(updated) is var v && v.Art == Root("game/1\\sce_sys\\pic0.png").Replace('/', '\\') && v.GameFile("sce_sys", "icon0.png") == Root("game\\B\\sce_sys\\icon0.png"), "a file from the update first");
        Same(e.Fill(updated, e.Look(updated), false)["game"]!["updateFolder"]!.ToString(), "game/1", "the emulator is told of the update");
        File.Delete(Root("game/B/eboot.bin"));
        Yes(e.Look(updated) is { GameOk: true } w && w.GameDir == Root("game\\B"), "eboot.bin only in the update");
        Make("game/B/eboot.bin"); File.Delete(Root("game/1/sce_sys/param.json"));
        Yes(e.Look(updated) is { GameVersion: "01.512.000", UpdateDir: not "" }, "an update without param.json");
        Game("game/1", "PPSA00000");
        Yes(e.Look(updated) is { GameOk: true, UpdateDir: "", GameVersion: "01.512.000" } && e.Look(With(x => x.UpdateDir = "gone")).UpdateDir == "", "an update for another game, or gone");
        Directory.Delete(Root("game/1"), true);
        Game("other");
        Same(e.Look(With(x => x.GameDir = Root("other"))).GameDir, Root("other"), "chosen elsewhere");
        Yes(!e.Look(With(x => x.GameDir = "gone")).GameOk, "a chosen folder that is gone is not replaced silently");
        Same(e.Fill(With(x => x.GameDir = "new"), e.Look(s), false)["game"]!["folder"]!.ToString(), "new", "a choice made while the disk is still read");
        Game("game");
        Same(e.Look(s).GameDir, Root("game"), "the folder itself first");

        Make("nvngx_dlss.dll"); Make("amd_fidelityfx_loader_vk.dll");
        Yes(e.Look(s) is var a && a.DlssDir == Emulator.Root && a.FsrDir == Emulator.Root, "next to the launcher");
        Make("dlss/nvngx_dlss.dll"); Make("fsr/amd_fidelityfx_loader_vk.dll"); Make("own/nvngx_dlss.dll");
        Yes(e.Look(s) is var b && b.DlssDir == Root("dlss") && b.FsrDir == Root("fsr"), "their own folders first");
        Yes(e.Look(With(x => { x.DlssDir = "own"; x.FsrDir = "own"; })) is { FsrDir: "" } c && c.DlssDir == Root("own"), "a chosen folder is the only one");
        Same(Emulator.Short(Root("own\\x")), "own/x"); Same(Emulator.Short("C:\\x"), "C:\\x"); Same(Emulator.Short(Emulator.Root + "2"), Emulator.Root + "2");
    }

    static void ExtraPatches()
    {
        GamePatch[] files =
        [
            Patches.Read("a.json", PatchFile("Less fog", "0x100", "0011")), Patches.Read("b.json", PatchFile("No fog", "101", "00")), Patches.Read("c.json", PatchFile("Next to it", "102", "00")),
            Patches.Read("own.json", PatchFile("Lock", "D5E33D", "00")), Patches.Read("bad.json", PatchFile("Odd", "103", "0")), Patches.Read("not.json", "[]"), Patches.Read("v.json", PatchFile("V", "1", "00", "01.000.000")),
        ];
        Yes(files[0] is { Title: "Less fog", Fault: null } && files[4].Fault != null && files[5].Fault != null && files[6].Fault!.Contains("01.000.000"), "patch files");
        string[] Names(Settings s) => Patches.Combine(s, files).Patch["mods"]!.AsArray().Select(m => m!["name"]!.ToString()).ToArray();
        var none = new Settings();
        Same(Config.Text(Patches.Combine(none, files).Patch), Config.Text(Logic.BuildPatch(none)), "nothing chosen, nothing changed");
        Same(string.Join(",", Patches.Combine(none, files).Refused.Keys.Order()), "bad.json,not.json,own.json,v.json", "refused");
        var some = With(x => x.Patches = ["c.json", "b.json", "a.json", "own.json", "gone.json"]);
        Same(string.Join(",", Names(some).Except(Names(none))), "Less fog,Next to it", "merged");
        var (_, refused) = Patches.Combine(some, files);
        Yes(refused["b.json"].Contains("“Less fog”") && refused["own.json"].Contains("Picture page"), "the reason is said");
        // The files of the package all set size or detail, for use without the launcher.
        foreach (var version in new[] { Logic.GameVersion, Logic.NewerVersion }) foreach (var p in Patches.Load(Path.Combine(AppContext.BaseDirectory, "game_patches"), version))
            Yes(p.Picture && p.Fault == null == (p.Body!["version"]!.ToString() == version), p.File + ": " + p.Fault);
        Yes(Patches.Load(Path.Combine(AppContext.BaseDirectory, "game_patches")).Length > 0, "the package's patches");
        GamePatch[] lod = [Patches.Read("l.json", PatchFile("Lod", "1F9BFC4", "00000000"))];
        Yes(lod[0].Picture && Patches.Combine(none, lod).Refused.Count == 1 && !files[0].Picture, "what the Picture page sets is never a patch too");
    }

    // The game's version 2.002: the same changes at its own places, as find_patch.py found them in its eboot.bin.
    static void NewerGame()
    {
        const string v = Logic.NewerVersion;
        JsonNode File_(string name) => JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "game_patches", name)))!;
        foreach (var (detail, end) in new[] { ("full", ""), ("low", "-low") })
        {
            var body = Logic.BuildPatch(With(x => x.Detail = detail), v);
            Yes(Bytes(body).OrderBy(p => p.Key).SequenceEqual(Bytes(File_($"v2.002-q60-res1440-render1792x1008{end}.json")).OrderBy(p => p.Key)) && body["version"]!.ToString() == v, "2.002, detail " + detail);
        }
        var small = Bytes(Logic.BuildPatch(With(x => x.Output = "1920x1080"), v)); // entry 15 of the table is its own render size there
        foreach (var (at, value) in Bytes(File_("v2.002-res1080-render-only.json"))) if (at < 0xDE01F1) Yes(small.ContainsKey(at), "the render size is at the player's place");
        var e = new Emulator();
        string Patch(string version) => e.Fill(new Settings(), new Info { GameVersion = version }, false)["game"]!["patch"]!.ToString();
        Yes(Patch("") == "game_patch.json" && Patch(v) == "game_patch.json" && Patch("01.700.000") == "", "no patch for an unknown version");
        Yes(Patches.Read("x.json", PatchFile("Fog", "100", "00", v), v) is { Fault: null, Picture: false } && Patches.Read("x.json", PatchFile("Fog", "100", "00"), v).Fault!.Contains(Logic.GameVersion), "extra patches go by the game's version");
    }

    // What the launcher shows and what it writes for the emulator, by card, files and what stood in config.json before.
    static void Upscalers()
    {
        const string amd = "AMD Radeon RX 7900 XT", nvidia = "NVIDIA GeForce RTX 3070 Ti", intel = "Intel(R) Arc(TM) A770 Graphics";
        static Info Pc(string gpu, bool fsr4 = true, bool dlss = true) => new() { Pc = new(gpu, "", 16, 32), Screen = new(3840, 2160), Hz = 240, Threads = 16, FsrDir = "fsr", FsrUpscales = fsr4, DlssDir = dlss ? "dlss" : "" };
        // Reads such a file, and tells what is shown, then what is written: DLSS, FSR and its model.
        static string Goes(string upscaling, Info info, Action<Settings>? change = null)
        {
            File.WriteAllText(Emulator.ConfigFile, $$"""{"upscaling":{{upscaling}},"launcher":{"suggested":true,"defaults":1} }""");
            var e = new Emulator();
            var s = e.LoadSettings(out _)!;
            change?.Invoke(s);
            var to = e.Fill(s, info, false)["upscaling"]!;
            return $"{Logic.RunningUpscaler(s, info)}: {to["dlss"]!["enabled"]} {to["fsr"]!["enabled"]} {to["fsr"]!["model"]}";
        }
        const string before = """{"dlss":{"enabled":false}}""", fresh = "{}", chosen = """{"dlss":{"enabled":false},"fsr":{"enabled":true,"model":"int8-lite"}}""";
        foreach (var (dlss, files) in new[] { (true, "with DLSS files"), (false, "without") })
        {
            Same(Goes(fresh, Pc(amd, dlss: dlss)), "fsr4: false true int8-lite", "a new AMD PC " + files);
            Same(Goes(before, Pc(amd, dlss: dlss)), "fsr4: false true int8-lite", "an AMD PC from before FSR 4 " + files);
            Same(Goes("""{"dlss":{"enabled":true}}""", Pc(amd, dlss: dlss)), "fsr4: false true int8-lite", "from an NVIDIA PC to an AMD one " + files);
        }
        Same(Goes(chosen, Pc(amd, fsr4: false)), "game: false true int8-lite", "AMD without the upscaler: FSR 3, and the choice stays");
        Same(Goes("""{"dlss":{"enabled":false},"fsr":{"enabled":false}}""", Pc(amd)), "game: false false int8-lite", "FSR 3 chosen on AMD");

        Same(Goes(chosen, Pc(nvidia)), "game: false false int8-lite", "from an AMD PC to an NVIDIA one");
        Same(Goes(chosen, Pc(nvidia), s => Logic.Suggest(s, Pc(nvidia))), "dlss: true false int8-lite", "and a suggestion there");
        Same(Goes(before, Pc(nvidia)), "game: false false int8-lite", "FSR 3 chosen on NVIDIA");
        Same(Goes(fresh, Pc(nvidia)), "dlss: true false int8-lite", "NVIDIA");
        Same(Goes(fresh, Pc(nvidia, dlss: false)), "game: true false int8-lite", "NVIDIA without DLSS: the choice stays");
        Same(Goes(fresh, Pc("")), "dlss: true false int8-lite", "a card without a name, as before");
        foreach (var file in new[] { fresh, before, chosen }) Same(Goes(file, Pc(intel)), "game: false false int8-lite", "Intel");

        // By hand.
        foreach (var model in new[] { "int8", "int8-rdna2", "fp8", "", "one of tomorrow" })
        {
            var file = $$"""{"dlss":{"enabled":false},"fsr":{"enabled":true,"model":"{{model}}"} }""";
            Same(Goes(file, Pc(amd)), "fsr4: false true " + model, "a model by hand");
            Same(Goes(file, Pc(amd), s => Logic.Suggest(s, Pc(amd))), "fsr4: false true " + model, "and after a suggestion");
            Same(Goes(file, Pc(nvidia)), "game: false false " + model, "not on NVIDIA, but kept");
        }
        const string fsr31 = """{"fsr":{"enabled":true,"model":"fsr3"}}""";
        foreach (var gpu in new[] { amd, nvidia, intel }) Same(Goes(fsr31, Pc(gpu)), "fsr4: false true fsr3", "the library's FSR 3 on every card");
        File.Delete(Emulator.ConfigFile);

        // An even beat from an AMD PC does not stay with another card's suggestion, one flip by hand does.
        var moved = new Settings();
        Logic.Suggest(moved, Pc(amd));
        Yes(moved is { FlipsWhenReady: true, MaxFps: 34, GpuImageFills: true } && Written(moved)["display"]!["maxFps"]!.ToString() == "34" && Written(moved)["gpuBackend"]!["imageFills"]!.GetValue<bool>(), "AMD's pace and fills are written");
        Logic.Suggest(moved, Pc(nvidia));
        Yes(moved is { FlipsWhenReady: false, MaxFps: 0, Upscaler: "dlss" }, "and gone on NVIDIA");
        var own = With(x => x.FlipsWhenReady = true);
        Logic.Suggest(own, Pc(nvidia));
        Yes(own.FlipsWhenReady, "by hand it stays");
    }

    // Reflex reaches the emulator only with an NVIDIA card, also with a config.json from another PC.
    static void Reflexes()
    {
        static string Goes(string display, string gpu)
        {
            File.WriteAllText(Emulator.ConfigFile, $$"""{"display":{{display}},"launcher":{"suggested":true,"defaults":1} }""");
            var e = new Emulator();
            var s = e.LoadSettings(out _)!;
            return $"{e.Fill(s, new() { Pc = new(gpu, "", 12, 32) }, false)["display"]!["reflex"]}";
        }
        const string nvidia = "NVIDIA GeForce RTX 3070 Ti", amd = "AMD Radeon RX 7900 XT";
        Same(Goes("{}", nvidia), "off", "off unless chosen");
        Same(Goes("""{"reflex":"on"}""", nvidia), "on");
        Same(Goes("""{"reflex":"boost"}""", nvidia), "boost");
        Same(Goes("""{"reflex":"fast"}""", nvidia), "off", "nonsense");
        Same(Goes("""{"reflex":"boost"}""", amd), "off", "from an NVIDIA PC to an AMD one");
        File.Delete(Emulator.ConfigFile);
        var suggested = With(x => x.Reflex = "on");
        Logic.Suggest(suggested, new() { Pc = new(nvidia, "", 8, 32) });
        Yes(suggested.Reflex == "off", "a suggestion takes what was measured");
    }

    // Who makes the generated frames, by card, files and what came along from another PC.
    static void Generators()
    {
        static Info Pc(string gpu, string? lacks = null) => new() { Pc = new(gpu, "", 12, 32), FsrDir = "fsr", FsrUpscales = true, DlssDir = "dlss", StreamlineDir = "sl", StreamlineLacks = lacks };
        static string Goes(string method, Info info)
        {
            File.WriteAllText(Emulator.ConfigFile, $$"""{"upscaling":{"frameGeneration":{{method}} },"launcher":{"suggested":true,"defaults":1} }""");
            var e = new Emulator();
            var s = e.LoadSettings(out _)!;
            return $"{Logic.RunningGenerator(s, info)}: {e.Fill(s, info, false)["upscaling"]!["frameGeneration"]!["method"]}";
        }
        const string chosen = """{"enabled":true,"method":"dlss","multiplier":4}""", before = """{"enabled":true}""", odd = """{"method":"amd","multiplier":9}""";
        string[] able = ["NVIDIA GeForce RTX 4050 Laptop GPU", "NVIDIA GeForce RTX 4070 Ti SUPER", "NVIDIA GeForce RTX 4090", "NVIDIA GeForce RTX 5060", "NVIDIA GeForce RTX 5090"];
        string[] others = ["NVIDIA GeForce RTX 3070 Ti", "NVIDIA GeForce RTX 3090", "NVIDIA GeForce GTX 1050", "NVIDIA Quadro RTX 4000", "NVIDIA Quadro RTX 5000", "AMD Radeon RX 7900 XT", "Intel(R) Arc(TM) A770 Graphics", ""];
        foreach (var gpu in able)
        {
            Same(Goes(before, Pc(gpu)), "fsr: fsr", "FSR unless chosen: " + gpu);
            Same(Goes(chosen, Pc(gpu)), "dlss: dlss", gpu);
            Same(Goes(chosen, Pc(gpu, "sl.pcl.dll")), "fsr: dlss", "a file is missing, and the choice stays: " + gpu);
            Same(Goes(odd, Pc(gpu)), "fsr: fsr", "nonsense: " + gpu);
        }
        foreach (var gpu in others) foreach (var file in new[] { chosen, before }) Same(Goes(file, Pc(gpu)), "fsr: fsr", "from an RTX 40 PC to " + gpu);
        Same(string.Join(" ", able.Concat(others).Select(g => Logic.MostFrames(Pc(g)))), "2 2 2 4 4 0 0 0 0 0 0 0 0");
        File.Delete(Emulator.ConfigFile);
        var suggested = With(x => x.FrameGenMethod = "dlss");
        Logic.Suggest(suggested, Pc(able[1]));
        Yes(suggested is { FrameGenMethod: "fsr", FrameGen: true }, "a suggestion takes what was tested");
        Yes(Settings.Parse("""{"frameGenMultiplier":9}""").FrameGenMultiplier == 4 && Settings.Parse("""{"frameGenMultiplier":0}""").FrameGenMultiplier == 2, "within its limits");
    }

    // Every catalog says the same things with the same values, and a language that is not there falls back.
    static void Languages()
    {
        static string Values(string text) => string.Join(",", System.Text.RegularExpressions.Regex.Matches(text, @"\{(\d+)").Select(m => m.Groups[1].Value).Distinct().Order());
        var english = Strings.Catalog(Localization.English);
        foreach (var locale in Localization.Locales)
        {
            var words = Strings.Catalog(locale);
            Yes(words.Count > 0 && Localization.NameOf(locale) != "", locale + " is readable and has a name");
            foreach (var (id, text) in words) _ = string.Format(text, new object[10]); // no stray braces
            foreach (var (id, text) in words)
            {
                Yes(english.ContainsKey(id), $"{locale}: {id} is not in the English catalog");
                Same(Values(text), Values(english[id]), $"{locale}: the values of {id}");
                Yes(text != "" || id == "language.font", $"{locale}: {id} is empty");
            }
        }
        foreach (var c in Logic.Controls) Yes(english.ContainsKey("control." + c.Id) && !c.Button.Contains('.'), "words for " + c.Id);
        foreach (var l in Localization.ConsoleLanguages) Yes(english.ContainsKey("system.console." + l.Locale), "a name for " + l.Locale);

        Localization.Use("zh-Hans");
        Yes(Localization.Locale == "zh-Hans" && Tr("nav.play") == Strings.Catalog("zh-Hans")["nav.play"], "a chosen language");
        Same(Config.Text(Logic.BuildPatch(With(x => x.Detail = "low"))), Config.Text(InEnglish(() => Logic.BuildPatch(With(x => x.Detail = "low")))), "the game patch is the same in every language");
        Localization.Use("nowhere");
        Yes(Localization.Locale == Localization.SystemLocale, "an unknown one is that of Windows");
        Localization.SystemLocale = "tr-TR";
        Localization.Use("");
        Yes(Localization.Locale == Localization.English, "Windows in a language without a catalog");
        Localization.SystemLocale = "zh-Hans";
        Localization.Use("");
        Yes(Localization.Locale == "zh-Hans", "Windows in a language with one");
        Localization.SystemLocale = Localization.English;
        Localization.Use("");
        Same(Tr("no.such.id"), "no.such.id", "an unknown id");

        Yes(Settings.Parse("""{"uiLanguage":"zh-Hans"}""").UiLanguage == "zh-Hans" && Settings.Parse("""{"uiLanguage":"nowhere"}""").UiLanguage == "", "the setting");
        var cheats = new System.Text.Json.Nodes.JsonObject();
        Config.Write(cheats, With(x => x.CheatMenu = true), "", false);
        Yes(Config.Get(cheats, "cheats.menu")?.ToString() == "true" && Config.Read(cheats).CheatMenu && !new Settings().CheatMenu, "the cheat menu: off unless chosen");
        var file = new JsonObject();
        Config.Write(file, With(x => x.UiLanguage = "zh-Hans"), "", false);
        Yes(file["launcher"]!["language"]!.ToString() == "zh-Hans" && Config.Read(file).UiLanguage == "zh-Hans", "its place in config.json");
    }
    static T InEnglish<T>(Func<T> work)
    {
        var before = Localization.Locale;
        Localization.Use(Localization.English);
        try { return work(); } finally { Localization.Use(before); }
    }

    public static void Run()
    {
        Upscalers();
        Generators();
        Reflexes();
        Languages();
        var s = With(_ => { });
        var facts = new LaunchFacts("F:\\game\\X", "", "p.json", "C:\\d l", "C:\\f", true, true);

        // The default patch writes the same bytes as the file the owner plays with.
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        var patches = Environment.GetEnvironmentVariable("YOTEI_PATCHES") ?? "E:/Games/compressed/ghostofyoeti/game/tools/game_patches";
        if (Directory.Exists(patches))
        {
            Dictionary<int, string> Tested(string file) => Bytes(JsonNode.Parse(File.ReadAllText(Path.Combine(patches, file)))!);
            void Equal(Dictionary<int, string> a, Dictionary<int, string> b, string what) { Same(a.Count, b.Count, what); foreach (var (at, v) in a) Same(b.GetValueOrDefault(at), v, what + " " + at.ToString("X")); }
            Equal(Bytes(Logic.BuildPatch(s)), Tested("q60-res1440-render1792x1008.json"), "quality");
            Equal(Bytes(Logic.BuildPatch(With(x => x.Scale = "native"))), Tested("q60-res1440.json"), "native");
            var reduced = Bytes(Logic.BuildPatch(With(x => x.Detail = "reduced")));
            foreach (var (at, v) in Tested("res1440-level4.json")) if (at >= 0x1F9BFC0) Same(reduced.GetValueOrDefault(at), v, "reduced " + at.ToString("X"));
            var low = Bytes(Logic.BuildPatch(With(x => x.Detail = "low")));
            foreach (var (at, v) in Tested("res1440-strong.json")) if (at != 0xD5E33D && at >= 0x1A785E0) Same(low.GetValueOrDefault(at), v, "low " + at.ToString("X"));
        }
        else Console.WriteLine("SKIPPED: no tested patches at " + patches);
        foreach (var o in Logic.Outputs) foreach (var c in Logic.Scales)
        {
            var x = With(y => { y.Output = o.Id; y.Scale = c.Id; });
            var r = Logic.RenderSize(x);
            Yes(r.W <= o.W && r.H <= o.H && r.W * o.H == r.H * o.W, o.Id + c.Id);
            Bytes(Logic.BuildPatch(x));
        }
        Yes(JsonNode.Parse(Config.Text(Logic.BuildPatch(s)))!["id"]!.ToString() == "PPSA26344", "patch text");

        // Command line: folders with spaces stay one argument, off means absent.
        static bool Has(List<string> a, params string[] x) => a.IndexOf(x[0]) is >= 0 and var i && x.Select((v, n) => a[i + n] == v).All(v => v);
        var args = Logic.BuildLaunch(s, facts).Args;
        Yes(Has(args, "--game", "F:\\game\\X") && Has(args, "--dlss-folder", "C:\\d l") && Has(args, "--frame-generation-max", "100") && args.Contains("--native-rt"), "args 1");
        Yes(args.Contains("Square=Mouse:Left") && !args.Any(a => a.StartsWith("Pad:")) && !args.Contains("MouseLook=On") && !args.Contains("--controller-color"), "args 2");
        args = Logic.BuildLaunch(With(x => { x.FrameGen = false; x.Upscaler = "game"; x.RayTracing = false; x.LightMode = "mine"; }), facts with { PadConnected = false }).Args;
        Yes(!args.Contains("--frame-generation") && !args.Contains("--fsr3-to-dlss") && !args.Contains("--native-rt"), "args 3");
        Yes(Has(args, "--controller-color", "#F0AE14") && args.Contains("MouseLook=On"), "args 4");
        Yes(!Logic.BuildLaunch(s, facts with { PadConnected = false, MouseLookOption = false }).Args.Contains("MouseLook=On"), "args 5");
        Yes(Logic.BuildLaunch(With(x => x.Keys = x.Keys.ToDictionary(p => p.Key, _ => "")), facts).Args.Contains("Keyboard=Disabled"), "no keys");
        Yes(Logic.BuildLaunch(With(x => x.PadKeys = new(x.PadKeys) { ["Cross"] = "East", ["Circle"] = "South" }), facts).Args.Contains("Pad:Cross=East"), "pad keys");
        Yes(Has(Logic.BuildLaunch(With(x => x.MouseSpeed = 1.3), facts).Args, "MouseSensitivity=1.3"), "decimal point");
        Same(string.Join("|", Logic.SplitArgs("""--a "b c" d""")), "--a|b c|d");
        Same(string.Join("|", Logic.SplitArgs("""--keymap Cross="Left Shift" """)), "--keymap|Cross=Left Shift");

        // "Suggest for this PC" gives the owner's PC exactly the owner's settings, and never more than a small card can take.
        static Settings Best(string gpu, int vram, int w, int h) { var x = new Settings(); Logic.Suggest(x, new Info { Pc = new(gpu, "", vram, 32), Screen = new(w, h), Threads = Environment.ProcessorCount, FsrDir = "x" }); return x; }
        Same(Best("NVIDIA GeForce RTX 3070 Ti", 8, 2560, 1440).ToJson(), new Settings().ToJson(), "owner");
        var small = Best("NVIDIA GeForce GTX 1060 6GB", 6, 2560, 1440);
        Yes(small.Output == "1920x1080" && small.Upscaler == "game" && !small.RayTracing && small.TextureSkip == 2, "small card");
        Yes(Best("AMD Radeon RX 6800 XT", 16, 3840, 2160).RayTracing, "RX 6800");
        Yes(Best("AMD Radeon RX 580 Series", 8, 1366, 768) is { Output: "1280x720", RayTracing: false }, "RX 580");

        // AMD: what was played on an RX 7900 XT.
        static Settings Amd(string gpu, int vram, int w, int h, int hz) { var x = new Settings(); Logic.Suggest(x, new Info { Pc = new(gpu, "", vram, 32), Screen = new(w, h), Hz = hz, Threads = 16, FsrDir = "x", FsrUpscales = true }); return x; }
        var played = Amd("AMD Radeon RX 7900 XT", 20, 3840, 2160, 240);
        Yes(played is { Output: "3840x2160", Scale: "twothirds", Detail: "full", Upscaler: "fsr4", FsrModel: "int8-lite", FrameGen: false, RayTracing: true, TextureSkip: 0, AsyncCompute: true, OcclusionQueries: false, GpuImageFills: true, FlipsWhenReady: true, MaxFps: 34, Fps: 60, ShaderThreads: 4 } && Logic.IsTested(played), "the tested setup");
        Yes(Amd("AMD Radeon RX 6800", 16, 3840, 2160, 60) is { Output: "3840x2160", Scale: "performance", MaxFps: 30, FrameGen: false }, "a slower AMD card");
        Yes(Amd("AMD Radeon RX 7900 XT", 20, 2560, 1440, 144) is { Output: "2560x1440", Scale: "quality", MaxFps: 30 }, "a 1440p screen");
        // Other cards: every value as it was before there was a setup for AMD.
        Same(Best("NVIDIA GeForce RTX 4090", 24, 3840, 2160).ToJson(), With(x => (x.Output, x.TextureSkip) = ("3840x2160", 0)).ToJson(), "RTX 4090");
        Same(Best("NVIDIA GeForce RTX 3060", 12, 1920, 1080).ToJson(), With(x => (x.Output, x.TextureSkip) = ("1920x1080", 0)).ToJson(), "RTX 3060");
        Same(small.ToJson(), With(x => (x.Output, x.Scale, x.Upscaler, x.RayTracing, x.Detail, x.TextureSkip) = ("1920x1080", "balanced", "game", false, "reduced", 2)).ToJson(), "GTX 1060");
        Same(Best("Intel(R) Arc(TM) A770 Graphics", 16, 2560, 1440).ToJson(), With(x => (x.Upscaler, x.TextureSkip) = ("game", 0)).ToJson(), "Arc A770");

        // Every preset key is unique and allowed.
        foreach (var name in new[] { "mouse", "kyty", "pad" })
        {
            var used = Logic.Preset(name).Values.Where(v => v != "").ToArray();
            Same(used.Distinct().Count(), used.Length, name);
            Yes(!used.Any(Logic.Reserved.Contains), name);
        }
        foreach (var c in Logic.Controls) if (c.Pad is { Length: > 0 } pad) Yes(Enum.TryParse<PadButtons>(pad, out _), pad);
        var (map, lost) = Logic.Bind(new() { ["A"] = "Q", ["B"] = "E" }, "B", "Q");
        Yes(lost == "A" && map["A"] == "" && map["B"] == "Q", "bind");

        // Keys: Arabic layout falls back to the key's place, letters follow the layout otherwise.
        Same(Logic.KeyName(PhysicalKey.Q, "ض", false), "Q"); Same(Logic.KeyName(PhysicalKey.Q, "a", false), "A"); Same(Logic.KeyName(PhysicalKey.NumPad5, "5", false), "Keypad 5");
        Same(Logic.KeyName(PhysicalKey.ShiftRight, null, true), "Left Shift"); Same(Logic.KeyName(PhysicalKey.Semicolon, "ö", false), "ö"); Same(Logic.KeyName(PhysicalKey.Semicolon, "ك", false), ";");
        Same(Logic.KeyName(PhysicalKey.Digit3, "3", false), "3"); Same(Logic.KeyName(PhysicalKey.Enter, "\r", false), "Return"); Same(Logic.KeyName(PhysicalKey.F6, null, false), "F6");
        Same(Logic.KeyName(PhysicalKey.ArrowUp, null, false), "Up"); Same(Logic.KeyName(PhysicalKey.MetaLeft, null, false), ""); Same(Logic.KeyName(PhysicalKey.W, "\u0017", false), "W");

        // Damaged settings never stop the launcher, good ones survive a round trip.
        Same(Settings.Parse("\"x\"").ToJson(), new Settings().ToJson()); Same(Settings.Parse("{oh").ToJson(), new Settings().ToJson());
        var bad = Settings.Parse("""{"output":"9x9","frameGenMax":900,"keys":{"Cross":5,"L1":"X"},"fps":"60","lightColor":"red","hdr":1,"gpu":2.0,"textureSkip":null}""");
        Yes(bad is { Output: "2560x1440", FrameGenMax: 100, LightColor: "#F0AE14", Hdr: false, Fps: 60, Gpu: 2, TextureSkip: 1 } && bad.Keys["Cross"] == "Space" && bad.Keys["L1"] == "X", "damaged settings");
        var turned = With(x => { x.Hdr = true; x.MouseSpeed = 2.5; x.Keys = new(x.Keys) { ["Cross"] = "'" }; });
        Same(Settings.Parse(turned.ToJson()).ToJson(), turned.ToJson(), "round trip");

        ConfigFile();
        Files();
        ExtraPatches();
        NewerGame();

        // DualSense report: cross + L1 + right on the pad, left stick up, 80 % and charging. Cable, then Bluetooth.
        foreach (var wireless in new[] { false, true })
        {
            var report = new byte[78]; var at = wireless ? 2 : 1;
            report[at] = 128; report[at + 1] = 0; report[at + 2] = 128; report[at + 3] = 128; report[at + 7] = 0x22; report[at + 8] = 0x01; report[at + 52] = 0x18;
            report[at + 4] = 39; report[at + 5] = 240;
            var (state, input) = DualSense.Decode(report, wireless, "DualSense");
            Yes(input is { L2: 39, R2: 240 }, "analog trigger travel");
            Yes(state is { Battery: 85, Charging: true } && state.Wireless == wireless, "battery");
            Yes(input.Down == (PadButtons.South | PadButtons.LeftShoulder | PadButtons.DpadRight) && input is { LeftY: -1, LeftX: 0 }, "buttons " + input);
        }

        // DInput (joyGetPosEx): known 8BitDo Ultimate 2C order, generic order and POV hat.
        static Pads.Joy Jy(uint buttons, int x = 32767, int y = 32767, int z = 0, int r = 0, int u = 32767, int v = 32767, int pov = -1, int number = 0) =>
            new() { buttons = (int)buttons, x = x, y = y, z = z, r = r, u = u, v = v, pov = pov, number = number };
        static Pads.JoyCaps Cap(ushort mid, ushort pid, int caps) => new() { mid = mid, pid = pid, wCaps = caps, numButtons = 15 };
        // 2C DInput: L4=b2 R4=b5 L2=b8 R2=b9 Guide=b12; POV up; axes X,Y,Rx(U),Ry(R) - no V.
        var (cState, cInput) = DInput.Decode(Jy(1u << 2 | 1u << 5 | 1u << 8 | 1u << 9 | 1u << 12, x: 0, y: 65535, r: 0, u: 0, pov: 0),
            Cap(0x2DC8, 0x301C, 0x16), "8BitDo Ultimate 2C");
        Yes(cInput.Down == (PadButtons.LeftPaddle1 | PadButtons.RightPaddle1 | PadButtons.LeftTrigger | PadButtons.RightTrigger | PadButtons.Guide | PadButtons.DpadUp), "2C buttons " + cInput);
        Yes(cInput is { LeftX: -1, LeftY: -1, RightX: -1, RightY: 1 }, "2C axes " + cInput);
        Yes(cState is { Readable: true, CanShake: false, CanRead: true }, "2C readable without rumble");
        var (gState, gInput) = DInput.Decode(Jy(1u << 0 | 1u << 4 | 1u << 6, z: 65535, r: 0, pov: 9000, v: 65535, u: 0),
            Cap(0x045E, 0x028E, 0x1F), "Generic pad");
        Yes(gInput.Down == (PadButtons.South | PadButtons.LeftShoulder | PadButtons.Back | PadButtons.DpadRight | PadButtons.LeftTrigger), "generic buttons " + gInput);
        Yes(gInput is { L2: 255, R2: 0, RightX: 1, RightY: 1 }, "generic triggers/axes " + gInput);
        Yes(gState is { Readable: true, CanRead: true, CanShake: false }, "generic state");
        Yes(DInput.Decode(Jy(0, pov: 0xFFFF), Cap(0x1234, 0x5678, 0x10), "x").Item2.Down == PadButtons.None, "POV centred");
        Yes(DInput.Decode(Jy(0, pov: 13500), Cap(0x1234, 0x5678, 0x10), "x").Item2.Down == (PadButtons.DpadDown | PadButtons.DpadRight), "POV diagonal");
        Same(Marshal.SizeOf<Pads.Joy>(), 52, "JOYINFOEX layout"); Same(Marshal.SizeOf<Pads.JoyCaps>(), 728, "JOYCAPS layout");
        Same(Logic.Label("LeftPaddle1"), "L4"); Same(Logic.Label("RightPaddle1"), "R4");
        Same(Emulator.Quote("a b\\"), "\"a b\\\\\""); Same(Emulator.Quote("a\"b"), "\"a\\\"b\"");
        Console.WriteLine("logic OK");
    }
}
