using System.Text.Json;
using DotnetPilot.Mcp.Roslyn.Tools.SolutionLevel;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Host.Mef;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace DotnetPilot.Mcp.Roslyn.Tests;

public class DetectAntiPatternsToolTests
{
    private const string EfStubTemplate = """
        [assembly: System.Reflection.AssemblyVersion("{{VERSION}}")]

        namespace Microsoft.EntityFrameworkCore.Metadata.Builders
        {
            using System;
            using System.Collections.Generic;
            using System.Linq.Expressions;

            public class EntityTypeBuilder<TEntity>
            {
                public PropertyBuilder<TProperty> Property<TProperty>(Expression<Func<TEntity, TProperty>> e) => new();
                public PropertyBuilder<TProperty> PrimitiveCollection<TProperty>(Expression<Func<TEntity, TProperty>> e) => new();
                public OwnedNavigationBuilder<TEntity, TDependent> OwnsMany<TDependent>(
                    Expression<Func<TEntity, IEnumerable<TDependent>>> navigation) => new();
                public EntityTypeBuilder<TEntity> OwnsMany<TDependent>(
                    Expression<Func<TEntity, IEnumerable<TDependent>>> navigation,
                    Action<OwnedNavigationBuilder<TEntity, TDependent>> build) => this;
            }

            public class OwnedNavigationBuilder<TOwner, TDependent>
            {
                public OwnedNavigationBuilder<TOwner, TDependent> ToJson() => this;
                public OwnedNavigationBuilder<TOwner, TDependent> HasKey(Expression<Func<TDependent, object>> key) => this;
            }

            public class PropertyBuilder<TProperty>
            {
                public PropertyBuilder<TProperty> IsRequired() => this;
                public PropertyBuilder<TProperty> HasColumnName(string name) => this;
                public PropertyBuilder<TProperty> HasConversion<TProvider>() => this;
            }
        }
        """;

    private const string ConfigurationSource = """
        using System.Collections.Generic;
        using Microsoft.EntityFrameworkCore.Metadata.Builders;

        namespace App;

        public class Question
        {
            public int Id { get; set; }
            public int[] CompanyTypeIds { get; set; } = [];
            public List<string> Tags { get; set; } = [];
            public string[] Converted { get; set; } = [];
            public byte[] Blob { get; set; } = [];
            public string Text { get; set; } = "";
            public int[] AsPrimitive { get; set; } = [];
        }

        public class Post { public string Title { get; set; } = ""; }
        public class Comment { public string Text { get; set; } = ""; }
        public class Tag { public int Id { get; set; } public string Name { get; set; } = ""; }
        public class Note { public string Body { get; set; } = ""; }
        public class Link { public string Url { get; set; } = ""; }

        public class Blog
        {
            public List<Post> Posts { get; set; } = [];
            public List<Comment> Comments { get; set; } = [];
            public List<Tag> Tags { get; set; } = [];
            public List<Note> Notes { get; set; } = [];
            public List<Link> Links { get; set; } = [];
        }

        public class BlogConfiguration
        {
            public void Configure(EntityTypeBuilder<Blog> builder)
            {
                builder.OwnsMany(b => b.Posts, b => b.ToJson());
                builder.OwnsMany(b => b.Comments).ToJson();
                builder.OwnsMany(b => b.Tags, b => b.ToJson());
                builder.OwnsMany(b => b.Notes, b => { b.ToJson(); b.HasKey(n => n.Body); });
                builder.OwnsMany(b => b.Links);
            }
        }

        public class QuestionConfiguration
        {
            public void Configure(EntityTypeBuilder<Question> builder)
            {
                builder.Property(x => x.CompanyTypeIds).HasColumnName("CompanyTypeIds").IsRequired();
                builder.Property(x => x.Tags);
                builder.Property(x => x.Converted).HasColumnName("Converted").HasConversion<string>();
                builder.Property(x => x.Blob);
                builder.Property(x => x.Text);
                builder.Property(x => x.Id);
                builder.PrimitiveCollection(x => x.AsPrimitive);
            }
        }
        """;

