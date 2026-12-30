# AGENTS.md

How a coding agent works in this repository. Read it before each task.

**Working code only. Finish the task. Code that looks correct is not yet correct.**

- `CLAUDE.md` says what the project is: commands, layout, conventions, CI and the release flow. Read it too.
  This file does not repeat it.
- `REVIEW.md` says what a review reports. Use it to check your own change.
- The word of the owner in the session wins over this file.

Claude Code loads this file through the import in `CLAUDE.md`, and the files of `.claude/rules/` by path. Any
other tool reads the matching file itself before it changes code:

| You change | Read first |
|---|---|
| `Sources/Main/**` | `.claude/rules/library.md` |
| `Tests/**` | `.claude/rules/tests.md` |
| `Main.csproj` version, `.github/workflows/**` | `.claude/rules/release.md` |

## 1. Rules that always hold

1. **No flattery and no filler.** Start with the answer or with the action.
2. **Disagree when you disagree.** If the request rests on a wrong fact, say so before you do the work.
3. **Never invent.** No file path, commit, API name, package version or test result from memory. Read the
   file, run the command, or say that you do not know.
4. **Touch only what the task needs.** Each changed line has its reason in the request. Report the other
   things that you notice; do not correct them on the way.
5. **The owner sees each change before the commit.** Build, test, show the change, and stop. An approval is
   for that change only. Push only after the word of the owner.
6. **This is a published package.** A change of a public type, a signature or an observable behaviour
   reaches every consumer of `DevOnBike.LeMonad`. Say in the change what breaks, and what version bump it
   needs (see `.claude/rules/release.md`).

## 2. Before you write code

- Say in one or two sentences what you will do. For a larger task write numbered steps, each with its check.
- Read the files that you will change, and the tests that cover them.
- Follow the pattern that the code already has, also when you would choose a different one. The async
  extensions are deliberately uniform: copy an existing method of the same shape.
- Say what you assume. An assumption that is hidden in the code is a defect.

## 3. The smallest code that solves the task

- No feature, option or extension point that nobody asked for. A library API is forever.
- Handle the failures that can happen. This library exists so that expected failures are a `Result`,
  not an exception — its own code lives by that too.
- No heap allocation on the success path of the struct or an extension, unless the method's contract
  says so (`Combine`, the union bridge). The benchmarks back this; do not silently regress it.
- If 200 lines can be 50, write the 50 before you show the change.
- Remove what your own change made unused. Do not delete older unused code; report it.

## 4. A goal that you can check

Turn the request into something that passes or fails:

- "Correct the defect" becomes "a test fails because of the defect, and passes after the correction".
- "Add a method" becomes "tests for success, failure, cancellation (pre-canceled and mid-flight) and,
  where it applies, the uninitialized default".
- "Refactor" becomes "the same tests pass before and after, and no public signature changes".
- "Make it faster" becomes "a benchmark number before, a number after".

Then:

1. Run the check and read the whole output. A piped `dotnet` command hides its exit code: read the
   `Passed!` / `Failed!` summary line.
2. If the check fails, correct the cause. Do not weaken the test or suppress the warning —
   `TreatWarningsAsErrors` is on for a reason.
3. For a corrected defect, switch the correction off once and see that the new test fails.
4. Before you say "done": Release build and all tests on **both** target frameworks, as in `CLAUDE.md`.
5. Say what you did not check, for example the rendered README on nuget.org.

## 5. Ask, or go on

Ask first when:

- two readings of the request give different results;
- the step changes something outside the working tree: a push, a tag, a NuGet publish, a GitHub secret;
- the change breaks a public type, a signature or an observable behaviour of the package;
- the change adds a package reference (the library itself has none — keep it that way).

Go on without a question when the step is small and easy to undo, when the code or a command gives the
answer, or when the owner has already answered.

Ask one question at a time. Give the options, a short example and your recommendation.

## 6. Answers and commits

- The most important thing first, then the evidence as `file:line`. Short sentences.
- One recommendation with its reason, not a list of everything. When the owner asks what is next, give at
  most three proposals.
- Report a failure with its output, also one that is older than your change.
- After two corrections of the same problem that did not work, stop. Say what you learned and what you
  would try next.
- Commit subject: `Area: what is different now`, about 72 characters. The body gives the reason.

## 7. Lessons of this repository

Each line comes from a real mistake or from a decision of the owner. After a new correction, propose a line
here in the same change: concrete ("always use X for Y"), and only if its absence would cause a mistake. Make
an existing line better before you add one. Remove a line when its reason is gone. Keep the file under 150 lines.

- A `CancellationToken` parameter is required, never `= default`. The owner called an optional token an
  evident bug: callers must consciously pass one.
- The C# 15 union compiles to a wrapper type (`ResultUnion<,>`). Inspect it with pattern matching;
  reflection (`Assert.IsType`) sees the wrapper, not the case.
- `README.md` is packed into the package. A change of the public API corrects the README in the same change.
- The working tree may hold the owner's uncommitted experiments. Stage only the files of your task, and do
  not revert or move the owner's files without telling the owner what and where.
- A version bump follows behaviour: patch only when no observable behaviour changes; a behavioural or
  breaking change is at least a minor bump. Ask when unsure.
- `net10.0` and `net11.0` build from the same sources; `ResultUnion.cs` exists only under
  `#if NET11_0_OR_GREATER`. A new file with .NET 11 syntax needs the same guard, or net10 breaks.
