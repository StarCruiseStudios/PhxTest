// -----------------------------------------------------------------------------
//  <copyright file="CleanUpSamples.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2026 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test.Samples {
    using NUnit.Framework;

    [TestFixture]
    public class CleanUpSamples : LoggingTestClass {
        private void RegisterCleanUps() {
            CleanUpAfter("First registered", () => { });
            CleanUpAfter("Second registered", async () => await Task.Delay(20));
            CleanUpAfter("Third registered", () => { });
        }

        [Test]
        public void PassingTest() {
            RegisterCleanUps();
            When("Something is done");
        }

        [Test]
        public void FailingTest() {
            RegisterCleanUps();
            When("Something fails", new Action(() => throw new TestException("the test failed")));
        }

        [Test]
        public void FailingCleanUp() {
            CleanUpAfter("Still executed", () => { });
            CleanUpAfter("Fails", async () => {
                await Task.Yield();
                throw new TestException("the clean-up failed");
            });
        }
    }
}
