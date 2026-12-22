using Microsoft.CodeAnalysis;

namespace GroveGames.BehaviourTree.Generator;

internal static class DiagnosticDescriptors
{
    private const string Category = "Usage";
    private const string HelpLinkUri = "https://github.com/grovegs/BehaviourTree#analyzers";

    public static readonly DiagnosticDescriptor NotANode = Create("GGBT001", "[BehaviourNode] class must be a node", "'{0}' is marked [BehaviourNode] but does not inherit from BehaviourNode<TContext>");
    public static readonly DiagnosticDescriptor AbstractNode = Create("GGBT002", "[BehaviourNode] class cannot be abstract", "'{0}' is abstract, so no builder method can create it");
    public static readonly DiagnosticDescriptor InaccessibleNode = Create("GGBT003", "[BehaviourNode] class must be accessible in its assembly", "'{0}' must be public or internal and cannot be nested in a private, protected or generic type");
    public static readonly DiagnosticDescriptor ConstructorCount = Create("GGBT004", "[BehaviourNode] class must have one constructor", "'{0}' must have exactly one public or internal constructor");
    public static readonly DiagnosticDescriptor RefParameter = Create("GGBT005", "Node constructor parameters cannot be ref, in or out", "Parameter '{1}' of '{0}' is ref, in or out, which a builder method cannot pass on");
    public static readonly DiagnosticDescriptor HiddenByBuilder = Create("GGBT006", "Node name is taken by the builder", "'{0}' would generate a method that NodeBuilder already has; rename the class");
    public static readonly DiagnosticDescriptor ValueWithoutNodeParameter = Create("GGBT007", "Values must be marked [NodeParameter]", "Parameter '{1}' of '{0}' is a value, not a service; mark it [NodeParameter] so the tree provides it");

    private static DiagnosticDescriptor Create(string id, string title, string message)
    {
        return new DiagnosticDescriptor(id, title, message, Category, DiagnosticSeverity.Error, true, helpLinkUri: HelpLinkUri);
    }
}
