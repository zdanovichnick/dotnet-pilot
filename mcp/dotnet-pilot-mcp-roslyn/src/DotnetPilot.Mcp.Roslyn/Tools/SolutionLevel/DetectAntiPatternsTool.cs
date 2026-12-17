using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotnetPilot.Mcp.Roslyn.Workspace;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using ModelContextProtocol.Server;

namespace DotnetPilot.Mcp.Roslyn.Tools.SolutionLevel;

[McpServerToolType]
public sealed class DetectAntiPatternsTool
{
    [McpMeta(ToolLimits.MaxResultSizeKey, ToolLimits.SolutionReportChars)]
    [McpServerTool(Name = "detect_antipatterns"), Description("Scans source for common .NET anti-patterns: async void, broad catch(Exception), DateTime.Now, new HttpClient(), sync-over-async (.Result/.Wait()), missing CancellationToken on async methods, string interpolation in ILogger calls, Thread.Sleep, and two EF Core 11+ model rules: an array or list property configured with Property() instead of PrimitiveCollection() (EF Core 11 then maps it as one scalar value, so Contains/Length/indexing on it stop translating to SQL), and an OwnsMany(...) collection mapped with ToJson() whose owned type has no key (obsolete in EF Core 11; use ComplexCollection). Mostly syntax-based — fast across whole solution; the EF rules and sync-over-async bind types (a .Result or .Wait() is reported on Task and ValueTask, or when the type cannot be resolved). Skips generated code; the cancellation-token and sync-over-async rules skip test projects.")]
    public static async Task<string> Execute(
        WorkspaceCache workspace,
        [Description("Optional relative file path to scope the scan. Pass empty string to scan the whole solution.")] string filePath,
        CancellationToken ct)
    {
        var solution = await workspace.GetSolutionAsync(ct);
        return await AnalyzeAsync(solution, filePath, ct);
    }

