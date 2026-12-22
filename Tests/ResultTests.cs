// Upewnij się, że ten namespace pasuje do Twojej struktury projektu w repozytorium LeMonad
namespace DevOnBike.LeMonad.Tests
{
    public class ResultTests
    {
        // Pomocnicze rekordy do testów
        public record Val(int Id);
        public record Err(string Code);

        // =======================================================================
        // 1. STATE & PROPERTIES
        // =======================================================================

        [Fact]
        public void Success_Factory_Creates_Valid_State()
        {
            var val = new Val(1);
            var result = Result<Val, Err>.Success(val);

            Assert.True(result.IsSuccess);
            Assert.Equal(val, result.Value);
        }

        [Fact]
        public void Failure_Factory_Creates_Valid_State()
        {
            var err = new Err("FAIL");
            var result = Result<Val, Err>.Failure(err);

            Assert.False(result.IsSuccess);
            Assert.Equal(err, result.Error);
        }

        [Fact]
        public void Implicit_Operator_From_Value_Creates_Success()
        {
            Result<int, string> result = 100;
            Assert.True(result.IsSuccess);
            Assert.Equal(100, result.Value);
        }

        [Fact]
        public void Implicit_Operator_From_Error_Creates_Failure()
        {
            Result<int, string> result = "Error";
            Assert.False(result.IsSuccess);
            Assert.Equal("Error", result.Error);
        }

        // =======================================================================
        // 2. GUARD CLAUSES / EXCEPTIONS (UPDATED TO ENGLISH MESSAGES)
        // =======================================================================

        [Fact]
        public void Accessing_Value_On_Failure_Throws_InvalidOperationException()
        {
            var result = Result<Val, Err>.Failure(new Err("oops"));

            var ex = Assert.Throws<InvalidOperationException>(() => result.Value);

            // FIX: Updated to match English message in Result.cs
            Assert.Contains("Cannot access the Value of a Failure result", ex.Message);
        }

        [Fact]
        public void Accessing_Error_On_Success_Throws_InvalidOperationException()
        {
            var result = Result<Val, Err>.Success(new Val(1));

            var ex = Assert.Throws<InvalidOperationException>(() => result.Error);

            // FIX: Updated to match English message in Result.cs
            Assert.Contains("Cannot access the Error of a Success result", ex.Message);
        }

        [Fact]
        public void Accessing_Error_On_Default_Struct_Throws_InvalidOperationException()
        {
            Result<Val, Err> result = default;

            Assert.False(result.IsSuccess);

            var ex = Assert.Throws<InvalidOperationException>(() => result.Error);

            // FIX: Updated to match English message in Result.cs
            Assert.Contains("Result is in a 'default' state", ex.Message);
        }

        [Fact]
        public void Accessing_Error_On_Default_Struct_With_ValueType_Error_Throws()
        {
            // Regression: with a value-type TError the old 'is not null' guard
            // silently returned default(TError) instead of throwing.
            Result<int, int> result = default;

            Assert.False(result.IsSuccess);

            var ex = Assert.Throws<InvalidOperationException>(() => result.Error);

            Assert.Contains("Result is in a 'default' state", ex.Message);
        }

        [Fact]
        public void Explicit_Failure_With_Default_ValueType_Error_Is_Accessible()
        {
            var result = Result<int, int>.Failure(0);

            Assert.False(result.IsSuccess);
            Assert.Equal(0, result.Error);
        }

        // =======================================================================
        // 3. FUNCTIONAL CORE METHODS
        // =======================================================================

        [Fact]
        public void Match_Executes_OnSuccess_When_Success()
        {
            Result<int, string> result = 10;
            var output = result.Match(
                onSuccess: v => v * 2,
                onFailure: e => -1
            );
            Assert.Equal(20, output);
        }

        [Fact]
        public void Match_Executes_OnFailure_When_Failure()
        {
            Result<int, string> result = "error";
            var output = result.Match(
                onSuccess: v => "Success",
                onFailure: e => $"Failed: {e}"
            );
            Assert.Equal("Failed: error", output);
        }

