
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SafeLogger
{
    public class SafeLogger
    {
        private readonly string logPath;
        private readonly int maxInputLength;
        private readonly string diagnosticsPath;
        private const int DefaultMaxLength = 4096;


        public SafeLogger(string logPath, int maxInputLength = DefaultMaxLength)
        {
            if (string.IsNullOrWhiteSpace(logPath)) throw new ArgumentException("logPath must be supplied", nameof(logPath));
            this.logPath = logPath;
            this.maxInputLength = maxInputLength > 0 ? maxInputLength : DefaultMaxLength;


            try
            {
                var dir = Path.GetDirectoryName(logPath);
                if (string.IsNullOrEmpty(dir)) dir = Directory.GetCurrentDirectory();
                diagnosticsPath = Path.Combine(dir, "safe_logger_diagnostics.log");
            }
            catch
            {
                diagnosticsPath = "safe_logger_diagnostics.log";
            }
        }

        public void LogUserMessage(string userMessage)
        {
            try
            {
                string safe = ProcessUserMessage(userMessage);
                string entry = DateTime.UtcNow.ToString("o") + " " + safe + Environment.NewLine;


                File.AppendAllText(logPath, entry, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                TryWriteDiagnostics(ex, userMessage);
            }
        }

        private string ProcessUserMessage(string input)
        {
            if (input == null) input = string.Empty;

            string replaced = input.Replace("\r", "\\r").Replace("\n", "\\n");

            replaced = replaced.Replace("{", "{{").Replace("}", "}}");

            if (replaced.Length > maxInputLength)
            {
                string truncated = replaced.Substring(0, maxInputLength);
                return truncated + " [truncated]";
            }
            return replaced;
        }


        private void TryWriteDiagnostics(Exception ex, string userInput)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(DateTime.UtcNow.ToString("o") + " SafeLogger: failed to write main log file");
                sb.AppendLine("Exception: " + ex.GetType().FullName + ": " + ex.Message);
                sb.AppendLine("StackTrace: " + ex.StackTrace);

                if (!string.IsNullOrEmpty(userInput))
                {
                    string preview = userInput.Replace("\r", "\\r").Replace("\n", "\\n").Replace("{", "{{").Replace("}", "}}");
                    if (preview.Length > 200) preview = preview.Substring(0, 200) + "...";
                    sb.AppendLine("UserInputPreview: " + preview);
                }


                sb.AppendLine();
                File.AppendAllText(diagnosticsPath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Last resort: swallow everything. We must not throw from the logger.
            }
        }
    }
}