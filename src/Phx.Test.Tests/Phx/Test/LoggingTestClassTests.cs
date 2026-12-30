// -----------------------------------------------------------------------------
//  <copyright file="LoggingTestClassTests.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2026 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test {
    using System.Linq;
    using System.Threading.Tasks;
    using NUnit.Framework;
    using Phx.Validation;

    [TestFixture]
    [FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
    [Parallelizable(ParallelScope.All)]
    public class LoggingTestClassTests : LoggingTestClass {
        private static void Contains(string text, string expected) {
            Verify.That(text.Contains(expected).IsTrue(), $"The text has no `{expected}`: {text}");
        }

        private Task<SampleRun> Run(string className) {
            return When($"The tests of {className} are run", () => SampleRun.Of(className));
        }

        [Test]
        public async Task AFailingAsyncStepFailsOnlyItsOwnTest() {
            var run = await Run("AsyncSamples");

            Then("The run went on to the last test", 8,
                    expected => Verify.That(run.TestNames.Length.IsEqualTo(expected)));
            foreach (var (test, message) in new[] {
                             ("FailingGiven", "given failed"), ("FailingWhen", "when failed"),
                             ("FailingDeferredWhen", "deferred failed"), ("FailingThen", "then failed"),
                             ("FailingThenWithExpectedValue", "then with value failed")
                     }) {
                Then($"{test} fails", "Failed", expected => Verify.That(run.ResultOf(test).IsEqualTo(expected)));
                Then("Its message is that of the step", message, expected => Contains(run.MessageOf(test), expected));
            }

            Then("The test without a failing step passes", "Passed",
                    expected => Verify.That(run.ResultOf("Passing").IsEqualTo(expected)));
            Then("Its log has the values of its steps", () => {
                Contains(run.LogOf("Passing"), "* A value : `10` -> **PASSED**");
                Contains(run.LogOf("Passing"), "* One is added : `11` -> **PASSED**");
                Contains(run.LogOf("Passing"), "* It is one more (`11`) -> **PASSED**");
            });
        }

        [TestCase("FailedStepThatIsNotAwaited", "An async step failed: `An assertion fails`")]
        [TestCase("UnfinishedStepThatIsNotAwaited", "An async step had not finished when the test ended: `An assertion never ends`")]
        public async Task AnAsyncStepThatIsNotAwaitedFailsTheTest(string test, string message) {
            var run = await Run("AsyncSamples");

            Then("The test fails", () => Verify.That((run.ResultOf(test) == "Passed").IsFalse()));
            Then("The message names the step", message, expected => Contains(run.MessageOf(test), expected));
        }

        [Test]
        public async Task PendingStopsTheTestAndSkipsIt() {
            var run = await Run("PendingSamples");

            Then("The test is reported as skipped", "Skipped",
                    expected => Verify.That(run.ResultOf("PendingTest").IsEqualTo(expected)));
            Then("The reason is reported", "not written yet",
                    expected => Contains(run.MessageOf("PendingTest"), expected));
            Then("The log has the step before", () => Contains(run.LogOf("PendingTest"), "A step before"));
            Then("The step after was not executed",
                    () => Verify.That(run.LogOf("PendingTest").Contains("A step after").IsFalse()));
            Then("The log says that the test is pending",
                    () => Contains(run.LogOf("PendingTest"), "TestResult: **PENDING**"));
        }

        [TestCase("PassingTest", "Passed")]
        [TestCase("FailingTest", "Failed")]
        public async Task CleanUpsRunInReverseOrder(string test, string result) {
            var run = await Run("CleanUpSamples");

            Then("The test has its own result", result, expected => Verify.That(run.ResultOf(test).IsEqualTo(expected)));
            Then("The clean-ups ran, last registered first",
                    "**Clean Up:**\n  * Third registered -> **PASSED**\n  * Second registered -> **PASSED**"
                    + "\n  * First registered -> **PASSED**\n",
                    expected => Contains(run.LogOf(test), expected));
        }

        [Test]
        public async Task AFailingCleanUpFailsTheTest() {
            var run = await Run("CleanUpSamples");

            Then("The test does not pass", () => Verify.That((run.ResultOf("FailingCleanUp") == "Passed").IsFalse()));
            Then("The message is that of the clean-up", "the clean-up failed",
                    expected => Contains(run.MessageOf("FailingCleanUp"), expected));
            Then("The other clean-up ran", "* Still executed -> **PASSED**",
                    expected => Contains(run.LogOf("FailingCleanUp"), expected));
        }

        [Test]
        public async Task ParallelTestsOfOneInstanceKeepTheirLogsApart() {
            var run = await Run("ParallelSamples");

            Then("All tests ran", 20, expected => Verify.That(run.TestNames.Length.IsEqualTo(expected)));
            Then("Each passed, and logged its own steps in their order", () => {
                foreach (var test in run.TestNames) {
                    var number = test.Substring("ParallelTest(".Length).TrimEnd(')');
                    var steps = run.LogOf(test).Split('\n').Where(line => line.Contains("* Step"));
                    var expected = Enumerable.Range(0, 50).Select(i => $"  * Step {i} of test {number}. -> **PASSED**");
                    Verify.That(run.ResultOf(test).IsEqualTo("Passed"), run.MessageOf(test));
                    Verify.That(string.Join("\n", steps).IsEqualTo(string.Join("\n", expected)));
                }
            });
        }
    }
}
