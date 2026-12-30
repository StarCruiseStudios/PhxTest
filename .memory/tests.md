# Tests

- `Phx.Test.Samples` has tests that fail, are pending or run in parallel. `LoggingTestClassTests` runs them as a program with
  NUnitLite and reads the results of NUnit. It is not a test project, so `dotnet test` does not run it by itself.
- It has no `nlog.config`, so these tests also cover the log to the console.
- The tests look for it in the same configuration and framework as their own: both have to be built, as the solution does.
