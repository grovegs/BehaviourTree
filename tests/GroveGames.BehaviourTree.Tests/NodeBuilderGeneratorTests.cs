using GroveGames.BehaviourTree.Generator;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GroveGames.BehaviourTree.Tests;

public sealed class NodeBuilderGeneratorTests
{
    private const string Usings = """
        #nullable enable
        using System;
        using GroveGames.BehaviourTree;
        using GroveGames.BehaviourTree.Nodes;
        using GroveGames.BehaviourTree.Nodes.Composites;
        using GroveGames.BehaviourTree.Nodes.Decorators;

        namespace Sample;

        public sealed class Agent { }
        public interface IPathfinder { }

        """;

    [Fact]
    public void Generate_ServiceAndNodeParameter_ResolvesOneAndTakesTheOther()
    {
        var code = GenerateValid("""
            [BehaviourNode]
            public sealed class MoveNode : BehaviourNode<Agent>
            {
                public MoveNode(IPathfinder pathfinder, [NodeParameter] float range) { }
                protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success;
            }

            public sealed class Tree : BehaviourTree<Agent>
            {
                protected override BehaviourNode Build(NodeBuilder<Agent> nodes) => nodes.Sequence(nodes.Move(2f), nodes.Move(3f, name: "Second"));
            }
            """);

        Assert.Contains("public static global::GroveGames.BehaviourTree.Nodes.BehaviourNode Move(this global::GroveGames.BehaviourTree.NodeBuilder<global::Sample.Agent> builder, float range, string? name = null)", code);
        Assert.Contains("return builder.Add(new global::Sample.MoveNode(builder.GetService<global::Sample.IPathfinder>(), range), name);", code);
    }

    [Fact]
    public void Generate_DefaultValues_AreKept()
    {
        var code = GenerateValid("""
            public enum Speed { Slow = 1, Fast = 2 }

            [BehaviourNode]
            public sealed class MoveNode : BehaviourNode<Agent>
            {
                public MoveNode(
                    [NodeParameter] float range = 1.5f,
                    [NodeParameter] double wait = 0.1,
                    [NodeParameter] Speed speed = Speed.Fast,
                    [NodeParameter] Speed? nextSpeed = Speed.Slow,
                    [NodeParameter] string label = "a\"b",
                    [NodeParameter] long count = 5000000000,
                    [NodeParameter] bool isLooping = true,
                    [NodeParameter] char key = '\'',
                    [NodeParameter] TimeSpan delay = default,
                    [NodeParameter] float limit = float.PositiveInfinity,
                    [NodeParameter] Agent? target = null) { }
                protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success;
            }

            public sealed class Tree : BehaviourTree<Agent>
            {
                protected override BehaviourNode Build(NodeBuilder<Agent> nodes) => nodes.Move(speed: Speed.Slow);
            }
            """);

        Assert.Contains("float range = 1.5F, double wait = 0.1D, global::Sample.Speed speed = (global::Sample.Speed)(2)", code);
        Assert.Contains("global::Sample.Agent? target = default", code);
    }

    [Fact]
    public void Generate_GenericDecorator_TakesAChildAndKeepsItsConstraints()
    {
        GenerateValid("""
            public interface ITimed { }
            public sealed class TimedAgent : ITimed { }

            [BehaviourNode]
            public sealed class TimeLimitNode<TContext> : Decorator<TContext> where TContext : class, ITimed
            {
                public TimeLimitNode([NodeParameter] float limit, [NodeParameter] bool isStrict = false) { }
                protected override NodeState Tick(TContext context, float deltaTime) => TickChild(deltaTime);
            }

            public sealed class Tree : BehaviourTree<TimedAgent>
            {
                protected override BehaviourNode Build(NodeBuilder<TimedAgent> nodes) => nodes.TimeLimit(5f, nodes.Condition(static _ => true), isStrict: true);
            }
            """);
    }

    [Fact]
    public void Generate_Composite_TakesChildrenWithAndWithoutAName()
    {
        GenerateValid("""
            [BehaviourNode]
            public sealed class ShuffleNode<TContext> : Composite<TContext> where TContext : class
            {
                public ShuffleNode(IPathfinder pathfinder, [NodeParameter] int seed, [NodeParameter] float weight = 1f) { }
                protected override NodeState Tick(TContext context, float deltaTime) => NodeState.Success;
            }

            public sealed class Tree : BehaviourTree<Agent>
            {
                protected override BehaviourNode Build(NodeBuilder<Agent> nodes) => nodes.Shuffle("Patrol", 1, 2f,
                    nodes.Shuffle(1, 2f, nodes.Condition(static _ => true), nodes.Condition(static _ => false)),
                    nodes.Condition(static _ => true));
            }
            """);
    }

    [Fact]
    public void Generate_ParameterNamesClash_StillCompiles()
    {
        GenerateValid("""
            [BehaviourNode]
            internal sealed class ShuffleNode : Composite<Agent>
            {
                internal ShuffleNode([NodeParameter] string name, [NodeParameter] int children, [NodeParameter] int builder, [NodeParameter] int @event) { }
                protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success;
            }

            public sealed class Tree : BehaviourTree<Agent>
            {
                protected override BehaviourNode Build(NodeBuilder<Agent> nodes) => nodes.Shuffle("a", 1, 2, 3, nodes.Condition(static _ => true));
            }
            """);
    }

    [Fact]
    public void Generate_NestedNode_UsesItsContainingTypes()
    {
        GenerateValid("""
            public static class Enemy
            {
                [BehaviourNode]
                public sealed class WaitNode : BehaviourNode<Agent>
                {
                    protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success;
                }
            }

            public static class Ally
            {
                [BehaviourNode]
                public sealed class RestNode : BehaviourNode<Agent>
                {
                    protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success;
                }
            }

            public sealed class Tree : BehaviourTree<Agent>
            {
                protected override BehaviourNode Build(NodeBuilder<Agent> nodes) => nodes.Sequence(nodes.Wait(), nodes.Rest());
            }
            """);
    }

