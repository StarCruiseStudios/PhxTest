// -----------------------------------------------------------------------------
//  <copyright file="ParallelSamples.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2026 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test.Samples {
    using NUnit.Framework;

    // Without FixtureLifeCycle, so that all tests use the same instance.
    [TestFixture]
    [Parallelizable(ParallelScope.All)]
    public class ParallelSamples : LoggingTestClass {
        private static readonly CountdownEvent STARTED = new(2);

        [Test]
        public void ParallelTest([Range(0, 19)] int number) {
            // At least two tests run at the same time, or this fails.
            if (number < 2) {
                _ = STARTED.Signal();
            }

            if (!STARTED.Wait(TimeSpan.FromSeconds(20))) {
                Assert.Fail("No other test ran in parallel.");
            }

            for (var i = 0; i < 50; i++) {
                Given($"Step {i} of test {number}.");
                Thread.Yield();
            }
        }
    }
}
