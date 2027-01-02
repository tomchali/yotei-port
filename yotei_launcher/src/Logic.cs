using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia.Input;

namespace Yotei;

public sealed record Output(string Id, int W, int H, string Name);
public sealed record Scale(string Id, double Ratio) { public string Name => Tr("picture.scale." + Id); }
/// Name: for the game patch, the same in every language. Title: for the player.
public sealed record Detail(string Id, string Name, float Lod = 0, int Sun = 0, bool Small = false) { public string Title => Tr("picture.detail." + Id); }
/// One control of the game's controller: id for the emulator and its key in each preset. Pad null: cannot be moved to another button.
public sealed record GameControl(string Id, string Mouse, string Kyty, string? Pad)
{
    /// What it does in the default layout.
    public string Action => Tr("control." + Id);
    /// The part of the controller it sits on.
    public string Button => string.IsNullOrEmpty(Pad) ? Tr($"control.{Id}.button") : Logic.Label(Pad);
}
public readonly record struct Pixels(int W, int H)
{
    public override string ToString() => $"{W}\u00a0×\u00a0{H}";
}
public sealed record LaunchFacts(string GameDir, string UpdateDir, string PatchFile, string DlssDir, string FsrDir, bool PadConnected, bool MouseLookOption);

/// The buttons of a controller by the emulator's names.
[Flags]
public enum PadButtons
{
    None = 0, South = 1, East = 2, West = 4, North = 8, LeftShoulder = 16, RightShoulder = 32, LeftTrigger = 64, RightTrigger = 128,
    Back = 256, Start = 512, LeftStick = 1024, RightStick = 2048, DpadUp = 4096, DpadDown = 8192, DpadLeft = 16384, DpadRight = 32768, Guide = 65536, Touchpad = 131072,
    RightPaddle1 = 262144, LeftPaddle1 = 524288, RightPaddle2 = 1048576, LeftPaddle2 = 2097152,
}

/// Pure rules: settings in, game patch and the command line of older emulators out.
public static class Logic
{
    public const string TitleId = "PPSA26344", GameVersion = "01.512.000", NewerVersion = "02.002.000";
    /// Where a version of the game keeps what the patch changes, as game_patches/find_patch.py prints it. The words are the code in front of the
    /// changed number, or all of it. Another version: run the script on its eboot.bin and add a line.
    sealed record Places(int Table, int Output, int High, string HighCode, string WideCode, int Width, string WidthCode, int Height, string HeightCode, int Whole,
        int Lock, string LockCode, int Late, int Early, string Flag, int Detail, int Lamps, int Rays = 0);
    static readonly Dictionary<string, Places> Known = new()
    {
        [GameVersion] = new(0x1A785E0, 0xD5C5D2, 0xD5CA0A, "C705DC625A04", "C70572EA2704", 0xD5E3C4, "817B24", 0xD5E3CD, "817B28", 0xD5E445,
            0xD5E33C, "8B8B48783200", 0xD5E86E, 0xD5E821, "07753200", 0x1F9BFC0, 0x1346B8C),
        [NewerVersion] = new(0x1AF8190, 0xDDE5E5, 0xDDE9C0, "C705D6395E04", "C7059C4B2B04", 0xDE020B, "BA", 0xDE021F, "81F6", 0xDE0271,
            0xDE01EC, "8B8B10EE3200", 0xDE077B, 0xDE0723, "E7EA3200", 0x20382E0, 0x13B813C, 0x1105B26),
    };
    public static bool Knows(string version) => Known.ContainsKey(version);

