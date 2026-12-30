Read `AGENTS.md` and `CLAUDE.md` in the repository root before you change code, and the matching file of
`.claude/rules/` for the path you change (`Sources/Main/**` -> `library.md`, `Tests/**` -> `tests.md`,
workflows and the package version -> `release.md`). `REVIEW.md` says what a review reports.

Two rules matter most here: every async method takes a required `CancellationToken` (never `= default`),
and `README.md` is packed into the NuGet package, so it changes together with the public API.
