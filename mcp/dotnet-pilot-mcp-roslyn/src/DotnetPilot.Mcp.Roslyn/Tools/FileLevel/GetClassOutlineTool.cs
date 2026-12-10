using System.ComponentModel;
using System.Text;
using DotnetPilot.Mcp.Roslyn.Workspace;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using ModelContextProtocol.Server;

namespace DotnetPilot.Mcp.Roslyn.Tools.FileLevel;

[McpServerToolType]
public sealed class GetClassOutlineTool
{
    private static readonly SymbolDisplayFormat SignatureFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameOnly,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        memberOptions: SymbolDisplayMemberOptions.IncludeParameters | SymbolDisplayMemberOptions.IncludeType
            | SymbolDisplayMemberOptions.IncludeRef | SymbolDisplayMemberOptions.IncludeExplicitInterface,
        parameterOptions: SymbolDisplayParameterOptions.IncludeParamsRefOut | SymbolDisplayParameterOptions.IncludeExtensionThis
            | SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeName
            | SymbolDisplayParameterOptions.IncludeDefaultValue,
        propertyStyle: SymbolDisplayPropertyStyle.ShowReadWriteDescriptor,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    [McpServerTool(Name = "get_class_outline"), Description("Returns member signatures (no bodies) for the types in a file as plain text: a header line per type, then one line per member, 'L<line> <modifiers> <signature>'. Provide a relative file path and optionally a class name to filter.")]
    public static async Task<string> Execute(
        WorkspaceCache workspace,
        [Description("Relative file path from solution root (e.g. src/MyApp.Api/Services/UserService.cs)")] string filePath,
        [Description("Class name to filter. Pass empty string to return all classes in the file.")] string className,
        CancellationToken ct) =>
        await OutlineAsync(await workspace.GetSolutionAsync(ct), filePath, className, ct);

    public static async Task<string> OutlineAsync(Solution solution, string filePath, string className, CancellationToken ct)
    {
        string? classFilter = string.IsNullOrWhiteSpace(className) ? null : className;
        var document = FindDocument(solution, filePath);

        if (document is null)
            return $"File not found: {filePath}";

        var root = await document.GetSyntaxRootAsync(ct);
        var model = await document.GetSemanticModelAsync(ct);
        if (root is null || model is null) return "Could not load syntax/semantic model.";

        var output = new StringBuilder().Append("// ").Append(filePath).Append('\n');
        var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        foreach (var typeDecl in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            if (model.GetDeclaredSymbol(typeDecl, ct) is not INamedTypeSymbol symbol) continue;
            if (classFilter is not null && symbol.Name != classFilter) continue;
            if (!seen.Add(symbol)) continue;

            AppendHeader(output, typeDecl, symbol);
            foreach (var member in symbol.GetMembers())
            {
                // Accessors are already shown by their property's or event's { get; set; } line.
                if (member.IsImplicitlyDeclared || member is IMethodSymbol { AssociatedSymbol: not null }) continue;
                output.Append("  ").Append(LineOf(member, typeDecl.SyntaxTree)).Append(' ');
                AppendMember(output, member, symbol.TypeKind == TypeKind.Interface);
                output.Append('\n');
            }
        }

        if (seen.Count == 0)
            return classFilter is not null ? $"Class '{classFilter}' not found in {filePath}" : $"No classes found in {filePath}";

        return output.ToString().TrimEnd('\n');
    }

    private static void AppendHeader(StringBuilder output, TypeDeclarationSyntax typeDecl, INamedTypeSymbol symbol)
    {
        output.Append('L').Append(typeDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1).Append(' ');
        if (typeDecl.Modifiers.Count > 0)
            output.Append(typeDecl.Modifiers.ToString()).Append(' ');

        if (typeDecl is UnionDeclarationSyntax union)
        {
            AppendUnionSignature(output, symbol);
            if (union.BaseList is { } baseList)
                output.Append(" : ").Append(string.Join(", ", baseList.Types.Select(b => b.Type.NormalizeWhitespace().ToString())));
            output.Append('\n');
            return;
        }

        output.Append(TypeKeyword(symbol)).Append(' ').Append(symbol.ToDisplayString(SignatureFormat));

        var bases = new List<string>();
        if (symbol.TypeKind == TypeKind.Class
            && symbol.BaseType is { SpecialType: not (SpecialType.System_Object or SpecialType.System_ValueType) } baseType)
            bases.Add(baseType.ToDisplayString(SignatureFormat));
        bases.AddRange(symbol.Interfaces
            .Where(i => !(symbol.IsRecord && IsEquatableOfSelf(i, symbol)))
            .Select(i => i.ToDisplayString(SignatureFormat)));
        if (bases.Count > 0)
            output.Append(" : ").Append(string.Join(", ", bases));
        output.Append('\n');
    }

