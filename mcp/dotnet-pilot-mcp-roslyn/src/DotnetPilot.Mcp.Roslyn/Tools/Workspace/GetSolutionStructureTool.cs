using System.ComponentModel;
using System.Text.Json;
using DotnetPilot.Mcp.Roslyn.Models;
using DotnetPilot.Mcp.Roslyn.Workspace;
using Microsoft.CodeAnalysis;
using ModelContextProtocol.Server;

namespace DotnetPilot.Mcp.Roslyn.Tools.Workspace;

[McpServerToolType]
public sealed class GetSolutionStructureTool
{
    [McpMeta(ToolLimits.MaxResultSizeKey, ToolLimits.SolutionReportChars)]
    [McpServerTool(Name = "get_solution_structure"), Description("Returns the full solution structure: projects, references, document counts, and detected frameworks.")]
    public static async Task<string> Execute(WorkspaceCache workspace, CancellationToken ct)
    {
        var solution = await workspace.GetSolutionAsync(ct);

        var projects = new List<Models.ProjectInfo>();
        foreach (var project in solution.Projects.OrderBy(p => p.Name))
        {
            var refs = project.ProjectReferences
                .Select(r => solution.GetProject(r.ProjectId)?.Name)
                .Where(n => n is not null)
                .Cast<string>()
                .ToList();

            var compilation = await project.GetCompilationAsync(ct);
            var outputKind = compilation?.Options.OutputKind switch
            {
                Microsoft.CodeAnalysis.OutputKind.ConsoleApplication => "exe",
                Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary => "library",
                Microsoft.CodeAnalysis.OutputKind.WindowsApplication => "winexe",
                _ => compilation?.Options.OutputKind.ToString()
            };

            projects.Add(new Models.ProjectInfo
            {
                Name = project.Name,
                Path = GetRelativePath(solution, project),
                OutputKind = outputKind,
                TargetFramework = DetectTargetFramework(project),
                DocumentCount = project.DocumentIds.Count,
                ProjectReferences = refs
            });
        }

        var result = new SolutionStructure
        {
            SolutionPath = solution.FilePath ?? "unknown",
            Projects = projects
        };

        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }

    private static string GetRelativePath(Solution solution, Project project)
    {
        if (solution.FilePath is null || project.FilePath is null)
            return project.FilePath ?? project.Name;

        var solutionDir = Path.GetDirectoryName(solution.FilePath)!;
        return Path.GetRelativePath(solutionDir, project.FilePath).Replace('\\', '/');
    }

    private static readonly System.Text.RegularExpressions.Regex RefPackTfm = new(
        @"(?:(?:Microsoft\.NETCore\.App\.Ref|NETStandard\.Library\.Ref)[\\/][^\\/]+[\\/]ref[\\/](?<tfm>net\d+\.\d+|netcoreapp\d+\.\d+|netstandard\d+\.\d+)|[\\/]build[\\/](?<tfm>netstandard\d+\.\d+)[\\/]ref)[\\/]",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // The language version cannot name the framework (C# 13 ships with net9.0 and net10.0), so read
    // it from the reference-assembly pack the project compiled against: ...\ref\net11.0\System.Runtime.dll.
    public static string? DetectTargetFramework(Project project)
    {
        foreach (var reference in project.MetadataReferences)
        {
            if (reference is PortableExecutableReference { FilePath: { } path } && TfmFromReferencePath(path) is { } tfm)
                return tfm;
        }
        return null;
    }

    public static string? TfmFromReferencePath(string path)
    {
        var match = RefPackTfm.Match(path);
        return match.Success ? match.Groups["tfm"].Value.ToLowerInvariant() : null;
    }
}
