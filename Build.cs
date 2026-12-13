#!/usr/bin/env dotnet
#:package Baun@0.15.0

using System.Text.Json;

[Entry(nameof(CI))]
partial class Pipeline
{
    [Parameter("Tag to release, such as 2.0.2")]
    string? Tag = GitHubActions.Tag;

    // On Windows, npm is a batch file, which only finds its own files when cmd runs it
    static ToolResult Npm(params string[] arguments) => OperatingSystem.IsWindows()
        ? Tool.Run("cmd", s => s.WithArguments(["/c", "npm", .. arguments]).WithLogger(new NpmLogger()))
        : Tool.Run("npm", s => s.WithArguments(arguments).WithLogger(new NpmLogger()));

    static readonly string[] PluginFiles = ["main.js", "manifest.json", "styles.css"];

    Step Install => _ => _
        .OnlyWhen(() => IsCIBuild || !(RootDirectory / "node_modules").DirectoryExists)
        .Executes(() =>
        {
            Npm("ci");
        });

    Step Lint => _ => _
        .DependsOn(Install)
        .Executes(() =>
        {
            Npm("run", "lint");
        });

    Step Build => _ => _
        .DependsOn(Install)
        .Executes(() =>
        {
            Npm("run", "build");
        });

    Step Copy => _ => _
        .DependsOn(Build)
        .Executes(() =>
        {
            AbsolutePath pluginDirectory = RootDirectory / "test-vault" / ".obsidian" / "plugins" / "obsidian-pretty-bibtex";

            foreach (string file in PluginFiles)
            {
                (RootDirectory / file).CopyTo(pluginDirectory / file, overwrite: true);
            }

            Log.Information("Copied {Files} to {Directory}", PluginFiles, pluginDirectory);
        });

    Step CI => _ => _
        .DependsOn(Lint, Build);

    Step Release => _ => _
        .DependsOn(CI)
        .Requires(() => Tag)
        .Executes(() =>
        {
            // Obsidian downloads the release whose tag matches the version in manifest.json
            using var manifest = JsonDocument.Parse((RootDirectory / "manifest.json").ReadAllText());
            string? manifestVersion = manifest.RootElement.GetProperty("version").GetString();
            Assert.True(manifestVersion == Tag, $"Tag {Tag} doesn't match version {manifestVersion} in manifest.json");

            string notes = Changelog.Read().GetReleaseNotes(Tag!);

            var release = new GitHubRelease { Tag = Tag!, Notes = notes }
                .AddAssets(PluginFiles.Select(file => RootDirectory / file));

            GitHubReleases.CreateOrUpdate(release);
            Log.Information("Released {Url}", release.Url);
        });
}

// npm writes notices, such as the script it runs, to standard error, which baun logs as warnings
class NpmLogger : ToolLogger
{
    protected override LogLevel GetLevel(ToolOutputLine line) =>
        line.Text.StartsWith("npm notice") ? LogLevel.Debug : base.GetLevel(line);
}
