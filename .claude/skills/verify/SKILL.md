---
name: verify
description: Build the LeMonad solution in Release and run the xUnit tests on both target frameworks, then report the result. Use before you say a change is done, or when the user asks to build, test or check the solution.
argument-hint: "[test filter]"
allowed-tools: Bash(dotnet restore *), Bash(dotnet build *), Bash(dotnet test *), Bash(dotnet pack *), PowerShell(dotnet restore *), PowerShell(dotnet build *), PowerShell(dotnet test *), PowerShell(dotnet pack *)
---

# Verify the solution

Run from the repository root. Use the Release configuration: `TreatWarningsAsErrors` is on, so a clean run
means zero warnings too.

## Steps

1. Build:

   ```powershell
   dotnet build LeMonad.sln -c Release --nologo
   ```

   Any warning is an error here. `CS1570` means a malformed XML doc comment (usually generic syntax such
   as `Task<T>` inside a `///` summary) — correct the comment, do not suppress the warning.

2. Run the tests against that build:

   ```powershell
   dotnet test LeMonad.sln -c Release --no-build --nologo
   ```

   With an argument, run only the matching tests:

   ```powershell
   dotnet test LeMonad.sln -c Release --no-build --nologo --filter "FullyQualifiedName~$ARGUMENTS"
   ```

3. Read the summary line of **each** target framework. The suite runs twice: `net10.0` and `net11.0`, and
   `net11.0` has more tests (the union bridge). Both must say `Passed!`. A piped command hides the exit
   code of `dotnet`: trust the `Passed!` / `Failed!` lines, not the exit code of the pipeline.

4. When the change touches packaging (csproj, README, version), also pack:

   ```powershell
   dotnet pack Sources/Main/Main.csproj -c Release --nologo
   ```

5. Report: build result, the test counts of both frameworks (passed, failed, skipped), and the nupkg path
   when you packed. For each failed test give its name and the assertion or exception message. Separate
   failures caused by the current change from failures that exist without it. Do not describe a run with
   failures as successful.

## Notes

- The benchmarks (`Benchmarks/`) build with the solution but do not run here. Run them only when the task
  is about performance: `dotnet run -c Release --project Benchmarks` (minutes, not seconds).
- The working tree may hold the owner's uncommitted experiments. A build failure in a file you did not
  change and that no task mentions: stop and report it, do not "fix" the owner's file.
