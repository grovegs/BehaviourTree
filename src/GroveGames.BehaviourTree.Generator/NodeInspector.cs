using Microsoft.CodeAnalysis;

namespace GroveGames.BehaviourTree.Generator;

internal static class NodeInspector
{
    public const string NodeAttribute = "GroveGames.BehaviourTree.Nodes.BehaviourNodeAttribute";

    private const string ParameterAttribute = "GroveGames.BehaviourTree.Nodes.NodeParameterAttribute";
    private const string NodeType = "GroveGames.BehaviourTree.Nodes.BehaviourNode<TContext>";
    private const string CompositeType = "GroveGames.BehaviourTree.Nodes.Composites.Composite<TContext>";
    private const string DecoratorType = "GroveGames.BehaviourTree.Nodes.Decorators.Decorator<TContext>";
    private const string BuilderMetadataName = "GroveGames.BehaviourTree.NodeBuilder`1";
    private const string TypeNameSuffix = "Node";

    public static DiagnosticDescriptor? FindProblem(INamedTypeSymbol type, Compilation compilation, out string? parameterName)
    {
        parameterName = null;

        if (GetContext(type) is null)
        {
            return DiagnosticDescriptors.NotANode;
        }

        if (type.IsAbstract)
        {
            return DiagnosticDescriptors.AbstractNode;
        }

        if (!IsAccessible(type))
        {
            return DiagnosticDescriptors.InaccessibleNode;
        }

        if (GetConstructor(type) is not { } constructor)
        {
            return DiagnosticDescriptors.ConstructorCount;
        }

        foreach (var parameter in constructor.Parameters)
        {
            parameterName = parameter.Name;

            if (parameter.RefKind != RefKind.None)
            {
                return DiagnosticDescriptors.RefParameter;
            }

            if (!IsNodeParameter(parameter) && (parameter.Type.IsValueType || parameter.Type.SpecialType == SpecialType.System_String))
            {
                return DiagnosticDescriptors.ValueWithoutNodeParameter;
            }
        }

        parameterName = null;
        return IsHiddenByBuilder(GetMethodName(type), compilation) ? DiagnosticDescriptors.HiddenByBuilder : null;
    }

    public static bool HasNodeAttribute(ISymbol symbol)
    {
        return HasAttribute(symbol, NodeAttribute);
    }

    public static bool IsNodeParameter(IParameterSymbol parameter)
    {
        return HasAttribute(parameter, ParameterAttribute);
    }

    public static string GetMethodName(INamedTypeSymbol type)
    {
        var name = type.Name;
        return name.Length > TypeNameSuffix.Length && name.EndsWith(TypeNameSuffix, StringComparison.Ordinal) ? name.Substring(0, name.Length - TypeNameSuffix.Length) : name;
    }

    public static ITypeSymbol? GetContext(INamedTypeSymbol type)
    {
        return FindBase(type, NodeType)?.TypeArguments[0];
    }

    public static bool IsComposite(INamedTypeSymbol type)
    {
        return FindBase(type, CompositeType) is not null;
    }

    public static bool IsDecorator(INamedTypeSymbol type)
    {
        return FindBase(type, DecoratorType) is not null;
    }

    public static IMethodSymbol? GetConstructor(INamedTypeSymbol type)
    {
        IMethodSymbol? found = null;

        foreach (var constructor in type.InstanceConstructors)
        {
            if (!IsAccessible(constructor.DeclaredAccessibility))
            {
                continue;
            }

            if (found is not null)
            {
                return null;
            }

            found = constructor;
        }

        return found;
    }

    public static bool IsPublic(INamedTypeSymbol type, IMethodSymbol constructor)
    {
        if (constructor.DeclaredAccessibility != Accessibility.Public)
        {
            return false;
        }

        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsHiddenByBuilder(string methodName, Compilation compilation)
    {
        for (var current = compilation.GetTypeByMetadataName(BuilderMetadataName); current is not null; current = current.BaseType)
        {
            if (current.GetMembers(methodName).Length > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAccessible(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (!IsAccessible(current.DeclaredAccessibility) || (!SymbolEqualityComparer.Default.Equals(current, type) && current.IsGenericType))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAccessible(Accessibility accessibility)
    {
        return accessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;
    }

    private static INamedTypeSymbol? FindBase(INamedTypeSymbol type, string name)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.OriginalDefinition.ToDisplayString() == name)
            {
                return current;
            }
        }

        return null;
    }

    private static bool HasAttribute(ISymbol symbol, string name)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == name)
            {
                return true;
            }
        }

        return false;
    }
}
