using DotnetPilot.Mcp.Roslyn.Tools.FileLevel;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Host.Mef;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace DotnetPilot.Mcp.Roslyn.Tests;

public class ClassOutlineTests
{
    private const string FilePath = "Shop/OrderService.cs";

    private const string Source = """
        namespace Shop;

        public interface IClock { DateTime Now { get; } }

        public partial class OrderService(IClock clock) : IDisposable
        {
            public const int MaxItems = 10;
            private readonly List<string> _items = new();
            public event EventHandler? Changed;
            public string? Customer { get; set; }
            public static OrderService Create(IClock clock) => new(clock);

            public async Task<int> PlaceAsync(string customer, CancellationToken ct)
            {
                await Task.Delay(1, ct);
                _items.Add(customer);
                Changed?.Invoke(this, EventArgs.Empty);
                return _items.Count;
            }

            protected virtual void OnPlaced() { }
            public void Dispose() { }

            public sealed record Line(string Sku, int Quantity);
        }

        public partial class OrderService
        {
            internal DateTime PlacedAt() => clock.Now;
        }
        """;

    private static Solution BuildSolution(string source = Source)
    {
        var workspace = new AdhocWorkspace(MefHostServices.DefaultHost);
        var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList();
        var projectId = ProjectId.CreateNewId();
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);
        var parse = new CSharpParseOptions(LanguageVersion.Latest);

        return workspace.AddSolution(SolutionInfo.Create(SolutionId.CreateNewId(), VersionStamp.Create(), Path.GetFullPath("outline-sln/Test.sln")))
            .AddProject(ProjectInfo.Create(projectId, VersionStamp.Create(), "Shop", "Shop", LanguageNames.CSharp,
                compilationOptions: options, parseOptions: parse, metadataReferences: refs))
            .AddDocument(DocumentId.CreateNewId(projectId), "OrderService.cs", SourceText.From("global using System;\nglobal using System.Collections.Generic;\nglobal using System.Threading;\nglobal using System.Threading.Tasks;\n" + source),
                filePath: Path.GetFullPath("outline-sln/Shop/OrderService.cs"));
    }

    private static Task<string> OutlineAsync(string className = "") =>
        GetClassOutlineTool.OutlineAsync(BuildSolution(), FilePath, className, CancellationToken.None);

    private static string[] Lines(string outline) => outline.Split('\n', StringSplitOptions.RemoveEmptyEntries);

    [Theory]
    [InlineData("  L11 public const int MaxItems")]
    [InlineData("  L12 private readonly List<string> _items")]
    [InlineData("  L13 public event EventHandler? Changed")]
    [InlineData("  L14 public string? Customer { get; set; }")]
    [InlineData("  L15 public static OrderService Create(IClock clock)")]
    [InlineData("  L17 public Task<int> PlaceAsync(string customer, CancellationToken ct)")]
    [InlineData("  L25 protected virtual void OnPlaced()")]
    [InlineData("  L9 public OrderService(IClock clock)")]
    [InlineData("  L28 public sealed record Line")]
    [InlineData("  L33 internal DateTime PlacedAt()")]
    [InlineData("  L7 DateTime Now { get; }")]
    public async Task OutlineAsync_Member_IsOneLineWithLineModifiersAndSignature(string expected)
    {
        var outline = await OutlineAsync();

        Assert.Contains(expected, Lines(outline));
    }

    [Theory]
    [InlineData("L9 public partial class OrderService : IDisposable")]
    [InlineData("L7 public interface IClock")]
    [InlineData("L28 public sealed record Line")]
    public async Task OutlineAsync_Type_HeaderShowsModifiersKindAndBaseList(string expected)
    {
        var outline = await OutlineAsync();

        Assert.Contains(expected, Lines(outline));
    }

    [Fact]
    public async Task OutlineAsync_PartialTypeDeclaredTwiceInFile_ListedOnce()
    {
        var outline = await OutlineAsync();

        Assert.Single(Lines(outline), l => l.EndsWith("class OrderService : IDisposable"));
    }

    [Fact]
    public async Task OutlineAsync_AnyFile_StartsWithFilePath()
    {
        var outline = await OutlineAsync();

        Assert.Equal($"// {FilePath}", Lines(outline)[0]);
    }

    [Fact]
    public async Task OutlineAsync_AnyFile_IsShorterThanSource()
    {
        var outline = await OutlineAsync();

        Assert.True(outline.Length < Source.Length, $"outline {outline.Length} chars, source {Source.Length}:\n{outline}");
    }

    [Fact]
    public async Task OutlineAsync_ClassFilter_ReturnsOnlyThatType()
    {
        var outline = await OutlineAsync("IClock");

        Assert.Equal(["// Shop/OrderService.cs", "L7 public interface IClock", "  L7 DateTime Now { get; }"], Lines(outline));
    }

    [Fact]
    public async Task OutlineAsync_UnionHeader_ListsItsCases()
    {
        var solution = BuildSolution("""
            public record Cat;
            public record Dog;
            public union Pet(
                Cat,
                Dog);
            """);

        var outline = await GetClassOutlineTool.OutlineAsync(solution, FilePath, "Pet", CancellationToken.None);

        Assert.Contains("L7 public union Pet(Cat, Dog)", Lines(outline));
    }

    [Fact]
    public async Task OutlineAsync_ClassNotFound_ReturnsError()
    {
        var outline = await OutlineAsync("Missing");

        Assert.Equal($"Class 'Missing' not found in {FilePath}", outline);
    }

    [Fact]
    public async Task OutlineAsync_FileNotFound_ReturnsError()
    {
        var outline = await GetClassOutlineTool.OutlineAsync(BuildSolution(), "Shop/Nope.cs", "", CancellationToken.None);

        Assert.Equal("File not found: Shop/Nope.cs", outline);
    }
}