    private static void AppendMember(StringBuilder output, ISymbol member, bool inInterface)
    {
        if (!inInterface)
            AppendWord(output, AccessibilityKeyword(member.DeclaredAccessibility));

        if (member is INamedTypeSymbol nested)
        {
            if (nested.IsUnion && nested.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is UnionDeclarationSyntax))
            {
                AppendUnionSignature(output, nested);
                return;
            }

            if (nested.IsStatic) AppendWord(output, "static");
            else if (nested.IsAbstract && nested.TypeKind == TypeKind.Class) AppendWord(output, "abstract");
            else if (nested.IsSealed && nested.TypeKind == TypeKind.Class) AppendWord(output, "sealed");
            output.Append(TypeKeyword(nested)).Append(' ').Append(nested.ToDisplayString(SignatureFormat));
            return;
        }

        if (member is IFieldSymbol { IsConst: true }) AppendWord(output, "const");
        else if (member.IsStatic) AppendWord(output, "static");
        if (!inInterface && member.IsAbstract) AppendWord(output, "abstract");
        if (member.IsVirtual) AppendWord(output, "virtual");
        if (member.IsOverride) AppendWord(output, member.IsSealed ? "sealed override" : "override");
        if (member is IFieldSymbol { IsReadOnly: true }) AppendWord(output, "readonly");
        if (member is IEventSymbol) AppendWord(output, "event");
        output.Append(member.ToDisplayString(SignatureFormat));
    }

    private static void AppendUnionSignature(StringBuilder output, INamedTypeSymbol symbol) =>
        output.Append("union ").Append(symbol.ToDisplayString(SignatureFormat))
            .Append('(').Append(string.Join(", ", symbol.UnionCaseTypes.Select(t => t.ToDisplayString(SignatureFormat)))).Append(')');

    // A partial type's members may live in other files; those lines carry the file name.
    private static string LineOf(ISymbol member, SyntaxTree tree)
    {
        var location = member.Locations.FirstOrDefault(l => l.SourceTree == tree) ?? member.Locations.FirstOrDefault();
        if (location is null || !location.IsInSource) return "L?";
        var line = $"L{location.GetLineSpan().StartLinePosition.Line + 1}";
        return location.SourceTree == tree ? line : $"{Path.GetFileName(location.SourceTree!.FilePath)}:{line}";
    }

    private static void AppendWord(StringBuilder output, string word)
    {
        if (word.Length > 0) output.Append(word).Append(' ');
    }

    private static string TypeKeyword(INamedTypeSymbol type) => type.TypeKind switch
    {
        TypeKind.Interface => "interface",
        TypeKind.Struct => type.IsRecord ? "record struct" : "struct",
        TypeKind.Enum => "enum",
        TypeKind.Delegate => "delegate",
        _ => type.IsRecord ? "record" : "class",
    };

    private static string AccessibilityKeyword(Accessibility accessibility) => accessibility switch
    {
        Accessibility.Public => "public",
        Accessibility.Internal => "internal",
        Accessibility.Protected => "protected",
        Accessibility.Private => "private",
        Accessibility.ProtectedOrInternal => "protected internal",
        Accessibility.ProtectedAndInternal => "private protected",
        _ => "",
    };

    private static bool IsEquatableOfSelf(INamedTypeSymbol iface, INamedTypeSymbol self) =>
        iface is { Name: "IEquatable", Arity: 1 } && SymbolEqualityComparer.Default.Equals(iface.TypeArguments[0], self);

    internal static Document? FindDocument(Solution solution, string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        foreach (var project in solution.Projects)
        {
            foreach (var doc in project.Documents)
            {
                if (doc.FilePath is null) continue;
                var solutionDir = Path.GetDirectoryName(solution.FilePath) ?? "";
                var rel = Path.GetRelativePath(solutionDir, doc.FilePath).Replace('\\', '/');
                if (rel.Equals(normalized, StringComparison.OrdinalIgnoreCase))
                    return doc;
            }
        }
        return null;
    }
}
