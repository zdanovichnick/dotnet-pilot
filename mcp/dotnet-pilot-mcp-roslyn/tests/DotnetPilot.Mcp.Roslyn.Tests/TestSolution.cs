using System.Diagnostics;

namespace DotnetPilot.Mcp.Roslyn.Tests;

/// <summary>
/// The solution the integration tests load: <c>DNP_TEST_SOLUTION</c> when set, otherwise the
/// repository's <c>samples/SmokeSolution</c>. Null only when neither exists (a checkout of the
/// server without the plugin repository around it), and then those tests return early.
/// </summary>
internal static class TestSolution
{
    private const string EnvVar = "DNP_TEST_SOLUTION";
    private static readonly Lazy<string?> Resolved = new(Resolve);

    public static string? Path => Resolved.Value;

    private static string? Resolve()
    {
        var fromEnv = Environment.GetEnvironmentVariable(EnvVar);
        if (!string.IsNullOrEmpty(fromEnv))
        {
            if (!File.Exists(fromEnv))
                throw new FileNotFoundException($"{EnvVar} points to a file that does not exist.", fromEnv);
            return fromEnv;
        }

        var sample = FindBundledSample();
        if (sample is null) return null;

        var sampleDir = System.IO.Path.GetDirectoryName(sample)!;
        if (!Directory.EnumerateFiles(sampleDir, "project.assets.json", SearchOption.AllDirectories).Any())
            Restore(sample);
        return sample;
    }

    private static string? FindBundledSample()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = System.IO.Path.Combine(dir.FullName, "samples", "SmokeSolution", "SmokeSolution.slnx");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static void Restore(string solution)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = System.IO.Path.GetDirectoryName(solution)!,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add("restore");
        psi.ArgumentList.Add(solution);

        // MSBuildLocator exports the SDK it registered for this process. A child `dotnet` that
        // inherits those variables runs its own SDK against another SDK's targets.
        foreach (var name in psi.Environment.Keys
                     .Where(k => k.StartsWith("MSBuild", StringComparison.OrdinalIgnoreCase)
                              || k.StartsWith("MSBUILD_", StringComparison.OrdinalIgnoreCase)
                              || k.StartsWith("DOTNET_MSBUILD_SDK_RESOLVER", StringComparison.OrdinalIgnoreCase))
                     .ToList())
            psi.Environment.Remove(name);

        using var process = Process.Start(psi)!;
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                $"dotnet restore {solution} failed. Restore it by hand, or set {EnvVar}.\n{stderr}");
    }
}
