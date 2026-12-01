using DotnetPilot.Mcp.Roslyn.Tools.Workspace;
using Xunit;

namespace DotnetPilot.Mcp.Roslyn.Tests;

public class TargetFrameworkDetectionTests
{
    [Theory]
    [InlineData(@"C:\Program Files\dotnet\packs\Microsoft.NETCore.App.Ref\11.0.0\ref\net11.0\System.Runtime.dll", "net11.0")]
    [InlineData("/usr/share/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.8/ref/net10.0/System.Runtime.dll", "net10.0")]
    [InlineData(@"C:\Users\u\.nuget\packages\netstandard.library.ref\2.1.0\ref\netstandard2.1\netstandard.dll", "netstandard2.1")]
    [InlineData(@"C:\Users\u\.nuget\packages\netstandard.library\2.0.3\build\netstandard2.0\ref\netstandard.dll", "netstandard2.0")]
    public void TfmFromReferencePath_FrameworkPack_ReturnsTheFramework(string path, string expected) =>
        Assert.Equal(expected, GetSolutionStructureTool.TfmFromReferencePath(path));

    [Theory]
    [InlineData(@"C:\Users\u\.nuget\packages\some.lib\1.0.0\ref\net8.0\Some.Lib.dll")]
    [InlineData(@"C:\Users\u\.nuget\packages\some.lib\1.0.0\lib\net11.0\Some.Lib.dll")]
    [InlineData(@"C:\src\app\obj\Debug\net11.0\app.dll")]
    public void TfmFromReferencePath_NotAFrameworkPack_ReturnsNull(string path) =>
        Assert.Null(GetSolutionStructureTool.TfmFromReferencePath(path));
}
