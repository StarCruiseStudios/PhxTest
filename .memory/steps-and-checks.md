# Steps and checks

- The C# tests of FireHawk and Scout build against the source on main, not against the package. Build and run them with a change
  to anything public, or to what makes a test fail.
- KhaosTest is the same framework for Kotlin. Keep names, results and the messages of failures alike.
- Async steps have no overloads. `Given<T>(string, Func<Task<T>>)` would make `Given<string?>("Nothing", () => null)` ambiguous,
  and with one for `Func<Task>` the compiler prefers it for `() => throw e`. `TestLogContext.Run` looks at the type instead.
- `DoesThrow<T>` and `TestForError<T>` take a `Delegate` for functions that return a value: there is no common type for functions
  of value types, and a caller that names `T` cannot leave another type argument to be inferred.
- `ValueResult` is here because `ValidationResult` cannot be derived from outside PHX.Validation.
- PHX.Validation comes from NuGet, so a new check there can be used here only after it was published.
- The header of a test is logged when it starts, so that a test that hangs has a name in the log, and again at its end if another
  test wrote in between.
