using System.Reflection;
using DotnetPilot.Mcp.Roslyn.Tools;
using ModelContextProtocol.Server;
using Xunit;

namespace DotnetPilot.Mcp.Roslyn.Tests;

public class ToolMetaTests
{
    private static readonly string[] SolutionReportTools =
    [
        "check_architecture_violations", "find_di_registrations", "find_di_consumers", "check_di_completeness",
        "get_ef_models", "detect_antipatterns", "find_callers", "find_dead_code", "find_implementations",
        "find_references", "get_solution_structure"
    ];

    private static Dictionary<string, MethodInfo> ToolMethods() =>
        typeof(ToolLimits).Assembly.GetTypes()
            .Where(t => t.GetCustomAttribute<McpServerToolTypeAttribute>() is not null)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Select(m => (Method: m, Attr: m.GetCustomAttribute<McpServerToolAttribute>()))
            .Where(x => x.Attr?.Name is not null)
            .ToDictionary(x => x.Attr!.Name!, x => x.Method);

    [Theory]
    [MemberData(nameof(ReportToolNames))]
    public void ToolsList_SolutionReportTool_DeclaresRaisedResultSize(string name)
    {
        var tool = McpServerTool.Create(ToolMethods()[name]);

        var meta = tool.ProtocolTool.Meta;
        Assert.NotNull(meta);
        Assert.Equal(ToolLimits.SolutionReportChars, meta![ToolLimits.MaxResultSizeKey]!.GetValue<double>());
    }

    [Fact]
    public void ToolsList_SolutionReportChars_StaysUnderClaudeCodeCeiling()
    {
        Assert.InRange(ToolLimits.SolutionReportChars, 50_001, 500_000);
    }

    [Fact]
    public void ToolsList_FileLevelTool_KeepsDefaultResultSize()
    {
        var tool = McpServerTool.Create(ToolMethods()["get_class_outline"]);

        Assert.False(tool.ProtocolTool.Meta?.ContainsKey(ToolLimits.MaxResultSizeKey) ?? false);
    }

    public static TheoryData<string> ReportToolNames() => [.. SolutionReportTools];
}
