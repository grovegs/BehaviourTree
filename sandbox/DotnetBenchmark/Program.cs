using BenchmarkDotNet.Running;

namespace DotnetBenchmark;

public class Program
{
    public static void Main(string[] args)
    {
        _ = BenchmarkRunner.Run<Benchmark>(args: args);
    }
}
