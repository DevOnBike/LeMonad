namespace DevOnBike.LeMonad.Tests
{
    public class ResultExtensionsTests
    {
        // Token do testów metod asynchronicznych
        private readonly CancellationToken _ct = CancellationToken.None;

        // Pomocnicze metody fabryczne dla Task<Result>
        private Task<Result<int, string>> TaskSuccess(int val)
            => Task.FromResult(Result<int, string>.Success(val));

        private Task<Result<int, string>> TaskFailure(string err)
            => Task.FromResult(Result<int, string>.Failure(err));

        private Task<Result<Unit, string>> TaskUnitFailure(string err)
            => Task.FromResult(Result<Unit, string>.Failure(err));

        // =======================================================================
        // 1. MAP ASYNC (MapAsync, MapErrorAsync)
        // =======================================================================

        [Fact]
        public async Task MapAsync_SyncMapper_Transforms_Success()
        {
            var task = TaskSuccess(10);
            var result = await task.MapAsync(x => x * 2, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(20, result.Value);
        }

        [Fact]
        public async Task MapAsync_SyncMapper_Propagates_Failure()
        {
            var task = TaskFailure("Error");
            var result = await task.MapAsync(x => x * 2, _ct);

            Assert.False(result.IsSuccess);
            Assert.Equal("Error", result.Error);
        }

        [Fact]
        public async Task MapAsync_AsyncMapper_Transforms_Success()
        {
            var task = TaskSuccess(10);
            // Testuje overload: Func<T, CT, Task<U>>
            var result = await task.MapAsync(async (x, ct) =>
            {
                await Task.Delay(1, ct);
                return x.ToString();
            }, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("10", result.Value);
        }

        [Fact]
        public async Task MapAsync_AsyncMapper_Propagates_Failure_And_Skips_Mapper()
        {
            var task = TaskFailure("Error");
            bool executed = false;

            var result = await task.MapAsync(async (x, ct) =>
            {
                executed = true;
                return await Task.FromResult(x.ToString());
            }, _ct);

            Assert.False(result.IsSuccess);
            Assert.Equal("Error", result.Error);
            Assert.False(executed);
        }

        [Fact]
        public async Task MapErrorAsync_Transforms_Failure()
        {
            var task = TaskFailure("Error");
            var result = await task.MapErrorAsync(e => $"New {e}", _ct);

            Assert.False(result.IsSuccess);
            Assert.Equal("New Error", result.Error);
        }

        [Fact]
        public async Task MapErrorAsync_Propagates_Success()
        {
            var task = TaskSuccess(10);
            var result = await task.MapErrorAsync(e => "New Error", _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value);
        }

        // =======================================================================
        // 2. BIND ASYNC (BindAsync)
        // =======================================================================

        [Fact]
        public async Task BindAsync_AsyncBinder_Chains_Success()
        {
            var task = TaskSuccess(5);

            var result = await task.BindAsync(async (x, ct) =>
            {
                await Task.Delay(1, ct);
                return Result<string, string>.Success($"Val: {x}");
            }, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Val: 5", result.Value);
        }

        [Fact]
        public async Task BindAsync_AsyncBinder_ShortCircuits_On_Input_Failure()
        {
            var task = TaskFailure("Input Fail");
            bool executed = false;

            var result = await task.BindAsync(async (x, ct) =>
            {
                executed = true;
                return Result<string, string>.Success("Skipped");
            }, _ct);

            Assert.False(result.IsSuccess);
            Assert.Equal("Input Fail", result.Error);
            Assert.False(executed);
        }

        [Fact]
        public async Task BindAsync_SyncBinder_Chains_Success()
        {
            var task = TaskSuccess(5);

            // Testuje overload: Func<T, Result<U, E>> (bez Task w binderze)
            var result = await task.BindAsync(x => Result<string, string>.Success($"Sync: {x}"), _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Sync: 5", result.Value);
        }

        // =======================================================================
        // 3. TAP & SIDE EFFECTS (Tap, TapAsync, HandleFailureAsync)
        // =======================================================================

        [Fact]
        public void Tap_Sync_Executes_On_Success()
        {
            Result<int, string> res = 10;
            int sideEffect = 0;

            res.Tap(x => sideEffect = x);

            Assert.Equal(10, sideEffect);
        }

        [Fact]
        public void Tap_Sync_Skips_On_Failure()
        {
            Result<int, string> res = "Err";
            bool executed = false;

            res.Tap(x => executed = true);

            Assert.False(executed);
        }

        [Fact]
        public void TapError_Sync_Executes_On_Failure()
        {
            Result<int, string> res = "Err";
            string log = "";

            res.TapError(e => log = e);

            Assert.Equal("Err", log);
        }

        [Fact]
        public void TapError_Sync_Skips_On_Success()
        {
            Result<int, string> res = 10;
            bool executed = false;

            res.TapError(e => executed = true);

            Assert.False(executed);
        }

        [Fact]
        public async Task TapErrorAsync_Executes_On_Failure()
        {
            var task = TaskFailure("Async Err");
            string log = "";

            await task.TapErrorAsync(e => log = e, _ct);

            Assert.Equal("Async Err", log);
        }

        [Fact]
        public async Task TapErrorAsync_Skips_On_Success()
        {
            var task = TaskSuccess(1);
            bool executed = false;

            await task.TapErrorAsync(e => executed = true, _ct);

            Assert.False(executed);
        }

        [Fact]
        public async Task TapAsync_Action_Executes_On_Success()
        {
            var task = TaskSuccess(10);
            int val = 0;

            // Overload: Action<T>
            await task.TapAsync(x => val = x, _ct);

            Assert.Equal(10, val);
        }

        [Fact]
        public async Task TapAsync_Func_Executes_On_Success()
        {
            var task = TaskSuccess(10);
            bool executed = false;

            // Overload: Func<T, CT, Task>
            await task.TapAsync(async (x, ct) =>
            {
                await Task.Delay(1, ct);
                executed = true;
            }, _ct);

            Assert.True(executed);
        }

        [Fact]
        public async Task TapAsync_Func_Skips_On_Failure()
        {
            var task = TaskFailure("Err");
            bool executed = false;

            await task.TapAsync(async (x, ct) => executed = true, _ct);

            Assert.False(executed);
        }

        [Fact]
        public async Task HandleFailureAsync_SyncAction_Executes()
        {
            var task = TaskUnitFailure("Fatal");
            string log = "";

            await task.HandleFailureAsync(e => log = e, _ct);

            Assert.Equal("Fatal", log);
        }

        [Fact]
        public async Task HandleFailureAsync_AsyncFunc_Executes()
        {
            var task = TaskUnitFailure("Fatal Async");
            string log = "";

            await task.HandleFailureAsync(async (e, ct) =>
            {
                await Task.Delay(1, ct);
                log = e;
            }, _ct);

            Assert.Equal("Fatal Async", log);
        }

        [Fact]
        public async Task HandleFailureAsync_Skips_On_Success()
        {
            var task = Task.FromResult(Result<Unit, string>.Success(Unit.Value));
            bool executed = false;

            await task.HandleFailureAsync(e => executed = true, _ct);

            Assert.False(executed);
        }

        // =======================================================================
        // 4. FACTORIES & ENSURE (Ensure, EnsureAsync, MatchAsync)
        // =======================================================================

        [Fact]
        public void Ensure_Extension_On_Value_Success()
        {
            int val = 10;
            var res = val.Ensure(x => x > 5, "Too low");

            Assert.True(res.IsSuccess);
            Assert.Equal(10, res.Value);
        }

        [Fact]
        public void Ensure_Extension_On_Value_Failure()
        {
            int val = 1;
            var res = val.Ensure(x => x > 5, "Too low");

            Assert.False(res.IsSuccess);
            Assert.Equal("Too low", res.Error);
        }

        [Fact]
        public void Ensure_On_Result_Success_Predicate_Met()
        {
            Result<int, string> res = 10;
            var ensured = res.Ensure(x => x > 5, "Error");

            Assert.True(ensured.IsSuccess);
        }

        [Fact]
        public void Ensure_On_Result_Success_Predicate_Failed()
        {
            Result<int, string> res = 1;
            var ensured = res.Ensure(x => x > 5, "Too low");

            Assert.False(ensured.IsSuccess);
            Assert.Equal("Too low", ensured.Error);
        }

        [Fact]
        public void Ensure_On_Result_Failure_ShortCircuits()
        {
            Result<int, string> res = "Initial";
            var ensured = res.Ensure(x => x > 5, "New Error");

            // Powinno zachować stary błąd, nie nadpisać go nowym
            Assert.False(ensured.IsSuccess);
            Assert.Equal("Initial", ensured.Error);
        }

        [Fact]
        public async Task EnsureAsync_Success_Predicate_Met()
        {
            var task = TaskSuccess(10);
            var ensured = await task.EnsureAsync(x => x > 5, "Err", _ct);

            Assert.True(ensured.IsSuccess);
        }

        [Fact]
        public async Task MatchAsync_Success()
        {
            var task = TaskSuccess(100);
            var res = await task.MatchAsync(s => s.ToString(), e => "Fail", _ct);

            Assert.Equal("100", res);
        }

        [Fact]
        public async Task MatchAsync_Failure()
        {
            var task = TaskFailure("Err");
            var res = await task.MatchAsync(s => "Success", e => e + "!", _ct);

            Assert.Equal("Err!", res);
        }

        // =======================================================================
        // 5. ENTRY POINTS (ToResultAsync)
        // =======================================================================

        [Fact]
        public async Task ToResultAsync_SyncMapper_Starts_Pipeline()
        {
            var task = Task.FromResult(10); // Task<int>

            var result = await task.ToResultAsync(x => Result<string, string>.Success(x.ToString()), _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("10", result.Value);
        }

        [Fact]
        public async Task ToResultAsync_AsyncMapper_Starts_Pipeline()
        {
            var task = Task.FromResult(10); // Task<int>

            var result = await task.ToResultAsync(async (x, ct) =>
            {
                await Task.Delay(1, ct);
                return Result<string, string>.Success(x.ToString());
            }, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("10", result.Value);
        }

        // =======================================================================
        // 6. SYNC RESULT -> ASYNC PIPELINE STARTERS
        // =======================================================================

        [Fact]
        public async Task MapAsync_On_Sync_Result_Transforms_Success()
        {
            Result<int, string> res = 10;

            var result = await res.MapAsync(async (x, ct) =>
            {
                await Task.Delay(1, ct);
                return x * 2;
            }, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(20, result.Value);
        }

        [Fact]
        public async Task MapAsync_On_Sync_Result_Skips_Mapper_On_Failure()
        {
            Result<int, string> res = "Err";
            bool executed = false;

            var result = await res.MapAsync((x, ct) =>
            {
                executed = true;
                return Task.FromResult(x * 2);
            }, _ct);

            Assert.False(result.IsSuccess);
            Assert.Equal("Err", result.Error);
            Assert.False(executed);
        }

        [Fact]
        public async Task BindAsync_On_Sync_Result_Chains_Success()
        {
            Result<int, string> res = 5;

            var result = await res.BindAsync(async (x, ct) =>
            {
                await Task.Delay(1, ct);
                return Result<string, string>.Success($"Val: {x}");
            }, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Val: 5", result.Value);
        }

        [Fact]
        public async Task BindAsync_On_Sync_Result_ShortCircuits_On_Failure()
        {
            Result<int, string> res = "Input Fail";
            bool executed = false;

            var result = await res.BindAsync((x, ct) =>
            {
                executed = true;
                return Task.FromResult(Result<string, string>.Success("Skipped"));
            }, _ct);

            Assert.False(result.IsSuccess);
            Assert.Equal("Input Fail", result.Error);
            Assert.False(executed);
        }

        // =======================================================================
        // 7. ASYNC OVERLOADS (MapErrorAsync, TapErrorAsync, EnsureAsync, MatchAsync)
        // =======================================================================

        [Fact]
        public async Task MapErrorAsync_AsyncMapper_Transforms_Failure()
        {
            var task = TaskFailure("Error");

            var result = await task.MapErrorAsync(async (e, ct) =>
            {
                await Task.Delay(1, ct);
                return $"New {e}";
            }, _ct);

            Assert.False(result.IsSuccess);
            Assert.Equal("New Error", result.Error);
        }

        [Fact]
        public async Task MapErrorAsync_AsyncMapper_Skips_On_Success()
        {
            var task = TaskSuccess(10);
            bool executed = false;

            var result = await task.MapErrorAsync((e, ct) =>
            {
                executed = true;
                return Task.FromResult("New Error");
            }, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value);
            Assert.False(executed);
        }

        [Fact]
        public async Task TapErrorAsync_AsyncAction_Executes_On_Failure()
        {
            var task = TaskFailure("Async Err");
            string log = "";

            await task.TapErrorAsync(async (e, ct) =>
            {
                await Task.Delay(1, ct);
                log = e;
            }, _ct);

            Assert.Equal("Async Err", log);
        }

        [Fact]
        public async Task TapErrorAsync_AsyncAction_Skips_On_Success()
        {
            var task = TaskSuccess(1);
            bool executed = false;

            await task.TapErrorAsync((e, ct) =>
            {
                executed = true;
                return Task.CompletedTask;
            }, _ct);

            Assert.False(executed);
        }

        [Fact]
        public async Task EnsureAsync_AsyncPredicate_Met()
        {
            var task = TaskSuccess(10);

            var ensured = await task.EnsureAsync(async (x, ct) =>
            {
                await Task.Delay(1, ct);
                return x > 5;
            }, "Too low", _ct);

            Assert.True(ensured.IsSuccess);
        }

        [Fact]
        public async Task EnsureAsync_AsyncPredicate_Failed()
        {
            var task = TaskSuccess(1);

            var ensured = await task.EnsureAsync(
                (x, ct) => Task.FromResult(x > 5), "Too low", _ct);

            Assert.False(ensured.IsSuccess);
            Assert.Equal("Too low", ensured.Error);
        }

        [Fact]
        public async Task EnsureAsync_AsyncPredicate_ShortCircuits_On_Failure()
        {
            var task = TaskFailure("Initial");
            bool executed = false;

            var ensured = await task.EnsureAsync((x, ct) =>
            {
                executed = true;
                return Task.FromResult(true);
            }, "New Error", _ct);

            Assert.False(ensured.IsSuccess);
            Assert.Equal("Initial", ensured.Error);
            Assert.False(executed);
        }

        [Fact]
        public async Task MatchAsync_AsyncHandlers_Success()
        {
            var task = TaskSuccess(100);

            var res = await task.MatchAsync(
                async (s, ct) =>
                {
                    await Task.Delay(1, ct);
                    return s.ToString();
                },
                (e, ct) => Task.FromResult("Fail"),
                _ct);

            Assert.Equal("100", res);
        }

        [Fact]
        public async Task MatchAsync_AsyncHandlers_Failure()
        {
            var task = TaskFailure("Err");

            var res = await task.MatchAsync(
                (s, ct) => Task.FromResult("Success"),
                (e, ct) => Task.FromResult(e + "!"),
                _ct);

            Assert.Equal("Err!", res);
        }

        // =======================================================================
        // 8. COMBINE
        // =======================================================================

        [Fact]
        public void Combine_All_Success_Returns_All_Values()
        {
            var results = new[]
            {
                Result<int, string>.Success(1),
                Result<int, string>.Success(2),
                Result<int, string>.Success(3),
            };

            var combined = results.Combine();

            Assert.True(combined.IsSuccess);
            Assert.Equal(new[] { 1, 2, 3 }, combined.Value);
        }

        [Fact]
        public void Combine_Collects_All_Errors()
        {
            var results = new[]
            {
                Result<int, string>.Success(1),
                Result<int, string>.Failure("Err A"),
                Result<int, string>.Failure("Err B"),
            };

            var combined = results.Combine();

            Assert.False(combined.IsSuccess);
            Assert.Equal(new[] { "Err A", "Err B" }, combined.Error);
        }

        [Fact]
        public void Combine_Empty_Sequence_Is_Success()
        {
            var combined = Array.Empty<Result<int, string>>().Combine();

            Assert.True(combined.IsSuccess);
            Assert.Empty(combined.Value);
        }

        // =======================================================================
        // 9. RECOVERY (Compensate, OrElse)
        // =======================================================================

        [Fact]
        public void Compensate_Recovers_Failure_To_Success()
        {
            Result<int, string> res = "transient error";

            var recovered = res.Compensate(e => Result<int, string>.Success(0));

            Assert.True(recovered.IsSuccess);
            Assert.Equal(0, recovered.Value);
        }

        [Fact]
        public void Compensate_Can_ReFail_With_New_Error_Type()
        {
            Result<int, string> res = "not found";

            var mapped = res.Compensate(e => Result<int, int>.Failure(404));

            Assert.False(mapped.IsSuccess);
            Assert.Equal(404, mapped.Error);
        }

        [Fact]
        public void Compensate_Skips_Compensator_On_Success()
        {
            Result<int, string> res = 10;
            bool executed = false;

            var result = res.Compensate(e =>
            {
                executed = true;
                return Result<int, string>.Success(0);
            });

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value);
            Assert.False(executed);
        }

        [Fact]
        public async Task CompensateAsync_SyncCompensator_Recovers()
        {
            var task = TaskFailure("boom");

            var result = await task.CompensateAsync(e => Result<int, string>.Success(-1), _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(-1, result.Value);
        }

        [Fact]
        public async Task CompensateAsync_AsyncCompensator_Recovers()
        {
            var task = TaskFailure("boom");

            var result = await task.CompensateAsync(async (e, ct) =>
            {
                await Task.Delay(1, ct);
                return Result<int, string>.Success(99);
            }, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(99, result.Value);
        }

        [Fact]
        public async Task CompensateAsync_AsyncCompensator_Skips_On_Success()
        {
            var task = TaskSuccess(10);
            bool executed = false;

            var result = await task.CompensateAsync((e, ct) =>
            {
                executed = true;
                return Task.FromResult(Result<int, string>.Success(0));
            }, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value);
            Assert.False(executed);
        }

        [Fact]
        public void OrElse_Value_Replaces_Failure()
        {
            Result<int, string> res = "err";

            var result = res.OrElse(42);

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
        }

        [Fact]
        public void OrElse_Passes_Success_Through()
        {
            Result<int, string> res = 10;

            var result = res.OrElse(42);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value);
        }

        [Fact]
        public void OrElse_Factory_Receives_Error_And_Skips_On_Success()
        {
            Result<int, string> failure = "err";
            Result<int, string> success = 10;
            string? seenError = null;
            bool calledOnSuccess = false;

            var recovered = failure.OrElse(e =>
            {
                seenError = e;
                return -1;
            });

            var untouched = success.OrElse(e =>
            {
                calledOnSuccess = true;
                return -1;
            });

            Assert.Equal(-1, recovered.Value);
            Assert.Equal("err", seenError);
            Assert.Equal(10, untouched.Value);
            Assert.False(calledOnSuccess);
        }

        [Fact]
        public async Task OrElseAsync_Replaces_Failure()
        {
            var task = TaskFailure("err");

            var result = await task.OrElseAsync(7, _ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(7, result.Value);
        }

        // =======================================================================
        // 10. SWITCH ASYNC & TO UNIT
        // =======================================================================

        [Fact]
        public async Task SwitchAsync_SyncActions_Executes_OnSuccess()
        {
            var task = TaskSuccess(10);
            int seen = 0;
            bool failureCalled = false;

            await task.SwitchAsync(v => seen = v, e => failureCalled = true, _ct);

            Assert.Equal(10, seen);
            Assert.False(failureCalled);
        }

        [Fact]
        public async Task SwitchAsync_SyncActions_Executes_OnFailure()
        {
            var task = TaskFailure("err");
            bool successCalled = false;
            string? seen = null;

            await task.SwitchAsync(v => successCalled = true, e => seen = e, _ct);

            Assert.False(successCalled);
            Assert.Equal("err", seen);
        }

        [Fact]
        public async Task SwitchAsync_AsyncHandlers_Executes_OnSuccess()
        {
            var task = TaskSuccess(10);
            int seen = 0;

            await task.SwitchAsync(
                async (v, ct) =>
                {
                    await Task.Delay(1, ct);
                    seen = v;
                },
                (e, ct) => Task.CompletedTask,
                _ct);

            Assert.Equal(10, seen);
        }

        [Fact]
        public async Task SwitchAsync_AsyncHandlers_Executes_OnFailure()
        {
            var task = TaskFailure("err");
            string? seen = null;

            await task.SwitchAsync(
                (v, ct) => Task.CompletedTask,
                async (e, ct) =>
                {
                    await Task.Delay(1, ct);
                    seen = e;
                },
                _ct);

            Assert.Equal("err", seen);
        }

        [Fact]
        public void ToUnit_Discards_Value_On_Success()
        {
            Result<int, string> res = 10;

            var unit = res.ToUnit();

            Assert.True(unit.IsSuccess);
            Assert.Equal(Unit.Value, unit.Value);
        }

        [Fact]
        public void ToUnit_Propagates_Error()
        {
            Result<int, string> res = "err";

            var unit = res.ToUnit();

            Assert.False(unit.IsSuccess);
            Assert.Equal("err", unit.Error);
        }

        [Fact]
        public async Task ToUnitAsync_Feeds_HandleFailureAsync()
        {
            var task = TaskFailure("fatal");
            string? seen = null;

            await task.ToUnitAsync(_ct).HandleFailureAsync(e => seen = e, _ct);

            Assert.Equal("fatal", seen);
        }

        // =======================================================================
        // 11. DEFAULT (UNINITIALIZED) RESULTS (WithDefaultError, Tap with factory)
        // =======================================================================

        [Fact]
        public void WithDefaultError_Replaces_Uninitialized_With_Failure()
        {
            Result<int, string> result = default;

            var normalized = result.WithDefaultError(static () => "uninitialized");

            Assert.False(normalized.IsSuccess);
            Assert.Equal("uninitialized", normalized.Error);
        }

        [Fact]
        public void WithDefaultError_Preserves_Success_And_Failure()
        {
            var success = Result<int, string>.Success(1).WithDefaultError(static () => "x");
            var failure = Result<int, string>.Failure("boom").WithDefaultError(static () => "x");

            Assert.Equal(1, success.Value);
            Assert.Equal("boom", failure.Error);
        }

        [Fact]
        public void WithDefaultError_Preserves_Explicit_Default_Valued_Error()
        {
            var failure = Result<int, int>.Failure(0).WithDefaultError(static () => 42);

            Assert.Equal(0, failure.Error);
        }

        [Fact]
        public async Task WithDefaultErrorAsync_Normalizes_Awaited_Default()
        {
            var task = Task.FromResult(default(Result<int, string>));

            var normalized = await task.WithDefaultErrorAsync(static () => "uninitialized", _ct);

            Assert.Equal("uninitialized", normalized.Error);
        }

        [Fact]
        public void Tap_On_Uninitialized_Result_Throws()
        {
            Result<int, string> result = default;

            Assert.Throws<InvalidOperationException>(() => result.Tap(_ => { }));
        }

        [Fact]
        public void Tap_With_Factory_Normalizes_And_Skips_Action()
        {
            Result<int, string> result = default;
            var executed = false;

            var tapped = result.Tap(_ => executed = true, static () => "uninitialized");

            Assert.False(executed);
            Assert.Equal("uninitialized", tapped.Error);
        }

        [Fact]
        public async Task TapAsync_With_Factory_Normalizes_And_Skips_Action()
        {
            var task = Task.FromResult(default(Result<int, string>));
            var executed = false;

            var tapped = await task.TapAsync(_ => executed = true, static () => "uninitialized", _ct);

            Assert.False(executed);
            Assert.Equal("uninitialized", tapped.Error);
        }

        [Fact]
        public async Task TapAsync_With_Factory_Runs_Async_Action_On_Success()
        {
            var task = TaskSuccess(5);
            var seen = 0;

            var tapped = await task.TapAsync(
                (v, _) => { seen = v; return Task.CompletedTask; },
                static () => "uninitialized",
                _ct);

            Assert.Equal(5, seen);
            Assert.Equal(5, tapped.Value);
        }

        // =======================================================================
        // 12. THROWIFFAILURE
        // =======================================================================

        [Fact]
        public void ThrowIfFailure_Returns_Value_On_Success()
        {
            var result = Result<int, Exception>.Success(7);

            Assert.Equal(7, result.ThrowIfFailure());
        }

        [Fact]
        public void ThrowIfFailure_Throws_Stored_Exception()
        {
            var original = new ArgumentException("bad");
            var result = Result<int, ArgumentException>.Failure(original);

            var thrown = Assert.Throws<ArgumentException>(() => result.ThrowIfFailure());

            Assert.Same(original, thrown);
        }

        [Fact]
        public void ThrowIfFailure_On_Uninitialized_Result_Throws_InvalidOperation()
        {
            Result<int, Exception> result = default;

            Assert.Throws<InvalidOperationException>(() => result.ThrowIfFailure());
        }

        // =======================================================================
        // 13. TORESULT (NULL LIFTING)
        // =======================================================================

        [Fact]
        public void ToResult_Reference_Null_Is_Failure()
        {
            string? value = null;

            var result = value.ToResult("missing");

            Assert.Equal("missing", result.Error);
        }

        [Fact]
        public void ToResult_Reference_Value_Is_Success()
        {
            string? value = "hit";

            var result = value.ToResult("missing");

            Assert.Equal("hit", result.Value);
        }

        [Fact]
        public void ToResult_Reference_Factory_Runs_Only_For_Null()
        {
            string? present = "hit";
            string? missing = null;
            var calls = 0;

            var ok = present.ToResult(() => { calls++; return "missing"; });
            var bad = missing.ToResult(() => { calls++; return "missing"; });

            Assert.True(ok.IsSuccess);
            Assert.Equal("missing", bad.Error);
            Assert.Equal(1, calls);
        }

        [Fact]
        public void ToResult_Nullable_Struct_Unwraps_Or_Fails()
        {
            int? present = 3;
            int? missing = null;

            Assert.Equal(3, present.ToResult("missing").Value);
            Assert.Equal("missing", missing.ToResult("missing").Error);
        }

        // =======================================================================
        // 14. COMBINE WITH AGGREGATION
        // =======================================================================

        [Fact]
        public void Combine_Aggregate_Folds_All_Errors_Into_One()
        {
            var results = new[]
            {
                Result<int, string>.Success(1),
                Result<int, string>.Failure("a"),
                Result<int, string>.Failure("b"),
            };

            var combined = results.Combine(errors => string.Join(";", errors));

            Assert.Equal("a;b", combined.Error);
        }

        [Fact]
        public void Combine_Aggregate_Skips_Aggregation_On_Success()
        {
            var results = new[]
            {
                Result<int, string>.Success(1),
                Result<int, string>.Success(2),
            };

            var aggregated = false;
            var combined = results.Combine(errors => { aggregated = true; return "x"; });

            Assert.True(combined.IsSuccess);
            Assert.Equal(new[] { 1, 2 }, combined.Value);
            Assert.False(aggregated);
        }

        // =======================================================================
        // 15. CANCELLABLE WAITING (allowCancelWaitCallback)
        // =======================================================================

        [Fact]
        public async Task MapAsync_AllowCancelWait_Stops_Waiting_For_Callback()
        {
            using var cts = new CancellationTokenSource();
            var task = TaskSuccess(1);
            var hang = new TaskCompletionSource<int>();

            var pipeline = task.MapAsync(
                (_, _) => hang.Task,
                allowCancelWaitCallback: true,
                token: cts.Token);

            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pipeline);
        }

        [Fact]
        public async Task MapAsync_Default_Awaits_Callback_To_Completion()
        {
            using var cts = new CancellationTokenSource();
            var task = TaskSuccess(1);
            var slow = new TaskCompletionSource<int>();

            var pipeline = task.MapAsync((_, _) => slow.Task, cts.Token);

            cts.Cancel();
            slow.SetResult(42);

            var result = await pipeline;

            Assert.Equal(42, result.Value);
        }

        [Fact]
        public async Task MapAsync_Precanceled_Token_Prevents_Callback()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var executed = false;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                TaskSuccess(1).MapAsync(
                    (_, _) => { executed = true; return Task.FromResult(2); },
                    cts.Token));

            Assert.False(executed);
        }
    }
}