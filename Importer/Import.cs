// What a player runs: finds the game, reads its exe for the data layouts, writes the pack, and puts it where Reflux Player finds it
// (on this Mac, or copied to an Android phone by USB). Nothing is changed in the game's folder.
//   RefluxImporter [import] [--game <folder>] [--phone] [--out <folder>] [--no-copy] [--no-update-check]
using System.Diagnostics;
namespace Reflux;
static class Import
{
    const string Inner = "PUKEY_GODDESS_SHOT_TRICK";
    public const string PhoneApp = "com.refluxplayer.app";
    public static readonly string Version = typeof(Import).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static int Run(string[] args)
    {
        string? Opt(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        bool phone = args.Contains("--phone");
        Console.WriteLine($"Reflux Importer {Version}: makes the data pack for Reflux Player from your own copy of the game.\n");
        if (!args.Contains("--no-update-check")) Update.Check("Reflux Importer", Version);
        var game = Opt("--game") ?? Ask("Drag your game's folder here (or type its path), then press Enter: ");
        game = Root(game.Trim().Trim('"', '\'').Replace("\\ ", " "));
        if (game == null) { Console.WriteLine("That folder doesn't hold the game. Choose the folder it is installed in (the one with " + Inner + " inside)."); return 1; }
        var exe = Path.Combine(game, Inner, "Binaries/Win64", Inner + "-Win64-Shipping.exe");
        if (!File.Exists(exe)) { Console.WriteLine("The game's program is missing: " + exe); return 1; }
        if (!phone && !OperatingSystem.IsMacOS() && !args.Contains("--out")) phone = true; // on Windows the pack is for a phone

        if (phone && !Astc.Ok && !Ispc.Ok) { Console.WriteLine("Making a phone pack needs the picture encoder that comes with the importer (" + (OperatingSystem.IsWindows() ? "reflux_astc.dll" : "libreflux_astc.dylib") + ") next to RefluxImporter.dll. Unzip the whole download again."); return 1; }
        var tmp = Directory.CreateTempSubdirectory("reflux-"); var sw = Stopwatch.StartNew();
        try
        {
            Console.WriteLine("Reading the game's program for its data layouts ...");
            var usmap = Path.Combine(tmp.FullName, "game.usmap"); File.WriteAllBytes(usmap, new Mappings(File.ReadAllBytes(exe)).ToUsmap());
            var outDir = Opt("--out") ?? (phone ? Path.Combine(tmp.FullName, "Pack") : MacHome());
            var work = outDir + ".new"; if (Directory.Exists(work)) Directory.Delete(work, true);
            Console.WriteLine($"Making the pack for {(phone ? "a phone" : "this Mac")} ...");
            var p = Game.Open(game, usmap); int failures = 0;
            Pack.Build(p, Path.Combine(AppContext.BaseDirectory, "recipes.json"), work, phone ? Target.Phone : Target.Mac, new HashSet<string>(), s => { if (s.StartsWith("FAILED")) failures++; Console.WriteLine("  " + s); });
            if (failures > 0 || !File.Exists(Path.Combine(work, "manifest.json"))) { Console.WriteLine($"\n{failures} parts failed: the pack was not finished. Is the game complete and up to date?"); return 1; }
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.Move(work, outDir);
            Console.WriteLine($"\nPack made in {sw.Elapsed.TotalMinutes:F1} min: {outDir}");
            if (phone && !args.Contains("--no-copy")) return ToPhone(outDir) ? 0 : 1;
            if (!phone) Console.WriteLine("Start Reflux Player (or press Check again in it).");
            return 0;
        }
        finally { if (Opt("--out") != null || !phone) try { tmp.Delete(true); } catch { } }
    }

    /// <summary>Where Reflux Player on a Mac looks for its pack.</summary>
    public static string MacHome() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/Application Support/Reflux Player/Pack");

    static string Ask(string q) { Console.Write(q); return Console.ReadLine() ?? ""; }
    /// <summary>The game's install folder, from that folder, one above it, or any folder inside it.</summary>
    static string? Root(string f)
    {
        for (var d = new DirectoryInfo(f); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, Inner, "Content/Paks"))) return d.FullName;
        return Directory.Exists(f) ? Directory.GetDirectories(f).FirstOrDefault(s => Directory.Exists(Path.Combine(s, Inner, "Content/Paks"))) : null;
    }

    /// <summary>Copies the pack into Reflux Player's own folder on a phone connected by USB (with USB debugging on), using adb.</summary>
    static bool ToPhone(string pack)
    {
        var adb = Adb();
        if (adb == null) { Console.WriteLine($"\nTo copy it to your phone, install Android's platform tools (adb), turn on USB debugging, then run:\n  adb push \"{pack}/.\" /sdcard/Android/data/{PhoneApp}/files/Pack/"); return false; }
        Console.WriteLine("\nWaiting for the phone (connect it by USB, with USB debugging on, and allow this computer) ...");
        if (Exec(adb, "wait-for-device") != 0) return false;
        var dest = $"/sdcard/Android/data/{PhoneApp}/files/Pack";
        Exec(adb, $"shell rm -rf \"{dest}\"");
        // newer Android lets adb push files there but not make folders inside another app's folder: the shell makes them first
        var dirs = new[] { dest }.Concat(Directory.GetDirectories(pack, "*", SearchOption.AllDirectories).Select(d => dest + "/" + Path.GetRelativePath(pack, d).Replace('\\', '/'))).ToList();
        foreach (var chunk in dirs.Chunk(40)) if (Exec(adb, "shell mkdir -p " + string.Join(" ", chunk.Select(d => $"\"{d}\""))) != 0) { Console.WriteLine("Could not make the folders on the phone."); return false; }
        Console.WriteLine("Copying ..."); if (Exec(adb, $"push \"{pack}/.\" \"{dest}/\"") != 0) { Console.WriteLine("The copy failed."); return false; }
        // what adb writes belongs to its own user, which the app may not read: open it up (the folder is the app's own)
        if (Exec(adb, $"shell chmod -R a+rwX \"{dest}\"") != 0) { Console.WriteLine("Could not make the pack readable for the app."); return false; }
        Console.WriteLine("Done. Start Reflux Player on the phone."); return true;
    }
    static string? Adb()
    {
        var name = OperatingSystem.IsWindows() ? "adb.exe" : "adb";
        var dirs = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).ToList();
        foreach (var v in new[] { "ANDROID_HOME", "ANDROID_SDK_ROOT" }) if (Environment.GetEnvironmentVariable(v) is { } s) dirs.Add(Path.Combine(s, "platform-tools"));
        dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), OperatingSystem.IsMacOS() ? "Library/Android/sdk/platform-tools" : "AppData/Local/Android/Sdk/platform-tools"));
        dirs.Add(AppContext.BaseDirectory);
        return dirs.Select(d => Path.Combine(d, name)).FirstOrDefault(File.Exists);
    }
    static int Exec(string f, string a) { using var p = Process.Start(new ProcessStartInfo(f, a) { UseShellExecute = false })!; p.WaitForExit(); return p.ExitCode; }
}

/// <summary>Tells the player when the project page has a newer release (a link only; nothing is downloaded).</summary>
static class Update
{
    public static void Check(string what, string mine)
    {
        try
        {
            using var h = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            h.DefaultRequestHeaders.UserAgent.ParseAdd("RefluxImporter"); h.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            var j = Newtonsoft.Json.Linq.JObject.Parse(h.GetStringAsync("https://api.github.com/repos/Hector6729/reflux-player/releases/latest").Result);
            var tag = ((string?)j["tag_name"] ?? "").TrimStart('v');
            if (Version.TryParse(tag, out var t) && Version.TryParse(mine, out var m) && t > m) Console.WriteLine($"{what} {tag} is out (you have {mine}): {j["html_url"]}\n");
        }
        catch { } // offline or no release yet
    }
}
