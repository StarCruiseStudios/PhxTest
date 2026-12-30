// -----------------------------------------------------------------------------
//  <copyright file="TestUtils.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2022 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test {
    using System;
    using System.Reflection;
    using System.Runtime.CompilerServices;
    using System.Runtime.ExceptionServices;
    using System.Threading.Tasks;
    using Phx.Validation;

    /// <summary> Static class that provides utilities for running tests. </summary>
    public static class TestUtils {
        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <typeparam name="T"> The type of error to catch. </typeparam>
        /// <param name="test"> The test to run. </param>
        /// <returns> The result, from which <see cref="Verify" /> returns the caught exception. </returns>
        public static ValueResult<T> DoesThrow<T>(this Action test) where T : Exception {
            try {
                return ValueResult<T>.Success(TestForError<T>(test));
            } catch (Exception e) {
                return ValueResult<T>.Failure(e);
            }
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <param name="test"> The test to run. </param>
        /// <param name="exceptionType"> The type of error to catch. </param>
        /// <returns> The result, from which <see cref="Verify" /> returns the caught exception. </returns>
        public static ValueResult<Exception> DoesThrow(this Action test, Type exceptionType) {
            try {
                return ValueResult<Exception>.Success(TestForError(exceptionType, test));
            } catch (Exception e) {
                return ValueResult<Exception>.Failure(e);
            }
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <typeparam name="T"> The type of error to catch. </typeparam>
        /// <param name="test"> The test to run, which has no parameters. It may return a value. </param>
        /// <returns> The result, from which <see cref="Verify" /> returns the caught exception. </returns>
        public static ValueResult<T> DoesThrow<T>(this Delegate test) where T : Exception {
            try {
                return ValueResult<T>.Success(TestForError<T>(ToAction(test)));
            } catch (Exception e) {
                return ValueResult<T>.Failure(e);
            }
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <param name="test"> The test to run, which has no parameters. It may return a value. </param>
        /// <param name="exceptionType"> The type of error to catch. </param>
        /// <returns> The result, from which <see cref="Verify" /> returns the caught exception. </returns>
        public static ValueResult<Exception> DoesThrow(this Delegate test, Type exceptionType) {
            try {
                return ValueResult<Exception>.Success(TestForError(exceptionType, ToAction(test)));
            } catch (Exception e) {
                return ValueResult<Exception>.Failure(e);
            }
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <typeparam name="T"> The type of error to catch. </typeparam>
        /// <param name="test"> The test to run. </param>
        /// <returns> The result, from which <see cref="Verify" /> returns the caught exception. </returns>
        public static async Task<ValueResult<T>> DoesThrow<T>(this Func<Task> test) where T : Exception {
            try {
                return ValueResult<T>.Success(await TestForErrorAsync<T>(test).ConfigureAwait(false));
            } catch (Exception e) {
                return ValueResult<T>.Failure(e);
            }
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <param name="test"> The test to run. </param>
        /// <param name="exceptionType"> The type of error to catch. </param>
        /// <returns> The result, from which <see cref="Verify" /> returns the caught exception. </returns>
        public static async Task<ValueResult<Exception>> DoesThrow(this Func<Task> test, Type exceptionType) {
            try {
                return ValueResult<Exception>.Success(await TestForErrorAsync(exceptionType, test).ConfigureAwait(false));
            } catch (Exception e) {
                return ValueResult<Exception>.Failure(e);
            }
        }

        /// <summary> Runs a test and validates that it does not throw an exception. </summary>
        /// <param name="test"> The test to run. </param>
        /// <returns> The <see cref="ValidationResult" />. Its failure names the exception. </returns>
        public static ValidationResult DoesNotThrow(this Action test) {
            RequireNotAsync(test);
            try {
                test();
                return ValidationResult.Success();
            } catch (Exception e) {
                return ValidationResult.Failure(Unexpected(e));
            }
        }

        /// <summary> Runs a test and validates that it does not throw an exception. </summary>
        /// <typeparam name="T"> The type of the value that the test returns. </typeparam>
        /// <param name="test"> The test to run. </param>
        /// <returns> The result, from which <see cref="Verify" /> returns the value of the test. </returns>
        public static ValueResult<T> DoesNotThrow<T>(this Func<T> test) {
            try {
                return ValueResult<T>.Success(test());
            } catch (Exception e) {
                return ValueResult<T>.Failure(Unexpected(e));
            }
        }

        /// <summary> Runs a test and validates that it does not throw an exception. </summary>
        /// <param name="test"> The test to run. </param>
        /// <returns> The <see cref="ValidationResult" />. Its failure names the exception. </returns>
        public static async Task<ValidationResult> DoesNotThrow(this Func<Task> test) {
            try {
                await test().ConfigureAwait(false);
                return ValidationResult.Success();
            } catch (Exception e) {
                return ValidationResult.Failure(Unexpected(e));
            }
        }

        /// <summary> Runs a test and validates that it does not throw an exception. </summary>
        /// <typeparam name="T"> The type of the value that the test returns. </typeparam>
        /// <param name="test"> The test to run. </param>
        /// <returns> The result, from which <see cref="Verify" /> returns the value of the test. </returns>
        public static async Task<ValueResult<T>> DoesNotThrow<T>(this Func<Task<T>> test) {
            try {
                return ValueResult<T>.Success(await test().ConfigureAwait(false));
            } catch (Exception e) {
                return ValueResult<T>.Failure(Unexpected(e));
            }
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <typeparam name="T"> The type of error to catch. </typeparam>
        /// <param name="test"> The test to run. </param>
        /// <returns> The caught exception. </returns>
        public static T TestForError<T>(Action test) where T : Exception {
            RequireNotAsync(test);
            T? caughtException = null;
            try {
                test();
            } catch (T e) {
                caughtException = e;
                Console.WriteLine($"Caught expected error: {e}");
            } catch (Exception e) {
                Console.WriteLine($"Caught unexpected error: {e}");
                throw;
            }

            if (caughtException == null) {
                Verify.Fail($"Did not catch expected exception {typeof(T).Name}.");
                throw new InvalidOperationException("Verify.Fail will always throw and this will never be executed.");
            }

            return caughtException;
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <param name="exceptionType"> The type of error to catch. </param>
        /// <param name="test"> The test to run. </param>
        /// <returns> The caught exception. </returns>
        public static Exception TestForError(Type exceptionType, Action test) {
            RequireNotAsync(test);
            Exception? caughtException = null;
            try {
                test();
            } catch (Exception e) {
                if (exceptionType.IsInstanceOfType(e)) {
                    caughtException = e;
                    Console.WriteLine($"Caught expected error: {e}");
                } else {
                    Console.WriteLine($"Caught unexpected error: {e}");
                    throw;
                }
            }

            if (caughtException == null) {
                Verify.Fail($"Did not catch expected exception {exceptionType.Name}.");
                throw new InvalidOperationException("Verify.Fail will always throw and this will never be executed.");
            }

            return caughtException;
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <typeparam name="T"> The type of error to catch. </typeparam>
        /// <param name="test"> The test to run, which has no parameters. It may return a value. </param>
        /// <returns> The caught exception. </returns>
        public static T TestForError<T>(Delegate test) where T : Exception {
            return TestForError<T>(ToAction(test));
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <param name="exceptionType"> The type of error to catch. </param>
        /// <param name="test"> The test to run, which has no parameters. It may return a value. </param>
        /// <returns> The caught exception. </returns>
        public static Exception TestForError(Type exceptionType, Delegate test) {
            return TestForError(exceptionType, ToAction(test));
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <typeparam name="T"> The type of error to catch. </typeparam>
        /// <param name="test"> The test to run. </param>
        /// <returns> The caught exception. </returns>
        public static async Task<T> TestForErrorAsync<T>(Func<Task> test) where T : Exception {
            var rethrow = await Run(test).ConfigureAwait(false);
            return TestForError<T>(rethrow);
        }

        /// <summary> Runs a test and validates that an error of the specified type was thrown. </summary>
        /// <param name="exceptionType"> The type of error to catch. </param>
        /// <param name="test"> The test to run. </param>
        /// <returns> The caught exception. </returns>
        public static async Task<Exception> TestForErrorAsync(Type exceptionType, Func<Task> test) {
            var rethrow = await Run(test).ConfigureAwait(false);
            return TestForError(exceptionType, rethrow);
        }

        // Runs the test to its end, and returns an action that throws what it threw.
        private static async Task<Action> Run(Func<Task> test) {
            try {
                await test().ConfigureAwait(false);
                return () => { };
            } catch (Exception e) {
                var info = ExceptionDispatchInfo.Capture(e);
                return () => info.Throw();
            }
        }

        // Func<T> of a value type has no common type with other functions but Delegate, and a caller that names the type
        // of the exception cannot leave the type of the function to be inferred.
        private static Action ToAction(Delegate test) {
            var type = test.GetType();
            if (test is Action action) {
                return action;
            }

            if (test is Func<Task>) {
                throw new ArgumentException("The test is async. Use TestForErrorAsync and await it.", nameof(test));
            }

            if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(Func<>)) {
                throw new ArgumentException($"The test has to be an action or a function without parameters, but is {type}.",
                        nameof(test));
            }

            return (Action)typeof(TestUtils)
                    .GetMethod(nameof(IgnoreValue), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(type.GetGenericArguments())
                    .Invoke(null, new object[] { test })!;
        }

        private static Action IgnoreValue<T>(Func<T> test) {
            return () => _ = test();
        }

        // An async action returns before it ends, and what it throws later ends the process of the test run.
        private static void RequireNotAsync(Action test) {
            if (test.Method.IsDefined(typeof(AsyncStateMachineAttribute), false)) {
                throw new ArgumentException(
                        "The test is an async action, which cannot be awaited. Use a Func<Task> and an async check.",
                        nameof(test));
            }
        }

        private static VerificationFailedException Unexpected(Exception e) {
            return new VerificationFailedException(
                    $"An unexpected exception was thrown. {e.GetType().FullName}: {e.Message}", e);
        }
    }
}
