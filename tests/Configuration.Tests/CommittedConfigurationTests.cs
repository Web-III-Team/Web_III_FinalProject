using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Configuration.Tests;

/// <summary>
/// M5-05 (#107): committed configuration never carries a secret. Real values come from user-secrets locally and from
/// AppHost parameters / Container App secrets in Azure (see docs/configuration.md).
/// </summary>
public sealed partial class CommittedConfigurationTests
{
    private static readonly string Root = FindRepoRoot();

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ClubEvents.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("ClubEvents.slnx not found above the test output folder.");
    }

    private static bool IsSourceFile(string path) =>
        !new[] { "bin", "obj", "node_modules", "dist" }
            .Any(skip => path.Contains($"{Path.DirectorySeparatorChar}{skip}{Path.DirectorySeparatorChar}"));

    /// <summary>
    /// Files under <c>src/</c> that Git would commit: tracked files plus new files that aren't ignored. Ignored local
    /// files (for example <c>appsettings.Development.Local.json</c> holding a developer's real secrets) are never
    /// scanned, because they never reach the repository. Fails loudly if Git can't be run, instead of silently
    /// falling back to scanning the disk.
    /// </summary>
    private static IReadOnlyList<string> RepositoryFiles()
    {
        var start = new ProcessStartInfo("git", "ls-files --cached --others --exclude-standard -z -- src")
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        try
        {
            using var git = Process.Start(start) ?? throw new InvalidOperationException("git did not start.");
            var output = git.StandardOutput.ReadToEnd();
            var error = git.StandardError.ReadToEnd();
            git.WaitForExit();
            if (git.ExitCode != 0)
                throw new InvalidOperationException($"`git ls-files` failed (exit {git.ExitCode}): {error.Trim()}");
            return output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => Path.GetFullPath(Path.Combine(Root, p)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            throw new InvalidOperationException(
                "Configuration tests need git on PATH to list committable files; they will not fall back to scanning the disk.", e);
        }
    }

    private static IEnumerable<string> SettingsFiles() =>
        RepositoryFiles().Where(f => Regex.IsMatch(Path.GetFileName(f), @"^appsettings.*\.json$", RegexOptions.IgnoreCase) && IsSourceFile(f));

    private static IEnumerable<string> EnvExamples() =>
        RepositoryFiles().Where(f => Path.GetFileName(f).Equals(".env.example", StringComparison.Ordinal) && IsSourceFile(f));

    /// <summary>Every leaf setting as (path, value), e.g. ("ConnectionStrings:ProfileDb", "").</summary>
    private static IEnumerable<(string Key, string? Value)> Leaves(JsonElement element, string prefix = "")
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
                foreach (var leaf in Leaves(property.Value, prefix.Length == 0 ? property.Name : $"{prefix}:{property.Name}"))
                    yield return leaf;
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var i = 0;
            foreach (var item in element.EnumerateArray())
                foreach (var leaf in Leaves(item, $"{prefix}:{i++}"))
                    yield return leaf;
        }
        else
        {
            yield return (prefix, element.ValueKind == JsonValueKind.String ? element.GetString() : element.GetRawText());
        }
    }

    private static IEnumerable<(string File, string Key, string? Value)> AllSettings() =>
        SettingsFiles().SelectMany(file =>
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return Leaves(doc.RootElement).Select(l => (Path.GetRelativePath(Root, file), l.Key, l.Value)).ToList();
        });

    // Setting names that hold credentials. Their committed value must be empty.
    [GeneratedRegex(@"(^ConnectionStrings:)|(Key$)|(Secret$)|(Password$)|(Token$)", RegexOptions.IgnoreCase)]
    private static partial Regex SecretName();

    // Values that look like real credentials wherever they appear.
    [GeneratedRegex(@"eyJhbGciOi[A-Za-z0-9_-]{10,}|sb_secret_[A-Za-z0-9_-]{8,}|sb_publishable_[A-Za-z0-9_-]{8,}|Password=(?!<)[^;""\s]{3,}|AccountKey=[A-Za-z0-9+/=]{10,}|-----BEGIN [A-Z ]*PRIVATE KEY-----|/subscriptions/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-", RegexOptions.IgnoreCase)]
    private static partial Regex CredentialValue();

    [Fact]
    public void SettingsFilesAreFound()
    {
        Assert.Contains(SettingsFiles(), f => f.EndsWith(Path.Combine("Profile.Api", "appsettings.json")));
        Assert.True(SettingsFiles().Count() >= 14, "Expected the appsettings files of all seven APIs.");
    }

    [Fact]
    public void SecretNamedSettings_AreEmptyInCommittedFiles()
    {
        var violations = AllSettings()
            .Where(s => SecretName().IsMatch(s.Key) && !string.IsNullOrEmpty(s.Value))
            .Select(s => $"{s.File}: {s.Key} has a committed value")
            .ToList();

        Assert.True(violations.Count == 0, string.Join("\n", violations));
    }

    [Fact]
    public void NoSettingValueLooksLikeACredential()
    {
        var violations = AllSettings()
            .Where(s => s.Value is not null && CredentialValue().IsMatch(s.Value))
            .Select(s => $"{s.File}: {s.Key} looks like a credential")
            .ToList();

        Assert.True(violations.Count == 0, string.Join("\n", violations));
    }

    [Fact]
    public void AuthAuthority_IsEmptyOrHttps()
    {
        var violations = AllSettings()
            .Where(s => s.Key.Equals("Auth:Authority", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(s.Value)
                        && !s.Value!.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            .Select(s => $"{s.File}: Auth:Authority must be HTTPS")
            .ToList();

        Assert.True(violations.Count == 0, string.Join("\n", violations));
    }

    [Fact]
    public void ProductionSettings_DoNotEnableInMemoryOrUnverifiedModes()
    {
        var violations = AllSettings()
            .Where(s => Path.GetFileName(s.File).Equals("appsettings.json", StringComparison.OrdinalIgnoreCase))
            .Where(s => (s.Key.EndsWith(":UseInMemory", StringComparison.OrdinalIgnoreCase)
                         || s.Key.EndsWith(":AllowUnverifiedAttendance", StringComparison.OrdinalIgnoreCase)
                         || s.Key.EndsWith(":UseSampleData", StringComparison.OrdinalIgnoreCase))
                        && string.Equals(s.Value, "true", StringComparison.OrdinalIgnoreCase))
            .Select(s => $"{s.File}: {s.Key} is true in base settings")
            .ToList();

        Assert.True(violations.Count == 0, string.Join("\n", violations));
    }

    [Fact]
    public void EnvExamples_ContainOnlyBrowserSafeNamesAndNoRealKeys()
    {
        var violations = new List<string>();
        foreach (var file in EnvExamples())
        {
            foreach (var line in File.ReadAllLines(file).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')))
            {
                var parts = line.Split('=', 2);
                var name = parts[0];
                var value = parts.Length > 1 ? parts[1] : "";
                if (Regex.IsMatch(name, "SERVICE_ROLE|SECRET|PASSWORD|PRIVATE", RegexOptions.IgnoreCase))
                    violations.Add($"{Path.GetRelativePath(Root, file)}: {name} must never be a browser setting");
                if (CredentialValue().IsMatch(value))
                    violations.Add($"{Path.GetRelativePath(Root, file)}: {name} looks like a real key");
            }
        }
        Assert.True(violations.Count == 0, string.Join("\n", violations));
    }

    [Fact]
    public void EveryApiProject_HasAUserSecretsId()
    {
        var missing = Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.Api.csproj", SearchOption.AllDirectories)
            .Where(IsSourceFile)
            .Where(p => !XDocument.Load(p).Descendants("UserSecretsId").Any(e => !string.IsNullOrWhiteSpace(e.Value)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(missing.Count == 0, "Missing UserSecretsId: " + string.Join(", ", missing));
    }

    [Theory]
    [InlineData(".env")]
    [InlineData(".env.*")]
    [InlineData("**/appsettings.Local.json")]
    [InlineData("**/appsettings.*.Local.json")]
    public void GitIgnore_CoversLocalSecretFiles(string pattern)
    {
        var lines = File.ReadAllLines(Path.Combine(Root, ".gitignore")).Select(l => l.Trim());
        Assert.Contains(pattern, lines);
    }

    [Fact]
    public void IgnoredLocalSettingsFile_WithASecret_IsNotScanned()
    {
        // Matches the .gitignore rule **/appsettings.*.Local.json, like a developer's real local secrets file.
        var probe = Path.Combine(Root, "src", "Profile.Api", $"appsettings.ConfigProbe{Guid.NewGuid():N}.Local.json");
        try
        {
            File.WriteAllText(probe, """{ "Supabase": { "ServiceRoleKey": "sb_secret_REALLOOKINGLOCALVALUE123" } }""");

            Assert.DoesNotContain(SettingsFiles(), f => f.Equals(probe, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(AllSettings(), s => s.Value?.Contains("sb_secret_REALLOOKING", StringComparison.Ordinal) == true);
        }
        finally
        {
            File.Delete(probe);
        }
    }

    [Fact]
    public void NewUnignoredSettingsFile_IsScannedBeforeItIsCommitted()
    {
        // Not ignored and not yet tracked: Git would commit it, so it must be checked.
        var probe = Path.Combine(Root, "src", "Profile.Api", $"appsettings.ConfigProbe{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(probe, """{ "Profile": { "UseInMemory": false } }""");

            Assert.Contains(SettingsFiles(), f => f.Equals(probe, StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            File.Delete(probe);
        }
    }

    [Fact]
    public void ConfigurationDoc_ListsEverySecretSetting()
    {
        var doc = File.ReadAllText(Path.Combine(Root, "docs", "configuration.md"));
        var secretKeys = AllSettings().Where(s => SecretName().IsMatch(s.Key)).Select(s => s.Key).Distinct();

        foreach (var key in secretKeys)
            Assert.True(doc.Contains($"`{key}`", StringComparison.Ordinal), $"docs/configuration.md doesn't document {key}");
    }
}
