#if NET11_0_OR_GREATER
namespace DevOnBike.LeMonad.Tests
{
    public class ResultUnionTests
    {
        [Fact]
        public void AsUnion_Success_Yields_Success_Case()
        {
            Result<int, string> result = 42;

            var union = result.AsUnion();

            var value = union switch
            {
                Success<int> s => s.Value,
                Failure<string> => -1,
            };

            Assert.Equal(42, value);
        }

        [Fact]
        public void AsUnion_Failure_Yields_Failure_Case()
        {
            Result<int, string> result = "boom";

            var union = result.AsUnion();

            var error = union switch
            {
                Success<int> => "none",
                Failure<string> f => f.Error,
            };

            Assert.Equal("boom", error);
        }

        [Fact]
        public void AsUnion_On_Default_Result_Throws()
        {
            Result<int, string> result = default;

            Assert.Throws<InvalidOperationException>(() => result.AsUnion());
        }

        [Fact]
        public void ToResult_RoundTrips_Success()
        {
            Result<int, string> original = 7;

            var roundTripped = original.AsUnion().ToResult();

            Assert.True(roundTripped.IsSuccess);
            Assert.Equal(7, roundTripped.Value);
            Assert.Equal(original, roundTripped);
        }

        [Fact]
        public void ToResult_RoundTrips_Failure()
        {
            Result<int, string> original = "err";

            var roundTripped = original.AsUnion().ToResult();

            Assert.False(roundTripped.IsSuccess);
            Assert.Equal("err", roundTripped.Error);
            Assert.Equal(original, roundTripped);
        }

        [Fact]
        public void Union_Disambiguates_Same_Value_And_Error_Type()
        {
            // Result<string, string> cannot use implicit conversions (ambiguous),
            // but the union cases are distinct types.
            var success = Result<string, string>.Success("yes").AsUnion();
            var failure = Result<string, string>.Failure("no").AsUnion();

            Assert.True(success is Success<string>);
            Assert.True(failure is Failure<string>);
        }

        [Fact]
        public async Task AsUnionAsync_Awaits_And_Converts()
        {
            var task = Task.FromResult(Result<int, string>.Success(5));

            var union = await task.AsUnionAsync(CancellationToken.None);

            // Note: the union is a compiler-generated wrapper type, so reflection-based
            // Assert.IsType sees ResultUnion<,> - pattern matching is the way to inspect it.
            var value = union switch
            {
                Success<int> s => s.Value,
                Failure<string> => -1,
            };

            Assert.Equal(5, value);
        }
    }
}
#endif