    public static async Task<string> AnalyzeAsync(Solution solution, string filePath, CancellationToken ct)
    {
        var solutionDir = Path.GetDirectoryName(solution.FilePath) ?? "";

        var documents = string.IsNullOrWhiteSpace(filePath)
            ? solution.Projects.SelectMany(p => p.Documents)
            : EnumerateMatching(solution, filePath);

        var issues = new List<object>();
        var scannedFiles = 0;
        var testProjects = new Dictionary<ProjectId, bool>();

        foreach (var document in documents)
        {
            ct.ThrowIfCancellationRequested();
            if (document.FilePath is null) continue;
            if (ShouldSkipFile(document.FilePath)) continue;

            var root = await document.GetSyntaxRootAsync(ct);
            if (root is null) continue;

            scannedFiles++;
            if (!testProjects.TryGetValue(document.Project.Id, out var isTestFile))
                testProjects[document.Project.Id] = isTestFile = IsTestProject(document.Project);
            var relPath = Path.GetRelativePath(solutionDir, document.FilePath).Replace('\\', '/');

            ScanFile(root, relPath, isTestFile, issues);
            await CheckTypedRulesAsync(document, root, relPath, isTestFile, issues, ct);
        }

        return JsonSerializer.Serialize(new
        {
            scannedFiles,
            issueCount = issues.Count,
            note = issues.Count == 0 ? CleanResultNote : null,
            issues
        }, new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull });
    }

    public const string CleanResultNote =
        "No issues found, but the scan matches syntax shapes by name and never follows calls. Only " +
        "sync-over-async and the EF Core rules resolve types; the EF rules see only " +
        "Property(x => x.Member) and OwnsMany(x => x.Member, ...) lambdas on EF Core 11+ builders. " +
        "It skips generated code, Migrations and obj/bin, and skips test projects for the " +
        "cancellation-token and sync-over-async rules. Zero issues means none of the ten " +
        "patterns appeared in the scanned files, not that the code is async-safe.";

    private static IEnumerable<Document> EnumerateMatching(Solution solution, string filePath)
    {
        var normalized = filePath.Replace('\\', '/');
        foreach (var project in solution.Projects)
        foreach (var document in project.Documents)
        {
            if (document.FilePath is null) continue;
            var docNorm = document.FilePath.Replace('\\', '/');
            if (docNorm.EndsWith(normalized, StringComparison.OrdinalIgnoreCase))
                yield return document;
        }
    }

    private static bool ShouldSkipFile(string filePath)
    {
        var normalized = filePath.Replace('\\', '/');
        if (normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase)) return true;
        if (normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase)) return true;
        if (normalized.Contains("/Migrations/", StringComparison.OrdinalIgnoreCase)) return true;
        if (normalized.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)) return true;
        if (normalized.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase)) return true;
        if (normalized.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private static void ScanFile(SyntaxNode root, string relPath, bool isTestFile, List<object> issues)
    {
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case MethodDeclarationSyntax method:
                    CheckAsyncVoid(method, relPath, issues);
                    if (!isTestFile) CheckMissingCancellationToken(method, relPath, issues);
                    break;
                case CatchClauseSyntax catchClause:
                    CheckBroadCatch(catchClause, relPath, issues);
                    break;
                case MemberAccessExpressionSyntax memberAccess:
                    CheckDateTimeNow(memberAccess, relPath, issues);
                    break;
                case ObjectCreationExpressionSyntax objectCreation:
                    CheckNewHttpClient(objectCreation, relPath, issues);
                    break;
                case InvocationExpressionSyntax invocation:
                    CheckLogInterpolation(invocation, relPath, issues);
                    CheckThreadSleep(invocation, relPath, issues);
                    break;
            }
        }
    }

    private static void CheckAsyncVoid(MethodDeclarationSyntax method, string relPath, List<object> issues)
    {
        var isAsync = method.Modifiers.Any(m => m.IsKind(SyntaxKind.AsyncKeyword));
        if (!isAsync) return;
        if (method.ReturnType is not PredefinedTypeSyntax predefined) return;
        if (!predefined.Keyword.IsKind(SyntaxKind.VoidKeyword)) return;

        // Allow event handlers (e.g. button_Click(object sender, EventArgs e))
        if (LooksLikeEventHandler(method)) return;

        Add(issues, "async_void", "high", relPath, method.Identifier.GetLocation(),
            $"async {method.Identifier.Text}(...) returns void");
    }

    private static bool LooksLikeEventHandler(MethodDeclarationSyntax method)
    {
        if (method.ParameterList.Parameters.Count != 2) return false;
        var second = method.ParameterList.Parameters[1];
        return second.Type?.ToString().Contains("EventArgs", StringComparison.Ordinal) == true;
    }

    private static void CheckMissingCancellationToken(MethodDeclarationSyntax method, string relPath, List<object> issues)
    {
        var isAsync = method.Modifiers.Any(m => m.IsKind(SyntaxKind.AsyncKeyword));
        if (!isAsync) return;
        if (method.Identifier.Text == "Main") return;
        if (method.Modifiers.Any(m => m.IsKind(SyntaxKind.OverrideKeyword))) return;

        var hasCt = method.ParameterList.Parameters.Any(p =>
            p.Type?.ToString().EndsWith("CancellationToken", StringComparison.Ordinal) == true);
        if (hasCt) return;

        Add(issues, "missing_cancellation_token", "medium", relPath, method.Identifier.GetLocation(),
            $"async {method.Identifier.Text}(...) — no CancellationToken parameter");
    }

    private static void CheckBroadCatch(CatchClauseSyntax catchClause, string relPath, List<object> issues)
    {
        if (catchClause.Declaration is null)
        {
            Add(issues, "broad_catch", "medium", relPath, catchClause.CatchKeyword.GetLocation(),
                "catch { } — bare catch block");
            return;
        }

        var typeText = catchClause.Declaration.Type.ToString();
        if (typeText == "Exception" || typeText == "System.Exception")
        {
            if (catchClause.Filter is not null) return;
            Add(issues, "broad_catch", "medium", relPath, catchClause.Declaration.Type.GetLocation(),
                "catch (Exception) without filter");
        }
    }

    private static void CheckDateTimeNow(MemberAccessExpressionSyntax memberAccess, string relPath, List<object> issues)
    {
        if (memberAccess.Expression is not IdentifierNameSyntax id) return;
        if (id.Identifier.Text != "DateTime" && id.Identifier.Text != "DateTimeOffset") return;
        var memberName = memberAccess.Name.Identifier.Text;
        if (memberName != "Now" && memberName != "UtcNow" && memberName != "Today") return;

        Add(issues, "datetime_now", "low", relPath, memberAccess.GetLocation(),
            $"{id.Identifier.Text}.{memberName} — prefer TimeProvider for testability");
    }

    private static void CheckNewHttpClient(ObjectCreationExpressionSyntax objectCreation, string relPath, List<object> issues)
    {
        var typeName = objectCreation.Type switch
        {
            IdentifierNameSyntax id => id.Identifier.Text,
            QualifiedNameSyntax q => q.Right.Identifier.Text,
            _ => null
        };
        if (typeName != "HttpClient") return;

        Add(issues, "new_httpclient", "high", relPath, objectCreation.GetLocation(),
            "new HttpClient() — use IHttpClientFactory");
    }

    private static bool IsSyncOverAsyncShape(MemberAccessExpressionSyntax memberAccess) =>
        memberAccess.Name.Identifier.Text switch
        {
            "Result" => true,
            "Wait" => memberAccess.Parent is InvocationExpressionSyntax,
            _ => false
        };

    private static void CheckSyncOverAsync(
        SemanticModel model, List<MemberAccessExpressionSyntax> candidates, string relPath, List<object> issues, CancellationToken ct)
    {
        foreach (var memberAccess in candidates)
        {
            if (!BlocksOnTask(model.GetTypeInfo(memberAccess.Expression, ct).Type)) continue;

            Add(issues, "sync_over_async", "high", relPath, memberAccess.GetLocation(),
                $".{memberAccess.Name.Identifier.Text} — sync-over-async (use await)");
        }
    }

    // An unresolved receiver is still reported: a solution that was not restored binds nothing, and
    // staying silent there would hide every real case.
    private static bool BlocksOnTask(ITypeSymbol? receiver)
    {
        if (receiver is null or IErrorTypeSymbol) return true;
        return receiver.Name is "Task" or "ValueTask"
            && receiver.ContainingNamespace?.ToDisplayString() == "System.Threading.Tasks";
    }

    private static readonly string[] TestFrameworkAssemblies =
        ["xunit.", "nunit.framework", "Microsoft.VisualStudio.TestPlatform.TestFramework", "TUnit."];

    private static bool IsTestProject(Project project)
    {
        var referencesTestFramework = project.MetadataReferences
            .OfType<PortableExecutableReference>()
            .Select(r => Path.GetFileName(r.FilePath) ?? "")
            .Any(file => TestFrameworkAssemblies.Any(prefix => file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
        if (referencesTestFramework) return true;

        // Fallback for a solution that was not restored, where no package reference resolves.
        var name = project.AssemblyName;
        return name.EndsWith("Tests", StringComparison.Ordinal)
            || name.EndsWith(".Test", StringComparison.Ordinal)
            || name.EndsWith(".Specs", StringComparison.Ordinal);
    }

    private static void CheckLogInterpolation(InvocationExpressionSyntax invocation, string relPath, List<object> issues)
    {
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess) return;
        var methodName = memberAccess.Name.Identifier.Text;
        if (!IsLoggerMethod(methodName)) return;

        // Look at first argument — if interpolated string, flag it
        var firstArg = invocation.ArgumentList.Arguments.FirstOrDefault();
        if (firstArg?.Expression is InterpolatedStringExpressionSyntax)
        {
            Add(issues, "log_interpolation", "medium", relPath, invocation.GetLocation(),
                $"{methodName}($\"...\") — use message templates: {methodName}(\"{{Value}}\", value)");
        }
    }

    private static bool IsLoggerMethod(string name) =>
        name is "Log" or "LogTrace" or "LogDebug" or "LogInformation" or "LogWarning"
              or "LogError" or "LogCritical";

    private static void CheckThreadSleep(InvocationExpressionSyntax invocation, string relPath, List<object> issues)
    {
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess) return;
        if (memberAccess.Name.Identifier.Text != "Sleep") return;
        if (memberAccess.Expression is not IdentifierNameSyntax id) return;
        if (id.Identifier.Text != "Thread") return;

        Add(issues, "thread_sleep", "medium", relPath, invocation.GetLocation(),
            "Thread.Sleep — use await Task.Delay(...) in async code");
    }

    private static async Task CheckTypedRulesAsync(
        Document document, SyntaxNode root, string relPath, bool isTestFile, List<object> issues, CancellationToken ct)
    {
        var invocations = root.DescendantNodes().OfType<InvocationExpressionSyntax>().ToList();
        var propertyCalls = invocations.Where(IsPropertyLambdaCall).ToList();
        var ownsManyCalls = invocations.Where(IsOwnsManyLambdaCall).ToList();
        var blockingCalls = isTestFile
            ? []
            : root.DescendantNodes().OfType<MemberAccessExpressionSyntax>().Where(IsSyncOverAsyncShape).ToList();
        if (propertyCalls.Count == 0 && ownsManyCalls.Count == 0 && blockingCalls.Count == 0) return;

        var model = await document.GetSemanticModelAsync(ct);
        if (model is null) return;

        CheckSyncOverAsync(model, blockingCalls, relPath, issues, ct);
        CheckEfScalarCollections(model, propertyCalls, relPath, issues, ct);
        CheckEfOwnedJsonCollections(model, ownsManyCalls, relPath, issues, ct);
    }

    private static void CheckEfScalarCollections(
        SemanticModel model, List<InvocationExpressionSyntax> candidates, string relPath, List<object> issues, CancellationToken ct)
    {
        foreach (var invocation in candidates)
        {
            if (model.GetSymbolInfo(invocation, ct).Symbol is not IMethodSymbol method) continue;
            if (!IsEfCore11OrLater(method)) continue;

            var lambda = (LambdaExpressionSyntax)invocation.ArgumentList.Arguments[0].Expression;
            if (lambda.ExpressionBody is null) continue;
            var propertyType = model.GetTypeInfo(lambda.ExpressionBody, ct).Type;
            if (!IsPrimitiveCollectionShape(propertyType)) continue;
            if (HasValueConverter(invocation)) continue;

            Add(issues, "ef_scalar_collection", "high", relPath, invocation.GetLocation(),
                $"Property({lambda.ExpressionBody}) on {propertyType!.ToDisplayString()} — EF Core 11 maps it as a single value; " +
                "use PrimitiveCollection(...) so Contains/Length/indexing still translate");
        }
    }

    private static void CheckEfOwnedJsonCollections(
        SemanticModel model, List<InvocationExpressionSyntax> candidates, string relPath, List<object> issues, CancellationToken ct)
    {
        foreach (var invocation in candidates)
        {
            if (model.GetSymbolInfo(invocation, ct).Symbol is not IMethodSymbol method) continue;
            if (!IsEfCore11OrLater(method)) continue;

            var configured = ChainedMethodNames(invocation).ToList();
            var build = invocation.ArgumentList.Arguments.Skip(1)
                .Select(a => a.Expression).OfType<LambdaExpressionSyntax>().FirstOrDefault();
            if (build is not null)
                configured.AddRange(build.DescendantNodes().OfType<InvocationExpressionSyntax>().Select(MethodName));
            if (!configured.Contains("ToJson") || configured.Contains("HasKey")) continue;

            var navigation = (LambdaExpressionSyntax)invocation.ArgumentList.Arguments[0].Expression;
            if (navigation.ExpressionBody is null) continue;
            var ownedType = ElementType(model.GetTypeInfo(navigation.ExpressionBody, ct).Type);
            if (ownedType is null || HasConventionalKey(ownedType)) continue;

            Add(issues, "ef_owned_json_collection_without_key", "low", relPath, invocation.GetLocation(),
                $"OwnsMany({navigation.ExpressionBody}) with ToJson() and no key on {ownedType.Name} — obsolete in EF Core 11 " +
                "(OwnedEntityMappedToJsonCollectionWarning); use ComplexCollection(...) or give the owned type a key");
        }
    }

    private static bool IsOwnsManyLambdaCall(InvocationExpressionSyntax invocation) =>
        invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "OwnsMany" }
        && invocation.ArgumentList.Arguments.Count >= 1
        && invocation.ArgumentList.Arguments[0].Expression is LambdaExpressionSyntax;

    private static ITypeSymbol? ElementType(ITypeSymbol? type) => type switch
    {
        IArrayTypeSymbol array => array.ElementType,
        INamedTypeSymbol { TypeArguments.Length: 1 } named => named.TypeArguments[0],
        _ => null
    };

    // Silent when the owned type has an Id or <Type>Id property: whether EF counts a
    // convention-discovered key as explicit is not settled, and a false alarm costs more here.
    private static bool HasConventionalKey(ITypeSymbol ownedType)
    {
        for (var type = ownedType; type is not null; type = type.BaseType)
        {
            if (type.GetMembers().OfType<IPropertySymbol>().Any(p =>
                    p.Name == "Id" || p.Name == ownedType.Name + "Id"))
                return true;
        }
        return false;
    }

    private static string MethodName(InvocationExpressionSyntax invocation) => invocation.Expression switch
    {
        MemberAccessExpressionSyntax access => access.Name.Identifier.Text,
        IdentifierNameSyntax id => id.Identifier.Text,
        _ => ""
    };

    private static IEnumerable<string> ChainedMethodNames(InvocationExpressionSyntax call)
    {
        SyntaxNode current = call;
        while (current.Parent is MemberAccessExpressionSyntax access
               && access.Parent is InvocationExpressionSyntax next)
        {
            yield return access.Name.Identifier.Text;
            current = next;
        }
    }

    private static bool IsPropertyLambdaCall(InvocationExpressionSyntax invocation) =>
        invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Property" }
        && invocation.ArgumentList.Arguments.Count == 1
        && invocation.ArgumentList.Arguments[0].Expression is LambdaExpressionSyntax;

    // EF Core 10 and earlier keep a Property(...)-configured array as a primitive collection; the
    // break is version-gated, so an older reference must stay silent.
    private static bool IsEfCore11OrLater(IMethodSymbol method)
    {
        var ns = method.ContainingType?.ContainingNamespace?.ToDisplayString() ?? "";
        if (!ns.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)) return false;
        return method.ContainingAssembly?.Identity.Version.Major >= 11;
    }

    private static bool IsPrimitiveCollectionShape(ITypeSymbol? type)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                // byte[] is a scalar binary column (bytea / varbinary), not a collection.
                return array.Rank == 1 && array.ElementType.SpecialType != SpecialType.System_Byte;
            case INamedTypeSymbol named when named.SpecialType != SpecialType.System_String:
                if (named.TypeArguments.Length != 1) return false;
                return named.ConstructedFrom.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T
                    || named.AllInterfaces.Any(i =>
                        i.ConstructedFrom.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T);
            default:
                return false;
        }
    }

    // A value converter makes the scalar mapping deliberate (e.g. a delimited string column).
    private static bool HasValueConverter(InvocationExpressionSyntax propertyCall) =>
        ChainedMethodNames(propertyCall).Contains("HasConversion");

    private static void Add(List<object> issues, string pattern, string severity, string file, Location location, string code)
    {
        var lineSpan = location.GetLineSpan();
        issues.Add(new Dictionary<string, object?>
        {
            ["pattern"] = pattern,
            ["severity"] = severity,
            ["file"] = file,
            ["line"] = lineSpan.StartLinePosition.Line + 1,
            ["code"] = code
        });
    }
}
