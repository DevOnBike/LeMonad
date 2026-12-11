using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using DevOnBike.LeMonad;
using DevOnBike.LeMonad.Benchmarks;

BenchmarkRunner.Run<ResultBenchmarks>();

namespace DevOnBike.LeMonad.Benchmarks
{
    /// <summary>
    /// Backs the README's zero-allocation claim: the Result pipelines should show 0 B allocated
    /// (static lambdas are cached by the compiler), in contrast to the exception-based baseline.
    /// Run with: dotnet run -c Release --project Benchmarks
    /// </summary>
    [MemoryDiagnoser]
    public class ResultBenchmarks
    {
        private const string Error = "error";

        [Benchmark(Baseline = true)]
        public int SuccessPipeline()
        {
            Result<int, string> result = 21;

            return result
                .Ensure(static x => x > 0, Error)
                .Map(static x => x * 2)
                .Bind(static x => Result<int, string>.Success(x + 1))
                .Match(static v => v, static _ => -1);
        }

        [Benchmark]
        public int FailurePipeline()
        {
            Result<int, string> result = Error;

            return result
                .Ensure(static x => x > 0, Error)
                .Map(static x => x * 2)
                .Bind(static x => Result<int, string>.Success(x + 1))
                .Match(static v => v, static _ => -1);
        }

        [Benchmark]
        public int RecoveryPipeline()
        {
            Result<int, string> result = Error;

            return result
                .Compensate(static _ => Result<int, string>.Success(0))
                .OrElse(-1)
                .GetValueOrDefault();
        }

        [Benchmark]
        public int ExceptionBaseline()
        {
            try
            {
                return AlwaysThrows();
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        [Benchmark]
        public bool TryGetValue()
        {
            Result<int, string> result = 21;

            return result.TryGetValue(out _);
        }

        private static int AlwaysThrows()
        {
            throw new InvalidOperationException(Error);
        }
    }
}
