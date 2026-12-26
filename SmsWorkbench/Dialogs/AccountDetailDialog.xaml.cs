using System.Windows.Input;
using SmsWorkbench.Localization;

namespace SmsWorkbench.Dialogs
{
    /// <summary>
    /// Account detail panel. XAML since 2026-11-20: the window partial used to
    /// build the same Grid/StackPanel/Border tree in ~250 lines of code.
    /// </summary>
    /// <remarks>
    /// The dialog owns only presentation and the one self-contained side effect it
    /// always owned (copying the access token, with a 1.2 s "已复制" label flip).
    /// Every window action arrives through <see cref="IAccountDetailActions"/>, so
    /// the panel is constructible in <c>dotnet test</c> and the buttons cannot
    /// quietly start doing window work.
    /// </remarks>
    public partial class AccountDetailDialog : FluentWindow
    {
        private readonly PoolRow row;
        private readonly AccountDetailView view;
        private readonly IAccountDetailActions actions;
        private readonly DispatcherTimer totpTimer;
        private DateTime totpCopyFeedbackUntil = DateTime.MinValue;

        public AccountDetailDialog(Window owner, PoolRow row, AccountDetailView view, IAccountDetailActions actions)
        {
            this.row = row;
            this.view = view;
            this.actions = actions;

            InitializeComponent();
            WindowThemeService.Attach(this);
            Owner = owner;
            DataContext = view;
            Title = Loc.F("账号详情 - {0}", view.Identifier);
            totpTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            totpTimer.Tick += (_, _) => RefreshTotp();
            Closed += (_, _) => totpTimer.Stop();
            Loaded += (_, _) =>
            {
                if (FindName("ContentSheet") is UIElement sheet)
                {
                    MotionBehaviors.PlaySoftEntrance(sheet, offsetY: 5.0, durationMs: 145);
                }
                if (view.HasTotpSecret)
                {
                    RefreshTotp();
                    totpTimer.Start();
                }
            };
        }

        private void RefreshTotp()
        {
            if (!view.HasTotpSecret) return;
            try
            {
                DateTimeOffset now = DateTimeOffset.UtcNow;
                string code = TotpCode.Generate(view.TotpSecret, now);
                TotpCodeText.Text = code.Length == 6 ? code[..3] + " " + code[3..] : code;
                TotpRemainingText.Text = DateTime.UtcNow < totpCopyFeedbackUntil
                    ? Loc.T("已复制")
                    : Loc.F("剩余 {0} 秒", TotpCode.SecondsRemaining(now));
            }
            catch (Exception error)
            {
                TotpCodeText.Text = "------";
                TotpRemainingText.Text = "";
                Log.Debug(error, "totp generate failed");
            }
        }

        private void CopyTotpCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (!view.HasTotpSecret) return;
            try
            {
                Clipboard.SetText(TotpCode.Generate(view.TotpSecret));
                totpCopyFeedbackUntil = DateTime.UtcNow.AddSeconds(1.2);
                RefreshTotp();
            }
            catch (Exception error) { Log.Debug(error, "copy TOTP failed"); }
        }

        private void CopyEmailCodeCard_Click(object sender, MouseButtonEventArgs e) => _ = CopyEmailCodeAsync();

        private async Task CopyEmailCodeAsync()
        {
            if (!view.HasLatestEmailCode) return;
            try
            {
                Clipboard.SetText(view.LatestEmailCode);
                EmailCodeMetaText.Text = Loc.T("已复制");
                await Task.Delay(1200);
                EmailCodeMetaText.Text = view.LatestEmailMeta;
            }
            catch (Exception error) { Log.Debug(error, "copy email code failed"); }
        }

        private void CopyIdentifier_Click(object sender, MouseButtonEventArgs e) => _ = CopyIdentifierAsync();

        private void SummaryCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element
                && element.DataContext is AccountDetailSummaryItem item
                && item.Label == Loc.T("邮箱"))
            {
                _ = CopyIdentifierAsync();
            }
        }

        private async Task CopyIdentifierAsync()
        {
            try
            {
                Clipboard.SetText(view.Identifier);
                IdentifierText.Text = Loc.T("已复制");
                await Task.Delay(1200);
                IdentifierText.Text = view.Identifier;
            }
            catch (Exception error) { Log.Debug(error, "copy identifier failed"); }
        }

        private void OpenSourceFile_Click(object sender, RoutedEventArgs e) => actions.OpenSourceFile(row);

        private void OpenPayPal_Click(object sender, RoutedEventArgs e) => actions.OpenPayPal(row);

        private void CopyPayPal_Click(object sender, RoutedEventArgs e)
        {
            actions.CopyPayPal(row);
            if (sender is Button btn) MotionBehaviors.TriggerCopyFeedback(btn);
        }

        private void CheckAlive_Click(object sender, RoutedEventArgs e)
        {
            // Close first: the probe opens its own progress UI and the original
            // behaviour was "the panel is gone before the probe starts".
            Close();
            actions.CheckAlive(row);
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void CopyAccessToken_Click(object sender, RoutedEventArgs e) => _ = CopyAccessTokenAsync();

        private async Task CopyAccessTokenAsync()
        {
            if (!view.HasAccessToken) return;
            try
            {
                Clipboard.SetText(view.AccessToken);
                MotionBehaviors.TriggerCopyFeedback(CopyAccessTokenButton);
                CopyAccessTokenButton.Content = Loc.T("已复制");
                await Task.Delay(1200);
                CopyAccessTokenButton.Content = Loc.T("一键复制AT");
            }
            catch (Exception error)
            {
                // An event handler must not throw into the dispatcher; a clipboard
                // owned by another process is the realistic failure here.
                CopyAccessTokenButton.Content = Loc.T("一键复制AT");
                Log.Debug(error, "copy access token failed");
            }
        }
    }
}
