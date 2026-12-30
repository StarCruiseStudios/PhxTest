# PHX.Test

A test framework on top of NUnit with Given/When/Then steps. The [README](README.md) says how to use it.

- Build: `dotnet build Phx.Test.sln`
- Test: `dotnet test Phx.Test.sln`, with the environment variable `DOTNET_ROLL_FORWARD=Major` if .NET 7 is not installed
- Tests are written with PHX.Test itself, in Given/When/Then steps that are whole sentences.
- Each `Cobalt.props` is generated from the `cobalt.manifest.mjs` beside it. Keep the two the same.
- This repository is public. Put nothing private in it.

## Memory

The folder `.memory` has notes on what you need to know to work here and cannot see in the code or the README.

| Note | Read it before you |
| --- | --- |
| [steps-and-checks.md](.memory/steps-and-checks.md) | change a step, a check, the log, or anything public |
| [tests.md](.memory/tests.md) | add a test, or look into one that runs `Phx.Test.Samples` |

Update them in the same commit as your work: correct what your change makes wrong, and add what the next one would have to
find out again. Write what is true now, briefly.