    // The file name contains "test" on purpose: a path is not what makes code test code.
    private const string BlockingSource = """
        using System.Threading.Tasks;

        namespace App;

        public class Outcome
        {
            public int Result => 1;
            public void Wait() { }
        }

        public class Blocking
        {
            public int FromTask(Task<int> task) => task.Result;
            public int FromValueTask(ValueTask<int> task) => task.Result;
            public void Waits(Task task) => task.Wait();
            public int FromOutcome(Outcome outcome) => outcome.Result;
            public void OutcomeWaits(Outcome outcome) => outcome.Wait();
            public int Unresolved() => Missing.Load().Result;
            public async Task NoTokenAsync() => await Task.Yield();
        }
        """;

    private const string TestCodeSource = """
        using System.Threading.Tasks;

        namespace Checks;

        public class Fixture
        {
            public int Blocks(Task<int> task) => task.Result;
            public async Task NoTokenAsync() => await Task.Yield();
        }
        """;

    // Rooted outside the test's bin folder: the tool skips any path under /bin/ or /obj/.
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "dnp-antipatterns");

    private static Solution BuildSolution(string efVersion)
    {
        var workspace = new AdhocWorkspace(MefHostServices.DefaultHost);
        // The test host's own assemblies include xunit; a project that references it is a test project.
        var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => !Path.GetFileName(p).StartsWith("xunit.", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList();
        var xunitRefs = refs.Append(MetadataReference.CreateFromFile(typeof(FactAttribute).Assembly.Location)).ToList();

        var efId = ProjectId.CreateNewId();
        var appId = ProjectId.CreateNewId();
        var namedTestsId = ProjectId.CreateNewId();
        var xunitId = ProjectId.CreateNewId();
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        var efSource = EfStubTemplate.Replace("{{VERSION}}", efVersion);

        return workspace.AddSolution(SolutionInfo.Create(SolutionId.CreateNewId(), VersionStamp.Create(), Path.Combine(Root, "Test.sln")))
            .AddProject(ProjectInfo.Create(efId, VersionStamp.Create(), "Microsoft.EntityFrameworkCore", "Microsoft.EntityFrameworkCore",
                LanguageNames.CSharp, compilationOptions: options, metadataReferences: refs))
            .AddDocument(DocumentId.CreateNewId(efId), "Ef.cs", SourceText.From(efSource), filePath: Path.Combine(Root, "obj", "Ef.cs"))
            .AddProject(ProjectInfo.Create(appId, VersionStamp.Create(), "App", "App", LanguageNames.CSharp,
                compilationOptions: options, metadataReferences: refs))
            .AddProjectReference(appId, new ProjectReference(efId))
            .AddDocument(DocumentId.CreateNewId(appId), "QuestionConfiguration.cs", SourceText.From(ConfigurationSource),
                filePath: Path.Combine(Root, "App", "QuestionConfiguration.cs"))
            .AddDocument(DocumentId.CreateNewId(appId), "LatestOrders.cs", SourceText.From(BlockingSource),
                filePath: Path.Combine(Root, "App", "LatestOrders.cs"))
            .AddProject(ProjectInfo.Create(namedTestsId, VersionStamp.Create(), "App.Tests", "App.Tests", LanguageNames.CSharp,
                compilationOptions: options, metadataReferences: refs))
            .AddDocument(DocumentId.CreateNewId(namedTestsId), "ByName.cs", SourceText.From(TestCodeSource),
                filePath: Path.Combine(Root, "ByName", "ByName.cs"))
            .AddProject(ProjectInfo.Create(xunitId, VersionStamp.Create(), "Checks", "Checks", LanguageNames.CSharp,
                compilationOptions: options, metadataReferences: xunitRefs))
            .AddDocument(DocumentId.CreateNewId(xunitId), "ByReference.cs", SourceText.From(TestCodeSource),
                filePath: Path.Combine(Root, "ByReference", "ByReference.cs"));
    }

    private static async Task<List<string>> FlaggedLinesAsync(string pattern, string fileName, string source)
    {
        var json = await DetectAntiPatternsTool.AnalyzeAsync(BuildSolution("11.0.0.0"), "", CancellationToken.None);
        var lines = source.Split('\n');
        return JsonDocument.Parse(json).RootElement.GetProperty("issues").EnumerateArray()
            .Where(i => i.GetProperty("pattern").GetString() == pattern
                     && i.GetProperty("file").GetString()!.EndsWith(fileName, StringComparison.Ordinal))
            .Select(i => lines[i.GetProperty("line").GetInt32() - 1].Trim())
            .ToList();
    }

    private static async Task<List<string>> FlaggedAsync(string efVersion, string pattern)
    {
        var json = await DetectAntiPatternsTool.AnalyzeAsync(BuildSolution(efVersion), "", CancellationToken.None);
        return JsonDocument.Parse(json).RootElement.GetProperty("issues").EnumerateArray()
            .Where(i => i.GetProperty("pattern").GetString() == pattern)
            .Select(i => i.GetProperty("code").GetString()!)
            .ToList();
    }

    private static Task<List<string>> FlaggedMembersAsync(string efVersion) =>
        FlaggedAsync(efVersion, "ef_scalar_collection");

    [Theory]
    [InlineData("x.CompanyTypeIds")]
    [InlineData("x.Tags")]
    public async Task Analyze_CollectionConfiguredWithPropertyOnEfCore11_Flagged(string member)
    {
        var flagged = await FlaggedMembersAsync("11.0.0.0");

        Assert.Single(flagged, code => code.StartsWith($"Property({member})", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("x.Converted")]
    [InlineData("x.Blob")]
    [InlineData("x.Text")]
    [InlineData("x.Id")]
    [InlineData("x.AsPrimitive")]
    public async Task Analyze_ScalarConvertedOrPrimitiveCollectionMember_NotFlagged(string member)
    {
        var flagged = await FlaggedMembersAsync("11.0.0.0");

        Assert.DoesNotContain(flagged, code => code.Contains($"({member})", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Analyze_CollectionConfiguredWithPropertyOnEfCore10_NotFlagged()
    {
        var flagged = await FlaggedMembersAsync("10.0.0.0");

        Assert.Empty(flagged);
    }

    [Theory]
    [InlineData("b.Posts")]
    [InlineData("b.Comments")]
    public async Task Analyze_OwnedJsonCollectionWithoutKeyOnEfCore11_Flagged(string navigation)
    {
        var flagged = await FlaggedAsync("11.0.0.0", "ef_owned_json_collection_without_key");

        Assert.Single(flagged, code => code.StartsWith($"OwnsMany({navigation})", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("b.Tags")]
    [InlineData("b.Notes")]
    [InlineData("b.Links")]
    public async Task Analyze_OwnedCollectionWithKeyOrNotJson_NotFlagged(string navigation)
    {
        var flagged = await FlaggedAsync("11.0.0.0", "ef_owned_json_collection_without_key");

        Assert.DoesNotContain(flagged, code => code.StartsWith($"OwnsMany({navigation})", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Analyze_OwnedJsonCollectionWithoutKeyOnEfCore10_NotFlagged()
    {
        var flagged = await FlaggedAsync("10.0.0.0", "ef_owned_json_collection_without_key");

        Assert.Empty(flagged);
    }

    [Theory]
    [InlineData("FromTask")]
    [InlineData("FromValueTask")]
    [InlineData("Waits")]
    [InlineData("Unresolved")]
    public async Task Analyze_BlockingOnTaskOrUnresolvedType_FlaggedAsSyncOverAsync(string method)
    {
        var flagged = await FlaggedLinesAsync("sync_over_async", "LatestOrders.cs", BlockingSource);

        Assert.Single(flagged, line => line.Contains($" {method}(", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("FromOutcome")]
    [InlineData("OutcomeWaits")]
    public async Task Analyze_ResultOrWaitOnNonTaskType_NotFlagged(string method)
    {
        var flagged = await FlaggedLinesAsync("sync_over_async", "LatestOrders.cs", BlockingSource);

        Assert.DoesNotContain(flagged, line => line.Contains($" {method}(", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Analyze_ProductionFileWithTestInItsName_StillGetsCancellationTokenRule()
    {
        var flagged = await FlaggedLinesAsync("missing_cancellation_token", "LatestOrders.cs", BlockingSource);

        Assert.Single(flagged);
    }

    [Theory]
    [InlineData("ByName.cs")]
    [InlineData("ByReference.cs")]
    public async Task Analyze_TestProjectByNameOrFrameworkReference_SkipsTestOnlyRules(string file)
    {
        var blocking = await FlaggedLinesAsync("sync_over_async", file, TestCodeSource);
        var tokens = await FlaggedLinesAsync("missing_cancellation_token", file, TestCodeSource);

        Assert.Empty(blocking);
        Assert.Empty(tokens);
    }
}