    public const string Ultrawide = "3440x1440";
    // The bundled 43:18 patch uses these eight-pixel-aligned increments.
    static readonly Pixels UltrawideStep = new(344, 144);
    public static readonly Output[] Outputs = [new("1280x720", 1280, 720, "720p"), new("1920x1080", 1920, 1080, "1080p"), new("2560x1440", 2560, 1440, "1440p"), new(Ultrawide, 3440, 1440, "Ultrawide"), new("3840x2160", 3840, 2160, "4K")];
    public static readonly Scale[] Scales = [new("native", 1), new("quality", 0.7), new("twothirds", 2 / 3.0), new("balanced", 0.6), new("performance", 0.5)];
    public static readonly Detail[] Details = [new("full", "Full"), new("reduced", "Reduced", 0.7f, 3), new("low", "Low", 0.2f, 2, true)];
    // Played for hours by the owner, and the last one by iko14 on an RX 7900 XT; every other pair is offered as untested.
    static readonly string[] Tested = ["2560x1440/quality", "2560x1440/native", "3840x2160/twothirds"];

    public static readonly GameControl[] Controls =
    [
        new("Square", "Mouse:Left", "K", "West"),
        new("Triangle", "Mouse:Right", "I", "North"),
        new("L1", "Q", "Q", "LeftShoulder"),
        new("Circle", "Left Ctrl", "L", "East"),
        new("R1", "R", "E", "RightShoulder"),
        new("L2", "Left Alt", "Z", "LeftTrigger"),
        new("R2", "E", "C", "RightTrigger"),
        new("Down", "F", "Down", "DpadDown"),
        new("LeftStickUp", "W", "W", null),
        new("LeftStickDown", "S", "S", null),
        new("LeftStickLeft", "A", "A", null),
        new("LeftStickRight", "D", "D", null),
        new("Cross", "Space", "J", "South"),
        new("L3", "Left Shift", "Left Shift", "LeftStick"),
        new("R3", "C", "Left Ctrl", "RightStick"),
        new("RightStickUp", "Up", "T", null),
        new("RightStickDown", "Down", "G", null),
        new("RightStickLeft", "Left", "F", null),
        new("RightStickRight", "Right", "H", null),
        new("TouchPadSwipeUp", "G", "", null),
        new("TouchPadSwipeDown", "V", "", null),
        new("TouchPadSwipeLeft", "B", "", null),
        new("TouchPadSwipeRight", "N", "", null),
        new("TouchPad", "M", "Backspace", "Touchpad"),
        new("Options", "Tab", "Return", "Start"),
        new("Up", "1", "Up", "DpadUp"),
        new("Left", "2", "Left", "DpadLeft"),
        new("Right", "3", "Right", "DpadRight"),
        new("TouchPadMode", "F6", "F6", ""),
        new("GyroToggle", "", "", "Back"),
        new("SpeakerVolume", "", "1", ""),
        new("VibrationIntensity", "", "2", ""),
        new("TriggerEffectIntensity", "", "3", ""),
    ];
    /// Keys the emulator keeps for itself.
    public static readonly string[] Reserved = ["F1", "F2", "F7", "F8", "F11"];

    /// A ready layout: "mouse" (keyboard and mouse), "kyty" (keyboard only) or "pad".
    public static Dictionary<string, string> Preset(string name) => Controls.ToDictionary(c => c.Id, c => name switch { "mouse" => c.Mouse, "kyty" => c.Kyty, _ => c.Pad ?? "" });
    public static bool SameKeys(Dictionary<string, string> a, Dictionary<string, string> b) => Controls.All(c => a.GetValueOrDefault(c.Id, "") == b.GetValueOrDefault(c.Id, ""));

    public static Output OutputOf(Settings s) => Outputs.First(o => o.Id == s.Output);
    // Whole steps of 128x72, like the game's own size table.
    public static Pixels RenderSize(Settings s, string? scale = null)
    {
        var step = s.Output == Ultrawide ? UltrawideStep : new Pixels(128, 72);
        var steps = (int)Math.Floor(OutputOf(s).W * Scales.First(x => x.Id == (scale ?? s.Scale)).Ratio / step.W + 0.5);
        return new(steps * step.W, steps * step.H);
    }
    public static bool IsTested(Settings s) => Tested.Contains(s.Output + "/" + s.Scale) && s.Detail == "full";

    /// As the emulator's own default. More threads were reported to be less stable.
    public static int UsualShaderThreads(int threads) => Math.Clamp(threads - 1, 1, 4);

