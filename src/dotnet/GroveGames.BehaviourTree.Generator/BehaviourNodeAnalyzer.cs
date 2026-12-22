using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GroveGames.BehaviourTree.Generator;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BehaviourNodeAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<DiagnosticDescriptor> s_descriptors = ImmutableArray.Create(
        DiagnosticDescriptors.NotANode,
        DiagnosticDescriptors.AbstractNode,
        DiagnosticDescriptors.InaccessibleNode,
        DiagnosticDescriptors.ConstructorCount,
        DiagnosticDescriptors.RefParameter,
        DiagnosticDescriptors.HiddenByBuilder,
        DiagnosticDescriptors.ValueWithoutNodeParameter);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => s_descriptors;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
    }

    private static void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;

        if (!NodeInspector.HasNodeAttribute(type))
        {
            return;
        }

        var problem = NodeInspector.FindProblem(type, context.Compilation, out var parameterName);

        if (problem is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(problem, type.Locations[0], type.Name, parameterName));
        }
    }
}
