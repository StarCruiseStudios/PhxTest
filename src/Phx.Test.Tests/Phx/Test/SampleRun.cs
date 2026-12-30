// -----------------------------------------------------------------------------
//  <copyright file="SampleRun.cs" company="Star Cruise Studios LLC">
//      Copyright (c) 2026 Star Cruise Studios LLC. All rights reserved.
//      Licensed under the Apache License, Version 2.0.
//      See http://www.apache.org/licenses/LICENSE-2.0 for full license information.
//  </copyright>
// -----------------------------------------------------------------------------

namespace Phx.Test {
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using System.Xml.Linq;

    /// <summary> Runs a test class of Phx.Test.Samples in another process, and has what NUnit reports. </summary>
    public sealed class SampleRun {
        private readonly XDocument results;

        private SampleRun(XDocument results) {
            this.results = results;
        }

        public static async Task<SampleRun> Of(string className) {
            // The samples are built into a folder with the same names, such as bin/Release/net7.0.
            var framework = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
            var configuration = framework.Parent!;
            var folder = Path.Combine(configuration.Parent!.Parent!.Parent!.FullName,
                    "Phx.Test.Samples", "bin", configuration.Name, framework.Name);
            var resultFile = Path.Combine(Path.GetTempPath(), $"phx-test-{Guid.NewGuid()}.xml");
            var start = new ProcessStartInfo("dotnet") {
                WorkingDirectory = folder,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var argument in new[] {
                             "Phx.Test.Samples.dll", $"--test=Phx.Test.Samples.{className}", $"--result={resultFile}",
                             "--workers=4"
                     }) {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            if (!File.Exists(resultFile)) {
                throw new InvalidOperationException($"The samples have no results.\n{await output}\n{await error}");
            }

            try {
                return new SampleRun(XDocument.Load(resultFile));
            }
            finally {
                File.Delete(resultFile);
            }
        }

        public string[] TestNames => results.Descendants("test-case").Select(it => it.Attribute("name")!.Value).ToArray();

        public string ResultOf(string test) {
            return Find(test).Attribute("result")!.Value;
        }

        public string MessageOf(string test) {
            var element = Find(test);
            return (element.Element("failure") ?? element.Element("reason"))?.Element("message")?.Value ?? "";
        }

        public string LogOf(string test) {
            return Find(test).Element("output")?.Value.Replace("\r\n", "\n") ?? "";
        }

        private XElement Find(string test) {
            return results.Descendants("test-case").Single(it => it.Attribute("name")!.Value == test);
        }
    }
}