    /// A starting point from the card's name, its memory and the screen. A rule of thumb, not a measurement.
    public static void Suggest(Settings s, Info info)
    {
        var (gpu, vram) = (info.Pc.Gpu, info.Pc.Vram);
        var rtx = Regex.IsMatch(gpu, @"\bRTX\b", RegexOptions.IgnoreCase);
        var strong = vram >= 8;
        var fits = Outputs.Where(o => o.W <= info.Screen.W && o.H <= info.Screen.H && (o.W <= 1920 || strong) && (o.W <= 2560 || vram >= 16));
        s.Output = (fits.LastOrDefault() ?? Outputs[0]).Id;
        s.Scale = strong ? "quality" : vram >= 6 ? "balanced" : "performance";
        s.Upscaler = rtx ? "dlss" : "game";
        s.RayTracing = rtx || Regex.IsMatch(gpu, @"RX\s?(6[4-9]|7[4-9]|9[0-9])\d\d", RegexOptions.IgnoreCase) || Regex.IsMatch(gpu, @"\bArc\b", RegexOptions.IgnoreCase);
        s.Detail = strong ? "full" : "reduced";
        s.TextureSkip = vram >= 12 ? 0 : strong ? 1 : 2;
        s.FrameGen = info.FsrDir != "";
        s.FrameGenMax = 100;
        s.FrameGenMethod = "fsr"; // The one that was tested.
        s.Reflex = "off"; // Not measured yet.
        s.Fps = 60;
        s.ShaderThreads = UsualShaderThreads(info.Threads);
        if (s.MaxFps > 0) DropEven(s); // from another PC's card
        if (!IsAmd(info)) return;
        s.Upscaler = "fsr4";
        // What was played on an RX 7900 XT: at least 30 frames, evenly spaced, and a good picture before more frames. Slower cards draw less for a 4K picture.
        if (s.Output == "3840x2160") s.Scale = Regex.IsMatch(gpu, @"RX\s?(79\d\d|90[78]\d)", RegexOptions.IgnoreCase) ? "twothirds" : "performance";
        (s.FrameGen, s.AsyncCompute, s.OcclusionQueries, s.GpuImageFills, s.Tessellation) = (false, true, false, true, false);
        KeepEven(s, info.Hz);
    }

    /// Even times between frames: every 7th picture of a 240 Hz screen, and 30 frames on slower ones, which most of them can divide.
    public static void KeepEven(Settings s, int hz) => (s.FlipsWhenReady, s.MaxFps) = (true, hz >= 200 ? 34 : 30);
    public static void DropEven(Settings s) => (s.FlipsWhenReady, s.MaxFps) = (false, 0);
    public static bool IsAmd(Info info) => Regex.IsMatch(info.Pc.Gpu, @"\b(AMD|Radeon)\b", RegexOptions.IgnoreCase);
    /// A card whose name was not found may be one.
    public static bool IsNvidia(Info info) => info.Pc.Gpu == "" || Regex.IsMatch(info.Pc.Gpu, @"\b(NVIDIA|GeForce)\b", RegexOptions.IgnoreCase);

    /// The player's choice as this card can take it: DLSS is for NVIDIA's cards and FSR 4 for AMD's, whatever files or settings came along from another PC.
    /// The FSR 3.1 of AMD's library, by hand in config.json, runs on every card.
    public static string ChosenUpscaler(Settings s, Info info) =>
        s.Upscaler == "game" || (s.Upscaler == "fsr4" && s.FsrModel == "fsr3") ? s.Upscaler
        : IsAmd(info) ? "fsr4" : IsNvidia(info) && s.Upscaler == "dlss" ? "dlss" : "game";
    /// What really runs: that choice, once its files are there.
    public static string RunningUpscaler(Settings s, Info info) =>
        ChosenUpscaler(s, info) switch { "dlss" when info.DlssDir != "" => "dlss", "fsr4" when info.FsrUpscales => "fsr4", _ => "game" };