        [Fact]
        public void Switch_Executes_OnSuccess_When_Success()
        {
            Result<int, string> result = 10;
            bool successCalled = false;
            bool failureCalled = false;

            result.Switch(
                onSuccess: v => successCalled = true,
                onFailure: e => failureCalled = true
            );

            Assert.True(successCalled);
            Assert.False(failureCalled);
        }

        [Fact]
        public void Switch_Executes_OnFailure_When_Failure()
        {
            Result<int, string> result = "error";
            bool successCalled = false;
            bool failureCalled = false;

            result.Switch(
                onSuccess: v => successCalled = true,
                onFailure: e => failureCalled = true
            );

            Assert.False(successCalled);
            Assert.True(failureCalled);
        }

        // =======================================================================
        // 4. MAP & BIND
        // =======================================================================

        [Fact]
        public void Map_Transforms_Value_On_Success()
        {
            Result<int, string> result = 5;
            var mapped = result.Map(x => x.ToString());

            Assert.True(mapped.IsSuccess);
            Assert.Equal("5", mapped.Value);
        }

        [Fact]
        public void Map_Propagates_Error_On_Failure()
        {
            Result<int, string> result = "Original Error";
            var mapped = result.Map(x => x * 2);

            Assert.False(mapped.IsSuccess);
            Assert.Equal("Original Error", mapped.Error);
        }

        [Fact]
        public void MapError_Transforms_Error_On_Failure()
        {
            Result<int, int> result = Result<int, int>.Failure(404);
            var mapped = result.MapError(code => $"Error code: {code}");

            Assert.False(mapped.IsSuccess);
            Assert.Equal("Error code: 404", mapped.Error);
        }

        [Fact]
        public void MapError_Propagates_Value_On_Success()
        {
            Result<int, int> result = Result<int, int>.Success(200);
            var mapped = result.MapError(code => $"Error: {code}");

            Assert.True(mapped.IsSuccess);
            Assert.Equal(200, mapped.Value);
        }

        [Fact]
        public void Bind_Executes_Binder_On_Success()
        {
            Result<int, string> result = 10;

            var bound = result.Bind(x => Result<string, string>.Success($"Val: {x}"));

            Assert.True(bound.IsSuccess);
            Assert.Equal("Val: 10", bound.Value);
        }

        [Fact]
        public void Bind_Propagates_Error_From_Binder()
        {
            Result<int, string> result = 10;

            var bound = result.Bind(x => Result<string, string>.Failure("New Error"));

            Assert.False(bound.IsSuccess);
            Assert.Equal("New Error", bound.Error);
        }

        [Fact]
        public void Bind_Short_Circuits_On_Initial_Failure()
        {
            Result<int, string> result = "Initial Error";
            bool binderExecuted = false;

            var bound = result.Bind(x =>
            {
                binderExecuted = true;
                return Result<string, string>.Success("Should not happen");
            });

            Assert.False(bound.IsSuccess);
            Assert.Equal("Initial Error", bound.Error);
            Assert.False(binderExecuted);
        }

        // =======================================================================
        // 5. LINQ QUERY SYNTAX
        // =======================================================================

        [Fact]
        public void Select_Works_Like_Map()
        {
            Result<int, string> result = 10;
            var selected = result.Select(x => x * 2);

            Assert.True(selected.IsSuccess);
            Assert.Equal(20, selected.Value);
        }

        [Fact]
        public void SelectMany_Happy_Path()
        {
            Result<int, string> r1 = 10;
            Result<int, string> r2 = 20;

            var query = r1.SelectMany(
                binder: x => r2,
                projector: (x, y) => x + y
            );

            Assert.True(query.IsSuccess);
            Assert.Equal(30, query.Value);
        }

