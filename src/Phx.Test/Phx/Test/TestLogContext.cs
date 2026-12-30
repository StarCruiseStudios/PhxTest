// -----------------------------------------------------------------------------
//  <copyright file="TestLogContext.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2022 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test {
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using System.Runtime.CompilerServices;
    using System.Runtime.ExceptionServices;
    using System.Text;
    using System.Threading.Tasks;
    using NLog;
    using Phx.Lang;

    /// <summary> Provides helper methods for readability and auditing of test values. </summary>
    public sealed class TestLogContext {
        private const string TEST_SEPARATOR = "----------------------------------------";
        private const string EVALUATION_FORMAT = " : `{0}`";
        private const string EXPECTATION_FORMAT = " (`{0}`)";

        private readonly ILogger logger;
        private readonly List<TestStep> testSteps = new();
        private readonly List<DeferredTestAction> deferredActions = new();
        private readonly List<(string Description, Task Task)> asyncSteps = new();
        private readonly Stack<(string Description, Action Action)> cleanUps = new();

        // The steps of one test can run on several threads.
        private readonly object stepLock = new();
        private readonly LogOutput output;
        private string? displayName;

        /// <summary> Initializes a new instance of the <see cref="TestLogContext" /> class. </summary>
        /// <param name="logger"> The logger used to log test steps and results. </param>
        public TestLogContext(ILogger logger) {
            this.logger = logger;
            output = LogOutput.Of(logger);
        }

        /// <summary> Defines a value that is part of the initial test context that will be operated on. </summary>
        /// <remarks>
        ///     A function is provided instead of the direct value, so that any errors that occur while
        ///     computing the value are handled and displayed correctly. It can be async. Then await the
        ///     returned task: the test fails if the step has not finished when the test ends.
        /// </remarks>
        /// <typeparam name="T"> The type of the given value. </typeparam>
        /// <param name="description"> Provides more details about the purpose of the value. </param>
        /// <param name="value">
        ///     Computes the given value that is returned so it can be assigned to a test
        ///     variable.
        /// </param>
        /// <returns> The computed test value. </returns>
        public T Given<T>(string description, Func<T> value) {
            return Run(TestSteps.Given, description, value);
        }

        /// <summary>
        ///     Defines a state or condition that is part of the initial test context that will be
        ///     operated on.
        /// </summary>
        /// <param name="description"> Provides more details about the purpose of the value. </param>
        public void Given(string description) {
            AddStep(new ExecutionStep(TestSteps.Given, TestResults.PASSED, description));
        }

        /// <summary> Defines an action that is being tested. </summary>
        /// <remarks>
        ///     The function can be async. Then await the returned task: the test fails if the step has not
        ///     finished when the test ends.
        /// </remarks>
        /// <typeparam name="T"> The type of the result of the action. </typeparam>
        /// <param name="description"> Provides more details about the action that is executed. </param>
        /// <param name="action"> The action that is to be executed. </param>
        /// <returns> The value that is returned from the action execution. </returns>
        public T When<T>(string description, Func<T> action) {
            return Run(TestSteps.When, description, action);
        }

        /// <summary> Defines an action that is being tested. </summary>
        /// <param name="description"> Provides more details about the action that is executed. </param>
        /// <param name="action"> The action that is to be executed. </param>
        public void When(string description, Action action) {
            var result = TestResults.FAILED;
            try {
                action();
                result = TestResults.PASSED;
            }
            finally {
                AddStep(new ExecutionStep(TestSteps.When, result, description));
            }
        }

        /// <summary> Defines an action that is being tested. </summary>
        /// <param name="description"> Provides more details about the action that is executed. </param>
        public void When(string description) {
            AddStep(new ExecutionStep(TestSteps.When, TestResults.PASSED, description));
        }

        /// <summary>
        ///     Defines an event that will occur at a later time. This should be an action that is under
        ///     test, but that will not be executed immediately. This is typically used with a verification
        ///     that an action throws an exception.
        /// </summary>
        /// <param name="description"> Provides more details about the action that will be executed. </param>
        /// <param name="action"> The action that will be executed. </param>
        /// <returns> The action that should be executed. </returns>
        public Action DeferredWhen(string description, Action action) {
            AddStep(new ExecutionStep(TestSteps.When, TestResults.DEFERRED, description));
            var deferredAction = new DeferredTestAction(description, action, this);
            lock (stepLock) {
                deferredActions.Add(deferredAction);
            }

            return deferredAction.Execute;
        }

        /// <summary> Defines an action under test that will be executed later, such as by a check that it throws. </summary>
        /// <typeparam name="T"> The type of the value that the action returns. </typeparam>
        /// <param name="description"> Provides more details about the action that will be executed. </param>
        /// <param name="action"> The action that will be executed. </param>
        /// <returns> The function that should be executed. The test fails if it is not. </returns>
        public Func<T> DeferredWhen<T>(string description, Func<T> action) {
            var deferredAction = new DeferredTestAction(description, () => _ = action(), this);
            AddStep(new ExecutionStep(TestSteps.When, TestResults.DEFERRED, description));
            lock (stepLock) {
                deferredActions.Add(deferredAction);
            }

            return () => {
                deferredAction.MarkExecuted();
                return action();
            };
        }

        /// <summary>
        ///     Defines an expected outcome of a test. This should be an assertion on a value that is
        ///     returned from an action under test.
        /// </summary>
        /// <remarks>
        ///     The function can be async. Then await the returned task: the test fails if the step has not
        ///     finished when the test ends.
        /// </remarks>
        /// <typeparam name="T"> The type of value that is returned from the assertion. </typeparam>
        /// <param name="description"> Provides more details about the assertion. </param>
        /// <param name="assertion"> The assertion to be performed. </param>
        /// <returns> The result of performing the assertion. </returns>
        public T Then<T>(string description, Func<T> assertion) {
            return Run(TestSteps.Then, description, assertion);
        }

        /// <summary>
        ///     Defines an expected outcome of a test. This should be an assertion on a value that is
        ///     returned from an action under test.
        /// </summary>
        /// <param name="description"> Provides more details about the assertion. </param>
        /// <param name="assertion"> The assertion to be performed. </param>
        public void Then(string description, Action assertion) {
            var result = TestResults.FAILED;
            try {
                assertion();
                result = TestResults.PASSED;
            }
            finally {
                AddStep(new ExecutionStep(TestSteps.Then, result, description));
            }
        }

        /// <summary>
        ///     Defines an expected outcome of a test. This should be an assertion on a value that is
        ///     returned from an action under test.
        /// </summary>
        /// <remarks>
        ///     The function can be async. Then await the returned task: the test fails if the step has not
        ///     finished when the test ends.
        /// </remarks>
        /// <typeparam name="T"> The type of value that is returned from the assertion. </typeparam>
        /// <typeparam name="U"> The type of expected value is asserted. </typeparam>
        /// <param name="description"> Provides more details about the assertion. </param>
        /// <param name="expectedValue">
        ///     The expected value that is validated by the assertion. This value is
        ///     only provided for logging. No addition validation is performed beyond the provided assertion
        ///     function.
        /// </param>
        /// <param name="assertion"> The assertion to be performed. </param>
        /// <returns> The result of performing the assertion. </returns>
        public T Then<T, U>(string description, U expectedValue, Func<U, T> assertion) {
            return Run(TestSteps.Then,
                    description + string.Format(EXPECTATION_FORMAT, expectedValue.ToDebugDisplayString()),
                    () => assertion(expectedValue));
        }

        /// <summary>
        ///     Defines an expected outcome of a test. This should be an assertion on a value that is
        ///     returned from an action under test.
        /// </summary>
        /// <typeparam name="U"> The type of expected value is asserted. </typeparam>
        /// <param name="description"> Provides more details about the assertion. </param>
        /// <param name="expectedValue">
        ///     The expected value that is validated by the assertion. This value is
        ///     only provided for logging. No addition validation is performed beyond the provided assertion
        ///     function.
        /// </param>
        /// <param name="assertion"> The assertion to be performed. </param>
        public void Then<U>(string description, U expectedValue, Action<U> assertion) {
            var result = TestResults.FAILED;
            var messageBuilder = new StringBuilder(description)
                    .AppendFormat(EXPECTATION_FORMAT, expectedValue.ToDebugDisplayString());
            try {
                assertion(expectedValue);
                result = TestResults.PASSED;
            }
            finally {
                AddStep(new ExecutionStep(TestSteps.Then, result, messageBuilder.ToString()));
            }
        }

        /// <summary>
        ///     Registers an action that is executed after the test to release something that one of its
        ///     steps created, such as a file or a server.
        /// </summary>
        /// <remarks>
        ///     These actions are always executed, even if the test fails. The last one that was registered is
        ///     executed first. A failure in one fails the test, and the others are still executed.
        /// </remarks>
        /// <param name="description"> Provides more details about the action. </param>
        /// <param name="action"> The action that will be executed. </param>
        public void CleanUpAfter(string description, Action action) {
            lock (stepLock) {
                cleanUps.Push((description, action));
            }
        }

        /// <summary>
        ///     Registers an action that is executed after the test to release something that one of its
        ///     steps created, such as a file or a server.
        /// </summary>
        /// <remarks>
        ///     These actions are always executed, even if the test fails. The last one that was registered is
        ///     executed first. A failure in one fails the test, and the others are still executed.
        /// </remarks>
        /// <param name="description"> Provides more details about the action. </param>
        /// <param name="action"> The action that will be executed. </param>
        public void CleanUpAfter(string description, Func<Task> action) {
            // The log ends in a method that cannot be awaited. The other thread has no context to return to, so waiting for
            // it cannot block it.
            CleanUpAfter(description, () => Task.Run(action).GetAwaiter().GetResult());
        }

        /// <summary> Indicates that this test's implementation is pending completion and should be ignored. </summary>
        /// <param name="reason"> The reason the test is pending completion. </param>
        public void Pending(string reason) {
            AddStep(new ExecutionStep(TestSteps.Pending, TestResults.PENDING, reason));
        }

        /// <summary> Logs a message that will appear inline with the other test steps in the log output. </summary>
        /// <param name="message"> The message to log. </param>
        public void Log(string message) {
            AddStep(new LogStep(message));
        }

        /// <summary> Starts the logging context. </summary>
        /// <remarks> This method should be invoked from the test start lifecycle method. </remarks>
        /// <param name="displayName"> The display name of the executing test. </param>
        public void LogStart(string? displayName) {
            this.displayName = displayName;
            lock (output) {
                LogHeader();
            }
        }

        /// <summary> Ends the logging context, executes the clean-ups and displays the executed steps. </summary>
        /// <remarks> This method should be invoked from the test cleanup lifecycle method. </remarks>
        /// <param name="success"> A value indicating whether the test completed successfully. </param>
        public void LogEnd(bool success) {
            var asyncFailures = success
                    ? FindAsyncSteps(task => task.IsFaulted || task.IsCanceled)
                    : new List<(string Description, Task Task)>();
            var failures = CleanUp();

            // Only now, as a clean-up may be what ends such a step.
            var unfinishedSteps = success
                    ? FindAsyncSteps(task => !task.IsCompleted)
                    : new List<(string Description, Task Task)>();

            lock (output) {
                if (output.LastContext != this) {
                    // Another test wrote after the header of this one.
                    LogHeader();
                }

                var stepResults = LogSteps();
                var result = stepResults == TestResults.PASSED && !success
                        ? TestResults.FAILED
                        : stepResults;

                foreach (var (description, task) in asyncFailures) {
                    result = TestResults.FAILED;
                    failures.Add(new VerificationFailedException(
                            $"An async step failed: `{description}`. Await it, or use DeferredWhen if it should fail.",
                            task.Exception?.InnerException ?? new TaskCanceledException(task)));
                }

                foreach (var (description, _) in unfinishedSteps) {
                    result = TestResults.FAILED;
                    logger.Info($"> Async step was not awaited: `{description}` -> **{result}**");
                    failures.Add(new VerificationFailedException(
                            $"An async step had not finished when the test ended: `{description}`. Await it."));
                }

                if (result == TestResults.PASSED) {
                    foreach (var description in FindUnexecutedActions()) {
                        result = TestResults.FAILED;
                        logger.Info($"> Deferred Action was not executed: `{description}` -> **{result}**");
                        failures.Add(new VerificationFailedException(
                                $"Test has unexecuted deferred actions: `{description}`."));
                    }
                }

                logger.Info(string.Empty);
                logger.Info($"> TestResult: **{result}**");
            }

            if (failures.Count == 1) {
                ExceptionDispatchInfo.Capture(failures[0]).Throw();
            } else if (failures.Count > 1) {
                throw new AggregateException(failures);
            }
        }

        private void LogHeader() {
            output.LastContext = this;
            logger.Info(string.Empty);
            logger.Info(TEST_SEPARATOR);
            if (displayName != null) {
                logger.Info($"## {displayName}");
            }
        }

        private List<Exception> CleanUp() {
            var failures = new List<Exception>();
            while (true) {
                (string Description, Action Action) cleanUp;
                lock (stepLock) {
                    if (cleanUps.Count == 0) {
                        return failures;
                    }

                    cleanUp = cleanUps.Pop();
                }

                var result = TestResults.FAILED;
                try {
                    cleanUp.Action();
                    result = TestResults.PASSED;
                } catch (Exception e) {
                    failures.Add(e);
                }

                AddStep(new ExecutionStep(TestSteps.CleanUp, result, cleanUp.Description));
            }
        }

        private List<(string Description, Task Task)> FindAsyncSteps(Predicate<Task> condition) {
            lock (stepLock) {
                return asyncSteps.FindAll(step => condition(step.Task));
            }
        }

        private List<string> FindUnexecutedActions() {
            lock (stepLock) {
                return deferredActions.FindAll(action => !action.HasExecuted)
                        .ConvertAll(action => action.Description);
            }
        }

        private void AddStep(TestStep step) {
            lock (stepLock) {
                testSteps.Add(step);
            }
        }

        private T Run<T>(TestSteps step, string message, Func<T> function) {
            T evaluated;
            string evaluatedMessage;
            try {
                evaluated = function();
                evaluatedMessage = message + string.Format(EVALUATION_FORMAT, evaluated.ToDebugDisplayString());
            } catch {
                AddStep(new ExecutionStep(step, TestResults.FAILED, message));
                throw;
            }

            if (evaluated is Task task && WrapTask(typeof(T), step, message, task) is { } wrapped) {
                lock (stepLock) {
                    asyncSteps.Add((message, wrapped));
                }

                return (T)(object)wrapped;
            }

            AddStep(new ExecutionStep(step, TestResults.PASSED, evaluatedMessage));
            return evaluated;
        }

        // An async step returns a task that ends after the step was logged. This is not an overload for Func<Task<T>>, as that
        // would make the call `Given<string?>("Nothing", () => null)` ambiguous.
        private Task? WrapTask(Type type, TestSteps step, string message, Task task) {
            if (type == typeof(Task)) {
                return LogWhenFinished(step, message, task);
            }

            return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>)
                    ? (Task)typeof(TestLogContext)
                            .GetMethod(nameof(LogValueWhenFinished), BindingFlags.NonPublic | BindingFlags.Instance)!
                            .MakeGenericMethod(type.GetGenericArguments())
                            .Invoke(this, new object[] { step, message, task })!
                    : null;
        }

        private async Task LogWhenFinished(TestSteps step, string description, Task task) {
            var result = TestResults.FAILED;
            try {
                await task.ConfigureAwait(false);
                result = TestResults.PASSED;
            }
            finally {
                AddStep(new ExecutionStep(step, result, description));
            }
        }

        private async Task<T> LogValueWhenFinished<T>(TestSteps step, string description, Task<T> task) {
            var result = TestResults.FAILED;
            var message = description;
            try {
                var evaluated = await task.ConfigureAwait(false);
                message += string.Format(EVALUATION_FORMAT, evaluated.ToDebugDisplayString());
                result = TestResults.PASSED;
                return evaluated;
            }
            finally {
                AddStep(new ExecutionStep(step, result, message));
            }
        }

        private TestResults LogSteps() {
            var testResult = TestResults.PASSED;
            TestSteps prevStep = TestSteps.None;
            List<TestStep> steps;
            lock (stepLock) {
                steps = new List<TestStep>(testSteps);
            }

            foreach (var step in steps) {
                if (step is ExecutionStep executionStep) {
                    switch (executionStep.Result) {
                        case TestResults.FAILED:
                            if (testResult != TestResults.PENDING) {
                                testResult = TestResults.FAILED;
                            }

                            break;
                        case TestResults.PENDING:
                            testResult = TestResults.PENDING;
                            break;
                    }

                    if (prevStep != executionStep.Step) {
                        logger.Info(string.Empty);
                        logger.Info(executionStep.Step == TestSteps.CleanUp
                                ? "**Clean Up:**"
                                : $"**{executionStep.Step}:**");
                        prevStep = executionStep.Step;
                    }
                }

                logger.Info(step.ToString());
            }

            return testResult;
        }
    }

    /// <summary> What loggers write to, which one test at a time uses, so that the lines of tests do not mix. </summary>
    internal sealed class LogOutput {
        private static readonly ConditionalWeakTable<object, LogOutput> OUTPUTS = new();

        /// <summary> Gets or sets the context that wrote last. </summary>
        public TestLogContext? LastContext { get; set; }

        /// <summary> Gets the output of a logger. Loggers of the same factory have the same targets. </summary>
        /// <param name="logger"> The logger. </param>
        /// <returns> The output. </returns>
        public static LogOutput Of(ILogger logger) {
            return OUTPUTS.GetOrCreateValue((object?)(logger as Logger)?.Factory ?? logger);
        }
    }

    internal enum TestSteps {
        None,
        Given,
        When,
        Then,
        CleanUp,
        Pending
    }

    internal enum TestResults {
        PASSED,
        FAILED,
        DEFERRED,
        PENDING
    }

    internal abstract class TestStep {
        public string Message { get; }

        internal TestStep(string message) {
            Message = message;
        }
    }

    internal sealed class ExecutionStep : TestStep {
        public TestSteps Step { get; }
        public TestResults Result { get; }

        public ExecutionStep(TestSteps step, TestResults result, string message) : base(message) {
            Step = step;
            Result = result;
        }

        public override string ToString() => $"  * {Message} -> **{Result}**";
    }

    internal sealed class LogStep : TestStep {
        internal LogStep(string message) : base(message) { }

        public override string ToString() => Message;
    }
}