    /// Frames that DLSS can show for each real one on this card: up to 4 on a GeForce RTX 50, 2 on an RTX 40, and 0 on others, which cannot do it.
    public static int MostFrames(Info info) => Regex.Match(info.Pc.Gpu, @"\bGeForce RTX\s?([45])0[5-9]0\b", RegexOptions.IgnoreCase).Groups[1].Value switch { "5" => 4, "4" => 2, _ => 0 };
    public static string ChosenGenerator(Settings s, Info info) => s.FrameGenMethod == "dlss" && MostFrames(info) > 0 ? "dlss" : "fsr";
    /// What really runs: that choice, once its files are there.
    public static string RunningGenerator(Settings s, Info info) => ChosenGenerator(s, info) == "dlss" && info.StreamlineLacks == null ? "dlss" : "fsr";

    // ---- game patch ----
    static string U32(int n) => Convert.ToHexString(BitConverter.GetBytes(n));
    static string F32(float n) => Convert.ToHexString(BitConverter.GetBytes(n));
    static string Table(IEnumerable<Pixels> sizes) => string.Concat(sizes.Select(p => U32(p.W) + U32(p.H)));

    static Pixels FitUltrawide(Pixels stock, Output output)
    {
        var step = UltrawideStep;
        var count = Math.Min(Math.Min(stock.W, output.W) / step.W, Math.Min(stock.H, output.H) / step.H);
        return new(count * step.W, count * step.H);
    }

    public static JsonObject BuildPatch(Settings s, string version = GameVersion)
    {
        var at = Known.GetValueOrDefault(version) ?? Known[GameVersion];
        static JsonObject Write(int offset, string off, string on) => new() { ["offset"] = offset.ToString("X"), ["off"] = off, ["on"] = on };
        var mods = new JsonArray();
        void Mod(string name, params JsonNode?[] memory) => mods.Add((JsonNode)new JsonObject { ["name"] = name, ["memory"] = new JsonArray(memory) });

        var output = OutputOf(s);
        var render = RenderSize(s);
        var stock = Enumerable.Range(0, 16).Select(i => new Pixels(3840 - i * 128, 2160 - i * 72)).ToArray();
        var sizes = stock.Select(p => output.Id == Ultrawide
            ? FitUltrawide(p, output)
            : p.W > output.W ? new Pixels(output.W, output.H) : p).ToArray();
        var index = Array.LastIndexOf(sizes, render);
        if (index < 0) { index = 15; sizes[15] = render; }
        if (Table(sizes) != Table(stock)) Mod($"Size table: at most {output.W}x{output.H}", Write(at.Table, Table(stock), Table(sizes)));
        if (output.W != 3840)
        {
            string w = U32(output.W), h = U32(output.H), w4 = U32(3840), h4 = U32(2160);
            Mod($"Output {output.W}x{output.H}",
                Write(at.Output, "48B9" + w4 + h4, "48B9" + w + h),
                Write(at.High, at.HighCode + h4, at.HighCode + h),
                Write(at.High + 10, at.WideCode + w4, at.WideCode + w),
                Write(at.Width, at.WidthCode + w4, at.WidthCode + w),
                Write(at.Height, at.HeightCode + h4, at.HeightCode + h),
                Write(at.Whole, "48BA" + w4 + h4, "48BA" + w + h));
            // The game stops with "Insufficient RTGI memory" in its ray tracing modes when the largest size is not 4K: its one block of memory
            // counts on what a smaller size frees there. 128 MB more. shortcut: not looked up for 1.512, add its place with an eboot.bin of it.
            if (at.Rays != 0) Mod("More memory for ray tracing", Write(at.Rays, "488DB0005C1002", "488DB0005C100A"));
        }
        Mod($"Lock render size at {render.W}x{render.H}", Write(at.Lock, at.LockCode, "B9" + U32(index) + "90"));
        if (s.Fps == 60)
            Mod("Unlock 30 FPS flip rate in Quality mode (60 FPS)",
                Write(at.Late, "0FB683" + at.Flag + "8D740001", "0FB683" + at.Flag + "89C69090"),
                Write(at.Early, "0FB6B3" + at.Flag + "FFC6", "0FB6B3" + at.Flag + "9090"));
        var detail = Details.First(d => d.Id == s.Detail);
        if (detail.Lod != 0)
        {
            var memory = new List<JsonNode?> { Write(at.Detail + 4, F32(1), F32(detail.Lod)), Write(at.Detail + 8, U32(0), U32(detail.Sun - 4)) };
            if (detail.Small) memory.AddRange([Write(at.Detail + 12, U32(0), F32(0.05f)), Write(at.Lamps, "41BF0800000083F808", "41BF0200000083F802")]);
            Mod($"World detail: {detail.Name}", memory.ToArray());
        }
        return new JsonObject
        {
            ["name"] = "Ghost of Yotei", ["id"] = TitleId, ["version"] = version, ["process"] = "eboot.bin",
            ["credits"] = "Resolution lock and detail values from github.com/Erlou93/KytyPS5-Yotei (GPL-2.0, author Erlou)", ["mods"] = mods,
        };
    }

