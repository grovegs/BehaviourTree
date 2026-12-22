using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace GroveGames.BehaviourTree.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class NodeBuilderGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var sources = context.SyntaxProvider.ForAttributeWithMetadataName(
            NodeInspector.NodeAttribute,
            static (node, _) => node is TypeDeclarationSyntax,
            static (syntaxContext, _) => CreateSource((INamedTypeSymbol)syntaxContext.TargetSymbol, syntaxContext.SemanticModel.Compilation));

        context.RegisterSourceOutput(sources, static (productionContext, source) =>
        {
            if (source is { } value)
            {
                productionContext.AddSource(value.FileName, SourceText.From(value.Code, Encoding.UTF8));
            }
        });
    }

    private static NodeSource? CreateSource(INamedTypeSymbol type, Compilation compilation)
    {
        return NodeInspector.FindProblem(type, compilation, out _) is null ? NodeBuilderEmitter.Emit(type) : null;
    }
}
