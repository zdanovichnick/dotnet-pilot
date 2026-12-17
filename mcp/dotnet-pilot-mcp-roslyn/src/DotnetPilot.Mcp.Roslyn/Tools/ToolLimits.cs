namespace DotnetPilot.Mcp.Roslyn.Tools;

public static class ToolLimits
{
    public const string MaxResultSizeKey = "anthropic/maxResultSizeChars";

    // Claude Code moves a text result over 50,000 characters to a file unless the tool raises the
    // limit in its tools/list _meta (hard ceiling 500,000). Solution-wide reports exceed 50,000 on
    // large solutions and are meant to be read whole, so they declare this value.
    public const double SolutionReportChars = 200_000;
}