    // ---- command line, for an emulator that does not know config.json ----
    public static string[] SplitArgs(string text) => Regex.Matches(text, """(?:"[^"]*"|[^\s"])+""").Select(m => m.Value.Replace("\"", "")).ToArray();

    public static bool MouseLookOn(Settings s, bool padConnected) => s.MouseLook == "always" || (s.MouseLook == "auto" && !padConnected);
    static string Num(double n) => n.ToString(CultureInfo.InvariantCulture);

    /// "Control=Key" for everything the emulator's --keymap takes.
    public static List<string> Keymap(Settings s, bool mouseLook)
    {
        var entries = new List<string>();
        string Key(GameControl c) => s.Keys.GetValueOrDefault(c.Id, "");
        string Pad(GameControl c) => s.PadKeys.GetValueOrDefault(c.Id, "");
        entries.AddRange(Controls.Where(c => Key(c) != "").Select(c => $"{c.Id}={Key(c)}"));
        if (entries.Count == 0) entries.Add("Keyboard=Disabled");
        // Only sent when changed, so an untouched controller keeps the emulator's own layout.
        if (Controls.Any(c => Pad(c) != (c.Pad ?? "")))
        {
            var pad = Controls.Where(c => Pad(c) != "").Select(c => $"Pad:{c.Id}={Pad(c)}").ToArray();
            entries.AddRange(pad.Length > 0 ? pad : ["Pad=Disabled"]);
        }
        if (s.MouseSpeed != 1) entries.Add("MouseSensitivity=" + Num(s.MouseSpeed));
        if (mouseLook) entries.Add("MouseLook=On");
        return entries;
    }

