using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lib.SourceGenerate;

[Generator]
public class AutoNotifyGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // 1. 先注入 Attribute 定義
        context.RegisterPostInitializationOutput(ctx =>
        {
            ctx.AddSource("AutoNotifyAttribute.g.cs",
                """
                namespace AutoNotify;

                [System.AttributeUsage(System.AttributeTargets.Field)]
                public class AutoNotifyAttribute : System.Attribute { }
                """);
        });

        // 2. 建立 Pipeline：篩選帶有 Attribute 的欄位
        var fieldDeclarations = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCandidateField(node),
                static (ctx, _) => GetFieldInfo(ctx))
            .Where(static info => info is not null);

        // 3. 註冊生成邏輯
        context.RegisterSourceOutput(fieldDeclarations,
            static (ctx, fieldInfo) => Execute(ctx, fieldInfo!));
    }

    private static void Execute(SourceProductionContext context, FieldInfo info)
    {
        var propertyName = char.ToUpper(info.FieldName[1]) + info.FieldName[2..];

        var source = $$"""
                       namespace {{info.Namespace}};

                       public partial class {{info.ClassName}}
                       {
                           public {{info.FieldType}} {{propertyName}}
                           {
                               get => {{info.FieldName}};
                               set => {{info.FieldName}} = value;
                           }
                       }
                       """;

        context.AddSource($"{info.ClassName}_{propertyName}.g.cs", source);
    }

    private static FieldInfo? GetFieldInfo(GeneratorSyntaxContext context)
    {
        var fieldSyntax = (FieldDeclarationSyntax)context.Node;

        foreach (var variable in fieldSyntax.Declaration.Variables)
        {
            if (context.SemanticModel.GetDeclaredSymbol(variable) is not IFieldSymbol fieldSymbol)
            {
                continue;
            }

            // 細篩：確認是 AutoNotifyAttribute
            var hasAttribute = fieldSymbol.GetAttributes()
                .Any(a => a.AttributeClass?.Name == "AutoNotifyAttribute");

            if (hasAttribute)
            {
                var containingType = fieldSymbol.ContainingType;
                var ns = containingType.ContainingNamespace;

                return new FieldInfo(
                    ns.IsGlobalNamespace
                        ? string.Empty
                        : ns.ToDisplayString(), // "SourceGenerateExample"
                    containingType.Name,        // "Person"
                    fieldSymbol.Name,
                    fieldSymbol.Type.ToDisplayString());
            }
        }
        return null;
    }

    private static bool IsCandidateField(SyntaxNode node)
    {
        // 粗篩：是欄位宣告且帶有任意 Attribute
        return node is FieldDeclarationSyntax { AttributeLists.Count: > 0 };
    }
}

internal record FieldInfo(string Namespace, string ClassName, string FieldName, string FieldType);