// -----------------------------------------------------------------------------
//  <copyright file="ThrowTests.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2026 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test {
    using System;
    using System.IO;
    using System.Threading.Tasks;
    using NUnit.Framework;
    using Phx.Validation;

    [TestFixture]
    [FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
    [Parallelizable(ParallelScope.All)]
    public class ThrowTests : LoggingTestClass {
        private static int FailWithNumber() {
            throw new TestException("no number");
        }

        [Test]
        public void VerifyReturnsTheExceptionThatWasCaught() {
            var action = DeferredWhen("An action throws", new Action(() => throw new TestException("the message")));

            var exception = Then("The exception is thrown", () => Verify.That(action.DoesThrow<TestException>()));

            Then("The test can check its message", "the message",
                    expected => Verify.That(exception.Message.IsEqualTo(expected)));
        }

        [Test]
        public void AFunctionThatReturnsANumberCanBeChecked() {
            var action = DeferredWhen("A function throws", FailWithNumber);

            Then("The exception is returned by type", typeof(TestException),
                    expected => Verify.That(action.DoesThrow(expected)));
            Then("It is returned by type argument", "no number",
                    expected => Verify.That(Verify.That(action.DoesThrow<TestException>()).Message.IsEqualTo(expected)));
            Then("TestForError catches it too", "no number",
                    expected => Verify.That(TestUtils.TestForError<TestException>(action).Message.IsEqualTo(expected)));
        }

        [Test]
        public async Task AnAsyncFunctionCanBeChecked() {
            var action = DeferredWhen("An async function throws", async () => {
                await Task.Yield();
                return FailWithNumber();
            });

            await Then("The exception is thrown", "no number", async expected => {
                var exception = Verify.That(await action.DoesThrow<TestException>());
                Verify.That(exception.Message.IsEqualTo(expected));
            });
            await Then("It is found that it throws", async () => Verify.That((await action.DoesNotThrow()).IsSuccess.IsFalse()));
        }

        [Test]
        public void AnotherExceptionIsNamed() {
            var action = Given("An action that throws", () => new Action(() => throw new IOException("disk full")));

            var check = DeferredWhen("Another exception is expected",
                    () => Verify.That(action.DoesThrow<TestException>()));

            Then("The failure names the one that was thrown", "System.IO.IOException: disk full",
                    expected => Verify.That(TestUtils.TestForError<VerificationFailedException>(check).Message
                            .IsEqualTo(expected)));
        }

        [Test]
        public async Task DoesNotThrowPassesAndReturnsTheValue() {
            var action = Given("An action", () => new Action(() => { }));
            var function = Given("A function", () => new Func<int>(() => 10));
            var asyncAction = Given("An async action", () => new Func<Task>(() => Task.CompletedTask));
            var asyncFunction = Given("An async function", () => new Func<Task<int>>(() => Task.FromResult(11)));

            Then("The action passes", () => Verify.That(action.DoesNotThrow()));
            Then("The value of the function is returned", 10,
                    expected => Verify.That(Verify.That(function.DoesNotThrow()).IsEqualTo(expected)));
            await Then("The async action passes", async () => Verify.That(await asyncAction.DoesNotThrow()));
            await Then("The value of the async function is returned", 11,
                    async expected => Verify.That(Verify.That(await asyncFunction.DoesNotThrow()).IsEqualTo(expected)));
        }

        [Test]
        public void DoesNotThrowNamesTheException() {
            var action = Given("An action that throws", () => new Action(() => throw new IOException("disk full")));

            var check = DeferredWhen("It is checked that it does not", () => Verify.That(action.DoesNotThrow()));

            Then("The failure names the exception",
                    "An unexpected exception was thrown. System.IO.IOException: disk full",
                    expected => Verify.That(TestUtils.TestForError<VerificationFailedException>(check).Message
                            .IsEqualTo(expected)));
        }

        [Test]
        public void AnActionThatCannotBeAwaitedIsRefused() {
            var action = Given("An async lambda as an action", () => new Action(async () => await Task.Yield()));

            var check = DeferredWhen("It is checked for an exception", () => TestUtils.TestForError<TestException>(action));

            Then("It is refused", () => Verify.That(check.DoesThrow<ArgumentException>()));
        }
    }
}