    public static (List<string> Args, Dictionary<string, string> Env) BuildLaunch(Settings s, LaunchFacts facts)
    {
        var output = OutputOf(s);
        var args = new List<string> { "--game", facts.GameDir, "--game-patch", facts.PatchFile, "--screen-width", output.W.ToString(), "--screen-height", output.H.ToString() };
        void Flag(bool on, params string[] names) { if (on) args.AddRange(names); }
        Flag(facts.UpdateDir != "", "--update-dir", facts.UpdateDir);
        Flag(s.Fullscreen, "--fullscreen", "--hide-cursor");
        Flag(s.Hdr, "--hdr");
        Flag(s.Stretch, "--stretch");
        Flag(s.PresentMode != "Mailbox", "--present-mode", s.PresentMode);
        Flag(s.Gpu >= 0, "--gpu", s.Gpu.ToString());
        Flag(s.SkipIntro, "--no-splash", "--skip-notice-screen");
        Flag(true, "--readback-linear-images", "--shader-cache", "--shader-list");
        Flag(s.Compile == "auto", "--auto-pause-on-compile");
        Flag(s.Compile == "always", "--pause-on-compile");
        Flag(s.Overlay, "--perf-overlay");
        Flag(s.RayTracing, "--native-rt");
        if (s.Upscaler == "dlss" && facts.DlssDir != "")
        {
            Flag(true, "--fsr3-to-dlss", "--dlss-folder", facts.DlssDir);
            Flag(s.DlssPreset != "", "--dlss-preset", s.DlssPreset);
        }
        Flag(s.FrameGen && facts.FsrDir != "", "--frame-generation", "--frame-generation-max", Num(s.FrameGenMax), "--fsr-folder", facts.FsrDir);
        Flag(s.TextureSkip != 1, "--skip-texture-levels", s.TextureSkip.ToString());
        Flag(s.LightMode == "mine", "--controller-color", s.LightColor);
        Flag(s.Vibration != 100, "--controller-vibration", Num(s.Vibration));
        Flag(s.Speaker != 50, "--controller-volume", Num(s.Speaker));
        Flag(s.Language != 1, "--console-language", s.Language.ToString());
        Flag(s.Audio != "TV", "--audio-output", s.Audio);
        Flag(s.Audio3d, "--audio-3d");
        Flag(!s.TrophyNotice, "--no-trophy-notifications");
        Flag(s.TrophyNotice && s.TrophySeconds != 6, "--trophy-duration", Num(s.TrophySeconds));
        Flag(s.AmdCpu, "--amd-cpu");
        // An old emulator does not start with Esc as a key.
        args.AddRange(Keymap(s, MouseLookOn(s, facts.PadConnected) && facts.MouseLookOption).Where(e => !e.EndsWith("=Escape")).SelectMany(e => new[] { "--keymap", e }));
        if (s.Logs) Flag(true, "--printf-direction", "File", "--printf-output-file", "_kyty_launcher.txt");
        else Flag(true, "--printf-direction", "Silent");
        args.AddRange(SplitArgs(s.Extra));
        var env = new Dictionary<string, string>
        {
            ["KYTY_PERF_LOG"] = s.Logs ? "1" : "0", ["KYTY_ASYNC_COMPUTE"] = "0", ["KYTY_GPU_PROFILE"] = "0", ["KYTY_READ_AHEAD"] = "1", ["KYTY_SHADER_THREADS"] = Num(s.ShaderThreads),
            ["KYTY_AUTO_PAUSE_WAIT_WORDS"] = Num(s.WaitWords), ["KYTY_AUTO_PAUSE_DRAW_WORDS"] = Num(s.DrawWords), ["KYTY_AUTO_PAUSE_SUM_WORDS"] = Num(s.SumWords),
        };
        if (!s.LeaveOutDraws) env["KYTY_AUTO_PAUSE_SKIP"] = "0";
        if (!s.SkipNonPausing) env["KYTY_ASYNC_SKIP_NONPAUSING"] = "0";
        return (args, env);
    }