        [Fact]
        public void SelectMany_Fails_When_First_Result_Is_Failure()
        {
            Result<int, string> r1 = "Error 1";

            bool binderCalled = false;

            var query = r1.SelectMany(
                binder: x => { binderCalled = true; return Result<int, string>.Success(1); },
                projector: (x, y) => x + y
            );

            Assert.False(query.IsSuccess);
            Assert.Equal("Error 1", query.Error);
            Assert.False(binderCalled);
        }

        [Fact]
        public void SelectMany_Fails_When_Binder_Returns_Failure()
        {
            Result<int, string> r1 = 10;
            Result<int, string> r2 = "Error 2";

            bool projectorCalled = false;

            var query = r1.SelectMany(
                binder: x => r2,
                projector: (x, y) => { projectorCalled = true; return x + y; }
            );

            Assert.False(query.IsSuccess);
            Assert.Equal("Error 2", query.Error);
            Assert.False(projectorCalled);
        }

        // =======================================================================
        // 6. EXCEPTION-FREE ACCESS (TryGetValue, TryGetError, GetValueOrDefault)
        // =======================================================================

        [Fact]
        public void TryGetValue_Returns_True_And_Value_On_Success()
        {
            Result<int, string> result = 42;

            Assert.True(result.TryGetValue(out var value));
            Assert.Equal(42, value);
        }

        [Fact]
        public void TryGetValue_Returns_False_On_Failure()
        {
            Result<int, string> result = "err";

            Assert.False(result.TryGetValue(out _));
        }

        [Fact]
        public void TryGetError_Returns_True_And_Error_On_Failure()
        {
            Result<int, string> result = "err";

            Assert.True(result.TryGetError(out var error));
            Assert.Equal("err", error);
        }

        [Fact]
        public void TryGetError_Returns_False_On_Success()
        {
            Result<int, string> result = 42;

            Assert.False(result.TryGetError(out _));
        }

        [Fact]
        public void TryGetError_Returns_False_On_Default_Struct()
        {
            Result<int, string> result = default;

            Assert.False(result.TryGetError(out _));
        }

        [Fact]
        public void GetValueOrDefault_Returns_Value_On_Success()
        {
            Result<int, string> result = 42;

            Assert.Equal(42, result.GetValueOrDefault());
            Assert.Equal(42, result.GetValueOrDefault(7));
        }

        [Fact]
        public void GetValueOrDefault_Returns_Default_Or_Fallback_On_Failure()
        {
            Result<int, string> result = "err";

            Assert.Equal(0, result.GetValueOrDefault());
            Assert.Equal(7, result.GetValueOrDefault(7));
        }

        // =======================================================================
        // 7. TRY (Exception bridge)
        // =======================================================================

        [Fact]
        public void Try_Returns_Success_When_No_Exception()
        {
            var result = Result.Try(() => 42);

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
        }

        [Fact]
        public void Try_Captures_Exception_As_Failure()
        {
            var result = Result.Try<int>(() => throw new InvalidOperationException("boom"));

            Assert.False(result.IsSuccess);
            Assert.IsType<InvalidOperationException>(result.Error);
            Assert.Equal("boom", result.Error.Message);
        }

        [Fact]
        public async Task TryAsync_Returns_Success_When_No_Exception()
        {
            var result = await Result.TryAsync(async ct =>
            {
                await Task.Delay(1, ct);
                return 42;
            }, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
        }

        [Fact]
        public async Task TryAsync_Captures_Exception_As_Failure()
        {
            var result = await Result.TryAsync<int>(
                ct => throw new ArgumentException("bad"), CancellationToken.None);

            Assert.False(result.IsSuccess);
            Assert.IsType<ArgumentException>(result.Error);
        }

        [Fact]
        public async Task TryAsync_Propagates_Cancellation()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                Result.TryAsync(async ct =>
                {
                    ct.ThrowIfCancellationRequested();
                    return await Task.FromResult(1);
                }, cts.Token));
        }

