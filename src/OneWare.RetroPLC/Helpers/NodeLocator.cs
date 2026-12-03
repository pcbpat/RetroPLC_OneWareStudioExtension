using OneWare.Essentials.Services;

namespace OneWare.RetroPLC.Helpers;

internal static class NodeLocator
{
    public static string? Find(IPaths paths)
    {
        var root = Path.Combine(paths.NativeToolsDirectory, "NodeJS");
        var executableName = OperatingSystem.IsWindows() ? "node.exe" : "node";

        if (!Directory.Exists(root))
            return null;

        try
        {
            // A single installed distribution is expected. Enumeration order is unspecified.
            var executable = Directory.EnumerateFiles(root, executableName, SearchOption.AllDirectories)
                .FirstOrDefault();
            return executable is null ? null : Path.GetFullPath(executable);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
