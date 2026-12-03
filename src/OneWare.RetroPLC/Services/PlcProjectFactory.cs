using OneWare.Essentials.Services;
using OneWare.RetroPLC.Models;
using OneWare.RetroPLC.Templates;

namespace OneWare.RetroPLC.Services;

public sealed class PlcProjectFactory(PlcProjectManager manager, IProjectExplorerService explorer)
{
    public async Task<PlcProjectCreationResult> CreateAsync(string name, string location, bool createFolder,
        string template, string target)
    {
        name = name.Trim();
        if (name.Length == 0 || name is "." or ".." || name.EndsWith('.') ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.Any(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c)))
            throw new PlcProjectCreationException($"'{name}' is not a valid PLC project name.");

        if (!Path.IsPathFullyQualified(location) || !Directory.Exists(location))
            throw new PlcProjectCreationException($"Select an existing absolute directory. '{location}' is not valid.");
        if (template != PlcProjectTemplates.Starter)
            throw new PlcProjectCreationException($"Unsupported PLC project template '{template}'.");
        if (target != PlcProjectRoot.TargetArduinoOpta)
            throw new PlcProjectCreationException($"Unsupported PLC hardware target '{target}'.");

        var destination = Path.GetFullPath(location);
        var folder = createFolder ? Path.Combine(destination, name) : destination;
        if (createFolder) CheckDirectory(folder);
        if (Directory.Exists(folder) && Directory.EnumerateFiles(folder).Any(file =>
                Path.GetExtension(file).Equals(PlcProjectRoot.ProjectFileExtension, StringComparison.OrdinalIgnoreCase)))
            throw new PlcProjectCreationException($"A PLC project already exists in '{folder}'.");

        var projectFile = Path.Combine(folder, name + PlcProjectRoot.ProjectFileExtension);
        CheckNewFile(projectFile);
        var sources = Path.Combine(folder, PlcProjectRoot.SourceFolder);
        CheckDirectory(sources);
        foreach (var directory in PlcProjectTemplates.Directories)
        {
            var path = sources;
            foreach (var component in directory.Split('/'))
            {
                path = Path.Combine(path, component);
                CheckDirectory(path);
            }
        }
        foreach (var relativePath in PlcProjectTemplates.Sources.Keys)
            CheckNewFile(Path.Combine(sources, relativePath));

        var root = new PlcProjectRoot(projectFile)
        {
            Target = target,
            Transport = PlcProjectRoot.SerialTransport,
            BaudRate = PlcProjectRoot.DefaultBaudRate,
            UdpPort = PlcProjectRoot.DefaultUdpPort,
            TimeoutMilliseconds = PlcProjectRoot.DefaultTimeoutMilliseconds
        };
        Directory.CreateDirectory(folder);
        // Reserve the metadata filename before creating sources. Native SaveAsync writes to this file.
        using (File.Open(projectFile, FileMode.CreateNew, FileAccess.Write)) { }
        var createdSources = new List<string>();
        try
        {
            foreach (var directory in PlcProjectTemplates.Directories)
                Directory.CreateDirectory(Path.Combine(sources, directory));
            foreach (var (relativePath, content) in PlcProjectTemplates.Sources)
            {
                var path = Path.Combine(sources, relativePath);
                await using var stream = File.Open(path, FileMode.CreateNew, FileAccess.Write);
                createdSources.Add(path);
                await using var writer = new StreamWriter(stream);
                await writer.WriteLineAsync(content);
            }

            root.Properties.AddToStringArray("include", "*");
            root.Properties.AddToStringArray("exclude", "Build", "Build/*", ".git", ".git/*");
            if (!await manager.SaveProjectAsync(root))
                throw new PlcProjectCreationException($"Could not save '{projectFile}'.");
            await root.InitializeAsync();
        }
        catch
        {
            foreach (var path in createdSources.Append(projectFile))
            {
                try { File.Delete(path); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            throw;
        }

        explorer.AddProject(root);
        explorer.ActiveProject = root;
        root.IsExpanded = true;
        return new PlcProjectCreationResult(root, Path.Combine(sources, PlcProjectTemplates.MainSource));
    }

    private static void CheckDirectory(string path)
    {
        var entry = new DirectoryInfo(path);
        if (entry.LinkTarget is not null || File.Exists(path))
            throw new PlcProjectCreationException($"'{path}' must be an ordinary directory.");
    }

    private static void CheckNewFile(string path)
    {
        var entry = new FileInfo(path);
        if (entry.Exists || Directory.Exists(path) || entry.LinkTarget is not null)
            throw new PlcProjectCreationException($"'{path}' already exists.");
    }
}

public sealed record PlcProjectCreationResult(PlcProjectRoot Root, string MainSourceFile);
public sealed class PlcProjectCreationException(string message) : Exception(message);
