// -----------------------------------------------------------------------------
//  <copyright file="ConsoleLog.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2026 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test {
    using NLog;
    using NLog.Config;
    using NLog.Targets;

    /// <summary> Writes messages to the console, for test projects that do not configure NLog. </summary>
    internal static class ConsoleLog {
        // A factory of its own, as a configuration of the LogManager would be used by the code under test too.
        private static readonly LogFactory FACTORY = CreateFactory();

        /// <summary> Gets a logger that writes only the messages to the console. </summary>
        /// <param name="name"> The name of the logger. </param>
        /// <returns> The logger. </returns>
        public static Logger GetLogger(string name) {
            return FACTORY.GetLogger(name);
        }

        private static LogFactory CreateFactory() {
            var factory = new LogFactory();
            var configuration = new LoggingConfiguration(factory);
            configuration.AddRuleForAllLevels(new ConsoleTarget("console") { Layout = "${message}" });
            factory.Configuration = configuration;
            return factory;
        }
    }
}
