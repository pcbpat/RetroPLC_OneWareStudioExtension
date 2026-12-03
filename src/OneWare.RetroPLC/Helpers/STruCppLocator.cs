using OneWare.Essentials.Services;

namespace OneWare.RetroPLC.Helpers;

internal static class STruCppLocator
{
    private static readonly string[] RequiredFiles =
    [
        "package.json",
        "package-lock.json",
        Path.Combine("node_modules", "strucpp", "package.json"),
        Path.Combine("node_modules", "strucpp", "dist", "browser-server.js"),
        Path.Combine("node_modules", "strucpp", "dist", "node", "index.js")
    ];

    public static string? Find(IPaths paths, ISettingsService settings, out string? problem)
    {
        var configured = settings.GetSettingValue<string>(RetroPLCModule.STruCppPathSetting);
        var automatic = string.IsNullOrWhiteSpace(configured);
        var directory = automatic ? Path.Combine(paths.NativeToolsDirectory, "STruCpp") : configured;
        problem = Validate(directory);
        if (problem is null)
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));

        if (!automatic)
            problem = $"Invalid configured STruCpp installation at '{directory}'. {problem} " +
                      "Correct or clear the installation directory in Settings → Languages → Structured Text.";
        else if (Directory.Exists(directory))
            problem = $"Incomplete STruCpp NativeTool installation at '{directory}'. {problem} " +
                      "Reinstall STruCpp through OneWare's Extension Manager.";
        else
            problem = $"STruCpp NativeTool directory '{directory}' is missing or inaccessible. " +
                      "Install STruCpp through OneWare's Extension Manager.";
        return null;
    }

    public static string? Validate(string? directory)
    {
        if (directory is null || !Path.IsPathFullyQualified(directory))
            return "The installation directory must be an absolute path.";

        foreach (var file in RequiredFiles)
        {
            // File.Exists returns false for invalid or inaccessible paths, as well as missing files.
            if (!File.Exists(Path.Combine(directory, file)))
                return $"Required file '{file}' is missing or inaccessible.";
        }

        return null;
    }
}
