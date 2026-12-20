using System.Diagnostics;
using System.Text.Json;

const string Usage = """
    walter download <facebook-url> [more urls...]
    walter history

    Files are stored under ./WalterData. Set WALTER_HOME to change this.
    """;
if (args is [] or ["help" or "-h" or "--help"])
{
    Console.WriteLine(Usage);
    return 0;
}
if (args is not (["history"] or ["download", _, ..]))
{
    Console.Error.WriteLine(Usage);
    return 2;
}

var home = Path.GetFullPath(Environment.GetEnvironmentVariable("WALTER_HOME") ?? "WalterData");
var database = Path.Combine(home, "downloads.json");
var media = Path.Combine(home, "videos");
try
{
    Directory.CreateDirectory(media);
    using var gate = File.Open(Path.Combine(home, ".lock"), FileMode.OpenOrCreate,
        FileAccess.ReadWrite, FileShare.None);
    List<Entry> entries = File.Exists(database)
        ? JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(database))
            ?? throw new JsonException("Invalid downloads database.")
        : [];
    if (args[0] == "history")
    {
        if (entries.Count == 0) Console.WriteLine("No downloads yet.");
        foreach (var item in entries.AsEnumerable().Reverse())
            Console.WriteLine($"{item.Utc:u}  {item.Url}  {item.File}");
        return 0;
    }

    int status = 0;
    foreach (var url in args.Skip(1))
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != "https" || uri.UserInfo.Length != 0 || !uri.IsDefaultPort ||
            !(uri.IdnHost is "facebook.com" or "fb.watch" or "fb.com" ||
              uri.IdnHost.EndsWith(".facebook.com", StringComparison.OrdinalIgnoreCase)))
        {
            Console.Error.WriteLine("Expected an HTTPS Facebook or fb.watch link.");
            status = 1;
            continue;
        }
        var previous = entries.LastOrDefault(e => e.Url == url && File.Exists(e.File));
        if (previous != null)
        {
            Console.WriteLine($"Already downloaded: {previous.File}");
            continue;
        }
        var file = await Download(url, media);
        if (file == null)
        {
            Console.Error.WriteLine("Download failed. Check video availability and yt-dlp version.");
            status = 1;
            continue;
        }
        entries.Add(new(url, file, DateTimeOffset.UtcNow));
        File.WriteAllText(database + ".tmp", JsonSerializer.Serialize(entries,
            new JsonSerializerOptions { WriteIndented = true }));
        File.Move(database + ".tmp", database, true);
        Console.WriteLine($"Saved: {file}");
    }
    return status;
}
catch (System.ComponentModel.Win32Exception ex)
{
    Console.Error.WriteLine($"Cannot launch yt-dlp. Install it on PATH. {ex.Message}");
    return 1;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
{
    Console.Error.WriteLine($"Storage error: {ex.Message}");
    return 1;
}

static async Task<string?> Download(string url, string media)
{
    var local = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "yt-dlp.exe" : "yt-dlp");
    var start = new ProcessStartInfo(File.Exists(local) ? local : "yt-dlp")
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        StandardOutputEncoding = System.Text.Encoding.UTF8,
        ArgumentList = {
            "--ignore-config", "--no-playlist", "--no-overwrites", "--encoding", "utf-8",
            "--print", "after_move:filepath", "--progress", "--newline",
            "-P", media, "-o", "facebook-%(id)s.%(ext)s", "--", url
        }
    };
    using var process = Process.Start(start)!;
    string? path = null;
    while (await process.StandardOutput.ReadLineAsync() is string line)
    {
        if (Path.IsPathFullyQualified(line) && File.Exists(line)) path = line;
        else Console.WriteLine(line);
    }
    await process.WaitForExitAsync();
    return process.ExitCode == 0 ? path : null;
}

record Entry(string Url, string File, DateTimeOffset Utc);
