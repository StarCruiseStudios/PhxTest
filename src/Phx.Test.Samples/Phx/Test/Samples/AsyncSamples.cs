// -----------------------------------------------------------------------------
//  <copyright file="AsyncSamples.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2026 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test.Samples {
    using NUnit.Framework;

    [TestFixture]
    public class AsyncSamples : LoggingTestClass {
        private static async Task Fail(string message) {
            await Task.Delay(20);
            throw new TestException(message);
        }

        [Test]
        public async Task FailingGiven() {
            await Given("A value that cannot be computed", async () => await Fail("given failed"));
        }

        [Test]
        public async Task FailingWhen() {
            await When("An action fails", async () => await Fail("when failed"));
        }

        [Test]
        public async Task FailingDeferredWhen() {
            var action = DeferredWhen("An action fails later", async () => await Fail("deferred failed"));
            await action();
        }

        [Test]
        public async Task FailingThen() {
            await Then("An assertion fails", async () => await Fail("then failed"));
        }

        [Test]
        public async Task FailingThenWithExpectedValue() {
            await Then("An assertion fails", 10, async _ => await Fail("then with value failed"));
        }

        [Test]
        public void FailedStepThatIsNotAwaited() {
            var step = Then("An assertion fails", async () => await Fail("not awaited failed"));
            ((IAsyncResult)step).AsyncWaitHandle.WaitOne();
        }

        [Test]
        public void UnfinishedStepThatIsNotAwaited() {
            _ = Then("An assertion never ends", async () => await new TaskCompletionSource().Task);
        }

        [Test]
        public async Task Passing() {
            var value = await Given("A value", async () => {
                await Task.Yield();
                return 10;
            });
            var sum = await When("One is added", async () => {
                await Task.Yield();
                return value + 1;
            });
            await Then("It is one more", 11, async expected => {
                await Task.Yield();
                Assert.That(sum, Is.EqualTo(expected));
            });
        }
    }
}