    [Fact]
    public void Generate_SimilarTypeNames_DoNotCollide()
    {
        const string Tick = "protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success;";

        GenerateValid($$"""
            [BehaviourNode] public sealed class WaitNode : BehaviourNode<Agent> { {{Tick}} }
            [BehaviourNode] public sealed class WaitNode<T> : BehaviourNode<Agent> { {{Tick}} }
            [BehaviourNode] public sealed class Enemy_RestNode : BehaviourNode<Agent> { {{Tick}} }
            public static class Enemy
            {
                [BehaviourNode] public sealed class RestNode : BehaviourNode<Agent> { {{Tick}} }
            }

            public sealed class Tree : BehaviourTree<Agent>
            {
                protected override BehaviourNode Build(NodeBuilder<Agent> nodes) => nodes.Sequence(nodes.Wait(), nodes.Wait<int>(), nodes.Rest(), nodes.Enemy_Rest());
            }
            """);
    }

    [Fact]
    public void Generate_KeywordInTheNamespace_Compiles()
    {
        var code = GenerateValid("""
            public sealed class Marker { }
            }
            namespace Sample.@event
            {
            [BehaviourNode]
            public sealed class WaitNode : BehaviourNode<Agent>
            {
                protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success;
            }
            }
            """, isBlockNamespace: true);

        Assert.Contains("namespace Sample.@event", code);
    }

    [Theory]
    [InlineData("GGBT001", "[BehaviourNode] public sealed class MoveNode { }")]
    [InlineData("GGBT002", "[BehaviourNode] public abstract class MoveNode : BehaviourNode<Agent> { }")]
    [InlineData("GGBT003", "public static class Outer { [BehaviourNode] private sealed class MoveNode : BehaviourNode<Agent> { protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success; } }")]
    [InlineData("GGBT003", "public static class Outer<T> { [BehaviourNode] public sealed class MoveNode : BehaviourNode<Agent> { protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success; } }")]
    [InlineData("GGBT004", "[BehaviourNode] public sealed class MoveNode : BehaviourNode<Agent> { public MoveNode() { } public MoveNode(IPathfinder pathfinder) { } protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success; }")]
    [InlineData("GGBT004", "[BehaviourNode] public sealed class MoveNode : BehaviourNode<Agent> { private MoveNode() { } protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success; }")]
    [InlineData("GGBT005", "[BehaviourNode] public sealed class MoveNode : BehaviourNode<Agent> { public MoveNode([NodeParameter] in int range) { } protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success; }")]
    [InlineData("GGBT006", "[BehaviourNode] public sealed class SequenceNode : BehaviourNode<Agent> { protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success; }")]
    [InlineData("GGBT006", "[BehaviourNode] public sealed class EqualsNode : BehaviourNode<Agent> { public EqualsNode([NodeParameter] int value) { } protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success; }")]
    [InlineData("GGBT007", "[BehaviourNode] public sealed class MoveNode : BehaviourNode<Agent> { public MoveNode(float range) { } protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success; }")]
    public async Task Analyze_InvalidNode_ReportsAndGeneratesNothing(string id, string source)
    {
        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new NodeBuilderGenerator()).RunGenerators(compilation, TestContext.Current.CancellationToken);

        var diagnostics = await compilation.WithAnalyzers([new BehaviourNodeAnalyzer()], cancellationToken: TestContext.Current.CancellationToken).GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        Assert.Equal([id], diagnostics.Select(static diagnostic => diagnostic.Id));
        Assert.Empty(driver.GetRunResult().GeneratedTrees);
    }

    [Fact]
    public void Generate_UnrelatedChange_ReusesTheResult()
    {
        var compilation = CreateCompilation("""
            [BehaviourNode]
            public sealed class MoveNode : BehaviourNode<Agent>
            {
                protected override NodeState Tick(Agent context, float deltaTime) => NodeState.Success;
            }
            """);
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new NodeBuilderGenerator().AsSourceGenerator()], driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, true));
        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        driver = driver.RunGenerators(compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Unrelated { }", cancellationToken: TestContext.Current.CancellationToken)), TestContext.Current.CancellationToken);

        var outputs = driver.GetRunResult().Results[0].TrackedOutputSteps.SelectMany(static step => step.Value).SelectMany(static step => step.Outputs);
        Assert.All(outputs, static output => Assert.Equal(IncrementalStepRunReason.Cached, output.Reason));
    }

    private static string GenerateValid(string source, bool isBlockNamespace = false)
    {
        var compilation = CreateCompilation(source, isBlockNamespace);
        var driver = CSharpGeneratorDriver.Create(new NodeBuilderGenerator()).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        using var stream = new MemoryStream();

        var result = output.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Empty(output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning));
        Assert.True(result.Success);
        return string.Concat(driver.GetRunResult().GeneratedTrees.Select(static tree => tree.ToString()));
    }

    private static CSharpCompilation CreateCompilation(string source, bool isBlockNamespace = false)
    {
        var usings = isBlockNamespace ? Usings.Replace("namespace Sample;", "namespace Sample {", StringComparison.Ordinal) : Usings;
        var paths = new HashSet<string>(((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator), StringComparer.OrdinalIgnoreCase)
        {
            typeof(IBehaviourTree).Assembly.Location,
        };

        return CSharpCompilation.Create(
            "Sample",
            [CSharpSyntaxTree.ParseText(usings + source, new CSharpParseOptions(LanguageVersion.CSharp10))],
            paths.Select(static path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}
