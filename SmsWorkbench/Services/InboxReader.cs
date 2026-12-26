namespace SmsWorkbench.Services
{
    /// <summary>
    /// Backend-inbox helpers that do not need a window: the failure text shown when
    /// the inbox command produced no result, and the OTP extraction used by the mail
    /// preview.
    /// </summary>
    /// <remarks>
    /// Split from <c>MainWindow.Inbox.cs</c> (2026-11-01). The dialog stays in the
    /// window (its buttons drive window commands); these two rules are pure and are
    /// what a test can pin without a UI.
    /// </remarks>
    public static class InboxReader
    {
        /// <summary>
        /// Operator-facing reason for an inbox command that produced no result: stderr
        /// when present, otherwise the redacted stdout, truncated so a wall of backend
        /// output cannot fill a dialog.
        /// </summary>
        public static string FailureMessage(BackendCommandResult result)
        {
            string message = string.IsNullOrWhiteSpace(result.StandardError)
                ? SensitiveDataSanitizer.Redact(result.StandardOutput)
                : result.StandardError;
            message = (message ?? "").Trim();
            if (message.Length > 800) message = string.Concat(message.AsSpan(0, 800), "...");
            return message.Length > 0
                ? message
                : $"backend exited with code {result.ExitCode}, but produced no IPC result";
        }

        /// <summary>The first 5-8 digit run that is not part of a longer number.</summary>
        public static string ExtractCode(string text)
        {
            Match match = Regex.Match(text ?? "", @"(?<!\d)\d{5,8}(?!\d)");
            return match.Success ? match.Value : "";
        }

        /// <summary>
        /// Newest message (list is newest-first) that carries a verification code.
        /// Uses the structured field first and falls back to the body regex for
        /// localized emails (zh/ja/...) whose provider leaves verificationCode empty.
        /// </summary>
        public static MailItem? LatestCodeMessage(IEnumerable<MailItem>? messages)
        {
            if (messages == null) return null;
            foreach (MailItem item in messages)
            {
                if (item == null) continue;
                string code = (item.VerificationCode ?? "").Trim();
                if (code.Length == 0)
                {
                    string content = MailBodyFormatter.ToDisplayText(item.Body, item.BodyPreview);
                    code = ExtractCode(content);
                }
                if (code.Length == 0) continue;
                item.VerificationCode = code;
                return item;
            }
            return null;
        }
    }
}
