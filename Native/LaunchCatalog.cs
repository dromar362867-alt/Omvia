using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Windows.Management.Deployment;

// Fixed allowlist: callers supply only a key, never a path, URI or argument. Nothing here starts a process.
internal static class LaunchCatalog
{
    private const string PaintFamily = "Microsoft.Paint_8wekyb3d8bbwe";
    private const string WhatsAppFamily = "5319275A.WhatsAppDesktop_cv1g1gvanyjgm";

    private static readonly (string Key, string English, string Arabic)[] Entries =
    {
        ("notepad", "Notepad", "المفكرة"),
        ("calculator", "Calculator", "الحاسبة"),
        ("whatsapp", "WhatsApp", "واتساب"),
        ("paint", "Paint", "الرسام"),
        ("chrome", "Google Chrome", "جوجل كروم"),
        ("edge", "Microsoft Edge", "مايكروسوفت إيدج"),
        ("firefox", "Firefox", "فايرفوكس"),
        ("apps", "All installed apps", "كل التطبيقات المثبتة"),
        ("desktop", "Show desktop · minimize all windows", "إظهار سطح المكتب · تصغير كل النوافذ"),
    };

    public static bool Known(string key) => Entries.Any(e => e.Key == key);

    public static string Label(string key)
    {
        if (!Known(key)) throw new ArgumentException("Unknown launch key.", nameof(key));
        var entry = Entries.First(e => e.Key == key);
        return Prefs.T(entry.English, entry.Arabic);
    }

    public static bool Matches(string key, string query) =>
        Entries.Any(e => e.Key == key && new[] { e.Key, e.English, e.Arabic }
            .Any(s => s.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)));

    public static string[] Search(string query)
    {
        return Entries
            .Where(e => e.Key is not ("apps" or "desktop"))
            .Where(e => Matches(e.Key, query))
            .Where(e => Target(e.Key) != "")
            .Select(e => e.Key)
            .ToArray();
    }

    // Local display only. Never resolve a launch target from a shell display name.
    public static string[] WindowsNames()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true)!)!;
        var names = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (dynamic item in shell.NameSpace("shell:AppsFolder").Items())
        {
            string? name = item.Name;
            if (name is { Length: > 0 and <= 100 } && !name.Any(c => char.IsControl(c) ||
                char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format))
                names.Add(name);
        }
        return names.Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    public static ProcessStartInfo Resolve(string key)
    {
        if (!Known(key)) throw new ArgumentException("Unknown launch key.", nameof(key));
        if (key == "desktop") throw new InvalidOperationException("Show desktop is handled separately.");
        var target = Target(key);
        if (target == "") throw new FileNotFoundException("The app is not installed: " + key);
        return new ProcessStartInfo(target) { UseShellExecute = target.StartsWith("shell:AppsFolder", StringComparison.Ordinal) };
    }

    // Empty when the app is not installed.
    private static string Target(string key) => key switch
    {
        "notepad" => Existing(Environment.SpecialFolder.System, "notepad.exe"),
        "calculator" => Existing(Environment.SpecialFolder.System, "calc.exe"),
        "paint" => Installed(PaintFamily) ? @"shell:AppsFolder\" + PaintFamily + "!App" : Existing(Environment.SpecialFolder.System, "mspaint.exe"),
        "chrome" => ProgramFile(@"Google\Chrome\Application\chrome.exe"),
        "edge" => ProgramFile(@"Microsoft\Edge\Application\msedge.exe"),
        "firefox" => ProgramFile(@"Mozilla Firefox\firefox.exe"),
        "whatsapp" => Installed(WhatsAppFamily) ? @"shell:AppsFolder\" + WhatsAppFamily + "!App" : "",
        "apps" => "shell:AppsFolder",
        _ => "",
    };

    private static string ProgramFile(string relative)
    {
        var path = Existing(Environment.SpecialFolder.ProgramFiles, relative);
        return path != "" ? path : Existing(Environment.SpecialFolder.ProgramFilesX86, relative);
    }

    private static string Existing(Environment.SpecialFolder folder, string relative)
    {
        // GetFolderPath returns "" on failure, which would otherwise leave a relative path.
        var path = Path.Combine(Environment.GetFolderPath(folder), relative);
        return Path.IsPathFullyQualified(path) && File.Exists(path) ? path : "";
    }

    private static bool Installed(string family)
    {
        try
        {
            // Empty SID means the current user, which needs no elevation.
            return new PackageManager().FindPackagesForUser("", family).Any();
        }
        catch (Exception)
        {
            return false;
        }
    }
}