    // ---- key names ----
    /// The emulator reads SDL key names. A non-Latin layout (Arabic, Japanese) falls back to the key's place. "" when the emulator does not know the key.
    public static string KeyName(PhysicalKey place, string? symbol, bool shift)
    {
        var code = place.ToString();
        if (code.StartsWith("NumPad"))
        {
            var rest = code[6..];
            if (rest.Length == 1 && char.IsDigit(rest[0])) return "Keypad " + rest;
            var sign = rest switch { "Enter" => "Enter", "Divide" => "/", "Multiply" => "*", "Subtract" => "-", "Add" => "+", "Decimal" => ".", "Equal" => "=", "Comma" => ",", _ => "" };
            return sign == "" ? "" : "Keypad " + sign;
        }
        if (code.StartsWith("Digit")) return code[5..];
        var named = place switch
        {
            PhysicalKey.Space or PhysicalKey.Backspace or PhysicalKey.Tab or PhysicalKey.Insert or PhysicalKey.Delete or PhysicalKey.Home or PhysicalKey.End or PhysicalKey.PageUp
                or PhysicalKey.PageDown or PhysicalKey.CapsLock or PhysicalKey.ScrollLock or PhysicalKey.Pause or PhysicalKey.PrintScreen or PhysicalKey.Escape => code,
            PhysicalKey.Enter => "Return", PhysicalKey.ArrowUp => "Up", PhysicalKey.ArrowDown => "Down", PhysicalKey.ArrowLeft => "Left", PhysicalKey.ArrowRight => "Right",
            PhysicalKey.ShiftLeft or PhysicalKey.ShiftRight => "Left Shift", PhysicalKey.ControlLeft or PhysicalKey.ControlRight => "Left Ctrl",
            PhysicalKey.AltLeft or PhysicalKey.AltRight => "Left Alt", PhysicalKey.NumLock => "Numlock", _ => "",
        };
        if (named != "") return named;
        if (Regex.IsMatch(code, @"^F\d{1,2}$")) return code;
        if (symbol is { Length: 1 } && char.IsAsciiLetter(symbol[0])) return symbol.ToUpperInvariant();
        if (code.Length == 1) return code;
        // Other Latin letters and marks by what they print: the emulator looks names up in the same layout.
        if (!shift && symbol is { Length: 1 } && (symbol[0] is > ' ' and <= '~' || (char.IsLetter(symbol[0]) && symbol[0] is >= '\u00aa' and <= '\u024f'))) return symbol;
        return place switch
        {
            PhysicalKey.Semicolon => ";", PhysicalKey.Quote => "'", PhysicalKey.Comma => ",", PhysicalKey.Period => ".", PhysicalKey.Slash => "/", PhysicalKey.Backslash => "\\",
            PhysicalKey.BracketLeft => "[", PhysicalKey.BracketRight => "]", PhysicalKey.Minus => "-", PhysicalKey.Equal => "=", PhysicalKey.Backquote => "`", _ => "",
        };
    }
    public static string MouseName(PointerUpdateKind kind) => kind switch
    {
        PointerUpdateKind.LeftButtonPressed => "Mouse:Left", PointerUpdateKind.MiddleButtonPressed => "Mouse:Middle", PointerUpdateKind.RightButtonPressed => "Mouse:Right",
        PointerUpdateKind.XButton1Pressed => "Mouse:X1", PointerUpdateKind.XButton2Pressed => "Mouse:X2", _ => "",
    };

    /// What a stored key or controller button is called on the screen.
    public static string Label(string input) => input switch
    {
        "Mouse:Left" => Tr("key.mouseLeft"), "Mouse:Right" => Tr("key.mouseRight"), "Mouse:Middle" => Tr("key.mouseMiddle"), "Mouse:X1" => Tr("key.mouseBack"), "Mouse:X2" => Tr("key.mouseForward"),
        "Return" => "Enter", "Space" => Tr("key.space"), "Left Shift" => "Shift", "Left Ctrl" => "Ctrl", "Left Alt" => "Alt",
        "Up" => Tr("key.up"), "Down" => Tr("key.down"), "Left" => Tr("key.left"), "Right" => Tr("key.right"),
        "South" => Tr("button.cross"), "East" => Tr("button.circle"), "West" => Tr("button.square"), "North" => Tr("button.triangle"), "LeftShoulder" => "L1", "RightShoulder" => "R1", "LeftTrigger" => "L2", "RightTrigger" => "R2",
        "Back" => Tr("button.create"), "Start" => Tr("button.options"), "LeftStick" => "L3", "RightStick" => "R3", "DpadUp" => Tr("button.up"), "DpadDown" => Tr("button.down"), "DpadLeft" => Tr("button.left"),
        "DpadRight" => Tr("button.right"), "Touchpad" => Tr("button.touchpad"), "Guide" => "PS", "RightPaddle1" => "R4", "LeftPaddle1" => "L4", "RightPaddle2" => "Right paddle 2", "LeftPaddle2" => "Left paddle 2", _ => input,
    };

    /// One key does one thing: the control that had it loses it. Returns the new table and that control's id or "".
    public static (Dictionary<string, string> Map, string Lost) Bind(Dictionary<string, string> map, string id, string input)
    {
        var lost = input == "" ? "" : map.FirstOrDefault(p => p.Key != id && p.Value == input).Key ?? "";
        var next = new Dictionary<string, string>(map) { [id] = input };
        if (lost != "") next[lost] = "";
        return (next, lost);
    }
}