        [Fact]
        public async Task TryAsync_Precanceled_Token_Prevents_Invocation()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var executed = false;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                Result.TryAsync(ct => { executed = true; return Task.FromResult(1); }, cts.Token));

            Assert.False(executed);
        }

        [Fact]
        public async Task TryAsync_Captures_Cancellation_Not_From_Token_As_Failure()
        {
            // e.g. an HttpClient timeout throws OperationCanceledException while our token is not canceled
            var result = await Result.TryAsync<int>(
                _ => throw new OperationCanceledException("timeout"), CancellationToken.None);

            Assert.False(result.IsSuccess);
            Assert.IsType<OperationCanceledException>(result.Error, exactMatch: false);
        }

        [Fact]
        public async Task TryAsync_AllowCancelWait_Stops_Waiting_For_Function()
        {
            using var cts = new CancellationTokenSource();
            var hang = new TaskCompletionSource<int>();

            var pending = Result.TryAsync(_ => hang.Task, allowCancelWaitCallback: true, token: cts.Token);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        }

        [Fact]
        public void Try_Action_Success_Returns_Unit()
        {
            var executed = false;

            var result = Result.Try(() => { executed = true; });

            Assert.True(executed);
            Assert.True(result.IsSuccess);
            Assert.Equal(Unit.Value, result.Value);
        }

        [Fact]
        public void Try_Action_Captures_Exception_As_Failure()
        {
            var result = Result.Try(() => throw new InvalidOperationException("boom"));

            Assert.False(result.IsSuccess);
            Assert.IsType<InvalidOperationException>(result.Error);
        }

        [Fact]
        public async Task TryAsync_Void_Success_Returns_Unit()
        {
            var executed = false;

            var result = await Result.TryAsync(
                ct => { executed = true; return Task.CompletedTask; }, CancellationToken.None);

            Assert.True(executed);
            Assert.True(result.IsSuccess);
            Assert.Equal(Unit.Value, result.Value);
        }

        [Fact]
        public async Task TryAsync_Void_Captures_Exception_As_Failure()
        {
            var result = await Result.TryAsync(
                ct => Task.FromException(new ArgumentException("bad")), CancellationToken.None);

            Assert.False(result.IsSuccess);
            Assert.IsType<ArgumentException>(result.Error);
        }

        [Fact]
        public async Task TryAsync_Void_Precanceled_Token_Prevents_Invocation()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var executed = false;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                Result.TryAsync(ct => { executed = true; return Task.CompletedTask; }, cts.Token));

            Assert.False(executed);
        }

        [Fact]
        public async Task TryAsync_Void_AllowCancelWait_Stops_Waiting_For_Function()
        {
            using var cts = new CancellationTokenSource();
            var hang = new TaskCompletionSource();

            var pending = Result.TryAsync(_ => hang.Task, allowCancelWaitCallback: true, token: cts.Token);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        }

        // =======================================================================
        // 8. NON-GENERIC HELPERS AND TEXT REPRESENTATION
        // =======================================================================

        [Fact]
        public void Success_Unit_Shorthand_Creates_Successful_Unit_Result()
        {
            var result = Result.Success<string>();

            Assert.True(result.IsSuccess);
            Assert.Equal(Unit.Value, result.Value);
        }

        [Fact]
        public void ToString_Describes_All_States_Without_Throwing()
        {
            var success = Result<int, string>.Success(42);
            var failure = Result<int, string>.Failure("boom");
            Result<int, string> uninitialized = default;

            Assert.Equal("Success(42)", success.ToString());
            Assert.Equal("Failure(boom)", failure.ToString());
            Assert.Equal("Default (uninitialized)", uninitialized.ToString());
        }

        [Fact]
        public void Error_On_Uninitialized_Result_Throws_With_Guidance()
        {
            Result<int, string> result = default;

            var ex = Assert.Throws<InvalidOperationException>(() => result.Error);

            Assert.Contains("default", ex.Message);
        }
    }
}