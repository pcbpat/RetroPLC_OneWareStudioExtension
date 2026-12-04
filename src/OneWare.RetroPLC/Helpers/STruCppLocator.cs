using OneWare.Essentials.Services;

namespace OneWare.RetroPLC.Helpers;

internal static class STruCppLocator
{
    private static readonly string[] RequiredFiles =
    [
        "package.json",
        "package-lock.json",
        Path.Combine("node_modules", "strucpp", "package.json"),
        Path.Combine("node_modules", "strucpp", "dist", "node", "index.js")
    ];

    public static string? Find(IPaths paths, out string? problem)
    {
        var directory = Path.Combine(paths.NativeToolsDirectory, "STruCpp");
        problem = Validate(directory);
        return problem is null ? Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)) : null;
    }

    private static string? Validate(string directory)
    {
        if (!Path.IsPathFullyQualified(directory))
            return $"The STruCpp NativeTool path '{directory}' must be absolute.";

        foreach (var file in RequiredFiles)
        {
            // File.Exists returns false for invalid or inaccessible paths, as well as missing files.
            if (!File.Exists(Path.Combine(directory, file)))
                return $"STruCpp compiler file '{Path.Combine(directory, file)}' is missing or inaccessible.";
        }

        return null;
    }
}
