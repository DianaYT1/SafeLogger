using System;
using System.IO;
using System.Linq;
using Xunit;
using SafeLogger;

namespace SafeLogger.Tests
{
    internal class VulnerableLogger
    {
        private readonly string logPath;
        private readonly string secret = "TOP_SECRET_TOKEN_ABC123";

        public VulnerableLogger(string logPath)
        {
            this.logPath = logPath;
        }

        public void LogUserMessageVulnerable(string userMsg)
        {
            string formatted = string.Format(userMsg, secret);
            File.AppendAllText(logPath, DateTime.UtcNow.ToString("o") + " " + formatted + Environment.NewLine);
        }
    }

    public class SafeLoggerTests
    {
        private string CreateTempLogPath()
        {
            return Path.Combine(Path.GetTempPath(), "safelogger_test_" + Guid.NewGuid().ToString("N") + ".log");
        }

        [Fact]
        public void VulnerableLogger_WouldWriteSecret_But_SafeLoggerDoesNot()
        {
            var pathV = CreateTempLogPath();
            var vuln = new VulnerableLogger(pathV);
            var input = "User said: {0}";

            vuln.LogUserMessageVulnerable(input);
            string vulnContent = File.ReadAllText(pathV);

            Assert.Contains("TOP_SECRET_TOKEN_ABC123", vulnContent);

            var pathS = CreateTempLogPath();
            var safe = new SafeLogger(pathS);
            safe.LogUserMessage(input);
            string safeContent = File.ReadAllText(pathS);

            Assert.DoesNotContain("TOP_SECRET_TOKEN_ABC123", safeContent);

            File.Delete(pathV);
            File.Delete(pathS);
        }

        [Fact]
        public void ReplacesCRLFWithEscapedSequences_AndSingleLogLine()
        {
            var path = CreateTempLogPath();
            var logger = new SafeLogger(path);

            string input = "line1\nline2\r\nline3";
            logger.LogUserMessage(input);

            var lines = File.ReadAllLines(path)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToArray();

            Assert.Single(lines);
            string content = lines[0];
            Assert.Contains("\\n", content);
            Assert.Contains("\\r", content);
            Assert.DoesNotContain("line1\nline2", content);

            File.Delete(path);
        }

        [Fact]
        public void EscapesBracesAndDoesNotThrowFormatException()
        {
            var path = CreateTempLogPath();
            var logger = new SafeLogger(path);

            string input = "User provided {0} and {name} braces";
            logger.LogUserMessage(input);

            string content = File.ReadAllText(path);
            Assert.Contains("{{0}}", content);
            Assert.Contains("{{name}}", content);

            File.Delete(path);
        }

        [Fact]
        public void TruncatesLongInputAndAddsMarker()
        {
            var path = CreateTempLogPath();
            int maxLen = 10;
            var logger = new SafeLogger(path, maxLen);

            string longInput = new string('A', 50);
            logger.LogUserMessage(longInput);

            string content = File.ReadAllText(path);
            Assert.Contains("[truncated]", content);

            int msgStart = content.IndexOf(' ') + 1; 
            string loggedMsg = content.Substring(msgStart).TrimEnd('\r', '\n');

            Assert.StartsWith(new string('A', maxLen), loggedMsg);

            File.Delete(path);
        }

        [Fact]
        public void DoesNotThrowOnFormatLikeInputAndDoesNotExposeSecrets()
        {
            var path = CreateTempLogPath();
            var logger = new SafeLogger(path);

            string input = "Sensitive placeholders: {0} {1} {2}";
            logger.LogUserMessage(input);

            string content = File.ReadAllText(path);
            Assert.Contains("{{0}}", content);
            Assert.Contains("{{1}}", content);
            Assert.Contains("{{2}}", content);
            Assert.DoesNotContain("TOP_SECRET_TOKEN_ABC123", content);

            File.Delete(path);
        }
    }
}
