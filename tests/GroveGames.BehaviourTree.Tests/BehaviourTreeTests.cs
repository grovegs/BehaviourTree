using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;
using GroveGames.BehaviourTree.Nodes.Decorators;

namespace GroveGames.BehaviourTree.Tests;

public sealed class BehaviourTreeTests
{
    [Fact]
    public void Tick_NotStarted_DoesNothing()
    {
        var agent = new TestAgent();
        var tree = Create(agent);

        tree.Tick(1f);

        Assert.False(tree.IsRunning);
        Assert.Equal(0, agent.TickCount);
    }

    [Fact]
    public void Tick_AfterStop_DoesNothing()
    {
        var agent = new TestAgent();
        var tree = Create(agent);
        tree.Start();
        tree.Tick(1f);
        tree.Stop();

        tree.Tick(1f);

        Assert.Equal(1, agent.TickCount);
    }

    [Fact]
    public void Start_AlreadyRunning_AbortsAndStartsAgain()
    {
        var agent = new TestAgent();
        var tree = Create(agent);
        tree.Start();
        tree.Tick(1f);

        tree.Start();
        tree.Tick(1f);

        Assert.True(tree.IsRunning);
        Assert.Equal(2, agent.EnterCount);
        Assert.Equal(1, agent.AbortCount);
        Assert.Equal(1, agent.ExitCount);
    }

    [Fact]
    public void Stop_CalledTwice_AbortsOnce()
    {
        var agent = new TestAgent();
        var tree = Create(agent);
        tree.Start();
        tree.Tick(1f);

        tree.Stop();
        tree.Stop();

        Assert.Equal(1, agent.AbortCount);
        Assert.Equal(1, agent.ExitCount);
    }

    [Fact]
    public void Stop_FromInsideANode_WaitsForTheTickToEnd()
    {
        var agent = new TestAgent();
        var tree = Create(agent);
        var wasRunningAfterStop = false;
        agent.SetTicked(() =>
        {
            tree.Stop();
            wasRunningAfterStop = tree.IsRunning && agent.ExitCount == 0;
        });
        tree.Start();

        tree.Tick(1f);

        Assert.True(wasRunningAfterStop);
        Assert.False(tree.IsRunning);
        Assert.Equal(1, agent.AbortCount);
        Assert.Equal(1, agent.ExitCount);
    }

    [Fact]
    public void Start_FromInsideANode_RestartsAfterTheTick()
    {
        var agent = new TestAgent();
        var tree = Create(agent);
        agent.SetTicked(tree.Start);
        tree.Start();
        tree.Tick(1f);
        agent.SetTicked(null);

        tree.Tick(1f);

        Assert.True(tree.IsRunning);
        Assert.Equal(2, agent.EnterCount);
        Assert.Equal(1, agent.ExitCount);
    }

    [Fact]
    public void Stop_FromInsideExit_IsSafe()
    {
        var agent = new TestAgent();
        var tree = Create(agent);
        agent.SetExited(tree.Stop);
        tree.Start();
        tree.Tick(1f);

        tree.Stop();

        Assert.False(tree.IsRunning);
        Assert.Equal(1, agent.ExitCount);
    }

    [Fact]
    public void Tick_FromInsideANode_Throws()
    {
        var agent = new TestAgent();
        var tree = Create(agent);
        agent.SetTicked(() => tree.Tick(1f));
        tree.Start();

        Assert.Throws<InvalidOperationException>(() => tree.Tick(1f));
    }

    [Fact]
    public void Start_CreatedWithoutAFactory_Throws()
    {
        var tree = new TestTree();

        Assert.Throws<InvalidOperationException>(tree.Start);
    }

    [Fact]
    public void Tick_StopAndStart_AllocateNothing()
    {
        var tree = new BehaviourTreeFactory().Create<BusyTree, TestAgent>(new TestAgent());
        RunBusyTree(tree);

        var before = GC.GetAllocatedBytesForCurrentThread();
        RunBusyTree(tree);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }

    private static void RunBusyTree(BusyTree tree)
    {
        for (var i = 0; i < 100; i++)
        {
            tree.Start();

            for (var j = 0; j < 20; j++)
            {
                tree.Tick(0.1f);
            }

            tree.Stop();
        }
    }

    private static TestTree Create(TestAgent agent)
    {
        return new BehaviourTreeFactory().Create<TestTree, TestAgent>(agent);
    }

    private sealed class TestAgent
    {
        private Action? _ticked;
        private Action? _exited;
        private int _enterCount;
        private int _tickCount;
        private int _abortCount;
        private int _exitCount;

        public int EnterCount => _enterCount;
        public int TickCount => _tickCount;
        public int AbortCount => _abortCount;
        public int ExitCount => _exitCount;

        public void SetTicked(Action? ticked)
        {
            _ticked = ticked;
        }

        public void SetExited(Action? exited)
        {
            _exited = exited;
        }

        public void Enter()
        {
            _enterCount++;
        }

        public void Tick()
        {
            _tickCount++;
            _ticked?.Invoke();
        }

        public void Abort()
        {
            _abortCount++;
        }

        public void Exit()
        {
            _exitCount++;
            _exited?.Invoke();
        }
    }

    private sealed class RunningNode : BehaviourNode<TestAgent>
    {
        protected override void Enter(TestAgent context)
        {
            context.Enter();
        }

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            context.Tick();
            return NodeState.Running;
        }

        protected override void Abort(TestAgent context)
        {
            context.Abort();
        }

        protected override void Exit(TestAgent context)
        {
            context.Exit();
        }
    }

    private sealed class TestTree : BehaviourTree<TestAgent>
    {
        protected override void Build(NodeBuilder<TestAgent> root)
        {
            root.Add(new RunningNode());
        }
    }

    private sealed class BusyTree : BehaviourTree<TestAgent>
    {
        protected override void Build(NodeBuilder<TestAgent> root)
        {
            root.PrioritySelector(static selector => selector
                .Cooldown(0.5f, static cooldown => cooldown.Sequence(static sequence => sequence
                    .Condition(static agent => agent.TickCount % 2 == 0)
                    .Repeater(RepeatMode.FixedCount, static repeater => repeater.Condition(static _ => true), 2)))
                .Delayer(0.3f, static delayer => delayer.Parallel(ParallelPolicy.AnySuccess, static parallel => parallel
                    .Add(new RunningNode())
                    .Inverter(static inverter => inverter.Condition(static agent => agent.TickCount % 3 == 0)))));
        }
    }
}
