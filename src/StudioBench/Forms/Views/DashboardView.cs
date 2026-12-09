using System.Drawing;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.UI;

namespace StudioBench.Forms.Views;

/// <summary>
/// Stage 1 Dashboard overview with 4-cell hairline KPI row (<c>2 × 2</c> below <c>960px</c>),
/// multi-status drill-down presets, Upcoming Deadlines, Overdue Invoices, and top-right halftone accent.
/// </summary>
public sealed class DashboardView : UserControl, IThemeableView
{
    private readonly IDashboardService _dashboardService;
    private readonly IStudioService _studioService;
    private readonly IEventBus _eventBus;
    private readonly IInvoiceService? _invoiceService;
    private readonly IDisposable _subscription;

    private readonly Panel _headerPanel = new();
    private readonly Label _titleLabel = new();
    private readonly MonochromeButton _quickAddClientBtn = new() { Text = "+ client →", Kind = MonochromeButtonKind.InlineLink };
    private readonly MonochromeButton _quickAddProjectBtn = new() { Text = "+ project →", Kind = MonochromeButtonKind.InlineLink };
    private readonly MonochromeButton _quickAddInvoiceBtn = new() { Text = "+ invoice →", Kind = MonochromeButtonKind.InlineLink };

    private readonly Label _overviewSectionLabel = new();
    private readonly Panel _overviewRule = new();
    private readonly TableLayoutPanel _kpiGrid = new();
    private readonly KpiCell _activeProjectsCell;
    private readonly KpiCell _pendingDeliverablesCell;
    private readonly KpiCell _unpaidBalanceCell;
    private readonly KpiCell _overdueInvoicesCell;

    private readonly Label _deadlinesSectionLabel = new();
    private readonly Panel _deadlinesRule = new();
    private readonly FlowLayoutPanel _deadlinesList = new();
    private readonly Label _deadlinesEmptyLabel = new();

    private readonly Label _overdueSectionLabel = new();
    private readonly Panel _overdueRule = new();
    private readonly FlowLayoutPanel _overdueList = new();
    private readonly Label _overdueEmptyLabel = new();

    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private TypographyRegistry? _typography;
    private bool _reducedMotion;
    private bool _isCompactKpiGrid;
    private DashboardSummary _currentSummary = new();
    private string _currencySymbol = "₱";
    private bool _isSyncingOverdue;

    public DashboardView(
        IDashboardService dashboardService,
        IStudioService studioService,
        IEventBus eventBus,
        IInvoiceService? invoiceService = null)
    {
        ArgumentNullException.ThrowIfNull(dashboardService);
        ArgumentNullException.ThrowIfNull(studioService);
        ArgumentNullException.ThrowIfNull(eventBus);

        _dashboardService = dashboardService;
        _studioService = studioService;
        _eventBus = eventBus;
        _invoiceService = invoiceService;

        DoubleBuffered = true;
        AutoScroll = true;
        Dock = DockStyle.Fill;
        Padding = new Padding(24, 16, 24, 24);

        _headerPanel.Dock = DockStyle.Top;
        _headerPanel.Height = 96;
        _headerPanel.Paint += (_, e) => HalftonePainter.PaintTopRightAccent(e.Graphics, _headerPanel.ClientRectangle, _palette);

        _titleLabel.Location = new Point(0, 8);
        _titleLabel.Size = new Size(340, 48);
        _titleLabel.TextAlign = ContentAlignment.BottomLeft;

        var quickBar = new FlowLayoutPanel
        {
            Location = new Point(0, 62),
            Size = new Size(460, 30),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        _quickAddClientBtn.Size = new Size(104, 26);
        _quickAddProjectBtn.Size = new Size(108, 26);
        _quickAddInvoiceBtn.Size = new Size(108, 26);
        _quickAddClientBtn.Click += (_, _) => QuickAddClientRequested?.Invoke(this, EventArgs.Empty);
        _quickAddProjectBtn.Click += (_, _) => QuickAddProjectRequested?.Invoke(this, EventArgs.Empty);
        _quickAddInvoiceBtn.Click += (_, _) => QuickAddInvoiceRequested?.Invoke(this, EventArgs.Empty);
        quickBar.Controls.Add(_quickAddClientBtn);
        quickBar.Controls.Add(_quickAddProjectBtn);
        quickBar.Controls.Add(_quickAddInvoiceBtn);

        _headerPanel.Controls.Add(_titleLabel);
        _headerPanel.Controls.Add(quickBar);

        _overviewSectionLabel.Dock = DockStyle.Top;
        _overviewSectionLabel.Height = 28;
        _overviewSectionLabel.TextAlign = ContentAlignment.BottomLeft;
        _overviewRule.Dock = DockStyle.Top;
        _overviewRule.Height = 1;

        _kpiGrid.Dock = DockStyle.Top;
        _kpiGrid.Height = 136;
        _kpiGrid.Margin = new Padding(0);
        _kpiGrid.CellBorderStyle = TableLayoutPanelCellBorderStyle.None;
        _kpiGrid.Paint += OnKpiGridPaint;

        _activeProjectsCell = new KpiCell("ACTIVE PROJECTS", "view active →", () => DrillDownRequested?.Invoke(this, ("projects", "ActiveOnly")));
        _pendingDeliverablesCell = new KpiCell("PENDING DELIVERABLES", "view pending →", () => DrillDownRequested?.Invoke(this, ("projects", "HasPendingDeliverables")));
        _unpaidBalanceCell = new KpiCell("TOTAL UNPAID BALANCE", "view unpaid →", () => DrillDownRequested?.Invoke(this, ("invoices", "UnpaidOnly")));
        _overdueInvoicesCell = new KpiCell("OVERDUE INVOICES", "view overdue →", () => DrillDownRequested?.Invoke(this, ("invoices", "OverdueOnly")), supportsCriticalAlert: true);

        ConfigureKpiGridLayout(compactTwoByTwo: false);

        var overviewSpacer = new Panel { Dock = DockStyle.Top, Height = 28 };

        _deadlinesSectionLabel.Dock = DockStyle.Top;
        _deadlinesSectionLabel.Height = 28;
        _deadlinesSectionLabel.TextAlign = ContentAlignment.BottomLeft;
        _deadlinesRule.Dock = DockStyle.Top;
        _deadlinesRule.Height = 1;

        _deadlinesList.Dock = DockStyle.Top;
        _deadlinesList.AutoSize = true;
        _deadlinesList.FlowDirection = FlowDirection.TopDown;
        _deadlinesList.WrapContents = false;
        _deadlinesList.Padding = new Padding(0, 8, 0, 12);

        _deadlinesEmptyLabel.AutoSize = true;
        _deadlinesEmptyLabel.Text = "No upcoming project deadlines in the next 7 days.";

        var deadlinesSpacer = new Panel { Dock = DockStyle.Top, Height = 20 };

        _overdueSectionLabel.Dock = DockStyle.Top;
        _overdueSectionLabel.Height = 28;
        _overdueSectionLabel.TextAlign = ContentAlignment.BottomLeft;
        _overdueRule.Dock = DockStyle.Top;
        _overdueRule.Height = 1;

        _overdueList.Dock = DockStyle.Top;
        _overdueList.AutoSize = true;
        _overdueList.FlowDirection = FlowDirection.TopDown;
        _overdueList.WrapContents = false;
        _overdueList.Padding = new Padding(0, 8, 0, 12);

        _overdueEmptyLabel.AutoSize = true;
        _overdueEmptyLabel.Text = "No overdue invoices.";

        // Reverse visual order for Dock = Top.
        Controls.Add(_overdueList);
        Controls.Add(_overdueRule);
        Controls.Add(_overdueSectionLabel);
        Controls.Add(deadlinesSpacer);
        Controls.Add(_deadlinesList);
        Controls.Add(_deadlinesRule);
        Controls.Add(_deadlinesSectionLabel);
        Controls.Add(overviewSpacer);
        Controls.Add(_kpiGrid);
        Controls.Add(_overviewRule);
        Controls.Add(_overviewSectionLabel);
        Controls.Add(_headerPanel);

        _subscription = _eventBus.SubscribeAll(OnDomainEventReceived);
        RefreshData();
    }

    public event EventHandler<(string ViewKey, string? Preset)>? DrillDownRequested;

    public event EventHandler? QuickAddClientRequested;

    public event EventHandler? QuickAddProjectRequested;

    public event EventHandler? QuickAddInvoiceRequested;

    public bool HasUnsavedChanges => false;

    internal bool IsCompactKpiGrid => _isCompactKpiGrid;

    internal DashboardSummary CurrentSummary => _currentSummary;

    internal string UnpaidStatText => _unpaidBalanceCell.HeroText;

    internal int DeadlinesRowCountForTest =>
        _currentSummary.UpcomingDeadlines.Count == 0 ? 0 : _deadlinesList.Controls.Count;

    internal int OverdueRowCountForTest =>
        _currentSummary.OverdueInvoices.Count == 0 ? 0 : _overdueList.Controls.Count;

    internal bool IsOverdueCriticalAlertActiveForTest => _overdueInvoicesCell.IsCriticalAlertActive;

    internal void TriggerKpiDrillDownForTest(string preset)
    {
        switch (preset)
        {
            case "ActiveOnly":
                _activeProjectsCell.TriggerClick();
                break;
            case "HasPendingDeliverables":
                _pendingDeliverablesCell.TriggerClick();
                break;
            case "UnpaidOnly":
                _unpaidBalanceCell.TriggerClick();
                break;
            case "OverdueOnly":
                _overdueInvoicesCell.TriggerClick();
                break;
        }
    }

    public void SetReducedMotion(bool reducedMotion)
    {
        _reducedMotion = reducedMotion;
        if (_typography is not null)
        {
            _overdueInvoicesCell.ApplyTheme(_palette, _typography, _reducedMotion);
        }
    }

    public void RefreshData()
    {
        if (_invoiceService is not null && !_isSyncingOverdue)
        {
            _isSyncingOverdue = true;
            try
            {
                _ = _invoiceService.RefreshOverdueStatuses();
            }
            finally
            {
                _isSyncingOverdue = false;
            }
        }

        var profileResult = _studioService.GetProfile();
        if (profileResult.IsSuccess && profileResult.Data is not null && !string.IsNullOrWhiteSpace(profileResult.Data.CurrencySymbol))
        {
            _currencySymbol = profileResult.Data.CurrencySymbol;
        }

        var summaryResult = _dashboardService.GetSummary();
        if (!summaryResult.IsSuccess || summaryResult.Data is null)
        {
            return;
        }

        _currentSummary = summaryResult.Data;
        _activeProjectsCell.SetValue(_currentSummary.ActiveProjectsCount.ToString("00"));
        _pendingDeliverablesCell.SetValue(_currentSummary.PendingDeliverablesCount.ToString("00"));
        _unpaidBalanceCell.SetValue($"{_currencySymbol}{_currentSummary.TotalUnpaidAmount:N2}");
        _overdueInvoicesCell.SetValue(_currentSummary.OverdueInvoicesCount.ToString("00"), showCriticalAlert: _currentSummary.OverdueInvoicesCount > 0);

        RebuildActionLists();
    }

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _palette = palette;
        _typography = typography;
        BackColor = palette.Background;
        _headerPanel.BackColor = palette.Background;

        _titleLabel.Font = typography.PageTitle;
        _titleLabel.ForeColor = palette.Ink;
        _titleLabel.BackColor = palette.Background;
        _titleLabel.Text = typography.FormatDisplayText("dashboard");

        _quickAddClientBtn.ApplyTheme(palette, typography);
        _quickAddProjectBtn.ApplyTheme(palette, typography);
        _quickAddInvoiceBtn.ApplyTheme(palette, typography);

        _overviewSectionLabel.Font = typography.SectionHeader;
        _overviewSectionLabel.ForeColor = palette.TextMuted;
        _overviewSectionLabel.BackColor = palette.Background;
        _overviewSectionLabel.Text = typography.FormatDisplayText("01 — overview");
        _overviewRule.BackColor = palette.Gray200;

        _deadlinesSectionLabel.Font = typography.SectionHeader;
        _deadlinesSectionLabel.ForeColor = palette.TextMuted;
        _deadlinesSectionLabel.BackColor = palette.Background;
        _deadlinesSectionLabel.Text = typography.FormatDisplayText("02 — upcoming deadlines");
        _deadlinesRule.BackColor = palette.Gray200;
        _deadlinesList.BackColor = palette.Background;
        _deadlinesEmptyLabel.Font = typography.BodyUI;
        _deadlinesEmptyLabel.ForeColor = palette.Gray500;
        _deadlinesEmptyLabel.BackColor = palette.Background;

        _overdueSectionLabel.Font = typography.SectionHeader;
        _overdueSectionLabel.ForeColor = palette.TextMuted;
        _overdueSectionLabel.BackColor = palette.Background;
        _overdueSectionLabel.Text = typography.FormatDisplayText("03 — overdue invoices");
        _overdueRule.BackColor = palette.Gray200;
        _overdueList.BackColor = palette.Background;
        _overdueEmptyLabel.Font = typography.BodyUI;
        _overdueEmptyLabel.ForeColor = palette.Gray500;
        _overdueEmptyLabel.BackColor = palette.Background;

        _kpiGrid.BackColor = palette.Background;
        _activeProjectsCell.ApplyTheme(palette, typography, _reducedMotion);
        _pendingDeliverablesCell.ApplyTheme(palette, typography, _reducedMotion);
        _unpaidBalanceCell.ApplyTheme(palette, typography, _reducedMotion);
        _overdueInvoicesCell.ApplyTheme(palette, typography, _reducedMotion);

        RebuildActionLists();
        _headerPanel.Invalidate();
        _kpiGrid.Invalidate();
    }

    public bool TrySaveChanges() => true;

    public void DiscardChanges()
    {
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        var compact = Width < 960;
        if (compact != _isCompactKpiGrid)
        {
            ConfigureKpiGridLayout(compact);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _subscription.Dispose();
        }
        base.Dispose(disposing);
    }

    private void ConfigureKpiGridLayout(bool compactTwoByTwo)
    {
        _isCompactKpiGrid = compactTwoByTwo;
        _kpiGrid.SuspendLayout();
        _kpiGrid.Controls.Clear();
        _kpiGrid.ColumnStyles.Clear();
        _kpiGrid.RowStyles.Clear();

        if (compactTwoByTwo)
        {
            _kpiGrid.ColumnCount = 2;
            _kpiGrid.RowCount = 2;
            _kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _kpiGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            _kpiGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            _kpiGrid.Height = 256;

            _kpiGrid.Controls.Add(_activeProjectsCell, 0, 0);
            _kpiGrid.Controls.Add(_pendingDeliverablesCell, 1, 0);
            _kpiGrid.Controls.Add(_unpaidBalanceCell, 0, 1);
            _kpiGrid.Controls.Add(_overdueInvoicesCell, 1, 1);
        }
        else
        {
            _kpiGrid.ColumnCount = 4;
            _kpiGrid.RowCount = 1;
            for (var i = 0; i < 4; i++)
            {
                _kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            }
            _kpiGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _kpiGrid.Height = 136;

            _kpiGrid.Controls.Add(_activeProjectsCell, 0, 0);
            _kpiGrid.Controls.Add(_pendingDeliverablesCell, 1, 0);
            _kpiGrid.Controls.Add(_unpaidBalanceCell, 2, 0);
            _kpiGrid.Controls.Add(_overdueInvoicesCell, 3, 0);
        }

        _kpiGrid.ResumeLayout();
        _kpiGrid.Invalidate();
    }

    private void OnKpiGridPaint(object? sender, PaintEventArgs e)
    {
        using var pen = new Pen(_palette.Gray200, 1f);
        var w = _kpiGrid.Width;
        var h = _kpiGrid.Height;
        e.Graphics.DrawLine(pen, 0, h - 1, w - 1, h - 1);

        if (_isCompactKpiGrid)
        {
            e.Graphics.DrawLine(pen, w / 2, 0, w / 2, h - 1);
            e.Graphics.DrawLine(pen, 0, h / 2, w - 1, h / 2);
        }
        else
        {
            e.Graphics.DrawLine(pen, w / 4, 0, w / 4, h - 1);
            e.Graphics.DrawLine(pen, w / 2, 0, w / 2, h - 1);
            e.Graphics.DrawLine(pen, (w * 3) / 4, 0, (w * 3) / 4, h - 1);
        }
    }

    private void RebuildActionLists()
    {
        _deadlinesList.SuspendLayout();
        DisposeDynamicRows(_deadlinesList, _deadlinesEmptyLabel);
        _deadlinesList.Controls.Clear();
        if (_currentSummary.UpcomingDeadlines.Count == 0)
        {
            _deadlinesList.Controls.Add(_deadlinesEmptyLabel);
        }
        else
        {
            foreach (var project in _currentSummary.UpcomingDeadlines)
            {
                _deadlinesList.Controls.Add(CreateListRow(
                    project.Title,
                    project.DueDate?.ToString("yyyy-MM-dd") ?? "No date",
                    project.Status.ToString().ToUpperInvariant(),
                    isCritical: false));
            }
        }
        _deadlinesList.ResumeLayout();

        _overdueList.SuspendLayout();
        DisposeDynamicRows(_overdueList, _overdueEmptyLabel);
        _overdueList.Controls.Clear();
        if (_currentSummary.OverdueInvoices.Count == 0)
        {
            _overdueList.Controls.Add(_overdueEmptyLabel);
        }
        else
        {
            foreach (var invoice in _currentSummary.OverdueInvoices)
            {
                _overdueList.Controls.Add(CreateListRow(
                    invoice.InvoiceNumber,
                    invoice.DueDate.ToString("yyyy-MM-dd"),
                    $"{invoice.CurrencySymbol}{invoice.RemainingBalance:N2} · OVERDUE",
                    isCritical: true));
            }
        }
        _overdueList.ResumeLayout();
    }

    private static void DisposeDynamicRows(Control container, Control preservedEmptyLabel)
    {
        for (var i = container.Controls.Count - 1; i >= 0; i--)
        {
            var child = container.Controls[i];
            if (!ReferenceEquals(child, preservedEmptyLabel))
            {
                child.Dispose();
            }
        }
    }

    private Panel CreateListRow(string primaryText, string dateText, string badgeText, bool isCritical)
    {
        var row = new Panel
        {
            Width = Math.Max(420, ClientSize.Width - 64),
            Height = 40,
            Margin = new Padding(0),
            BackColor = _palette.Background
        };

        row.Paint += (_, e) =>
        {
            using var pen = new Pen(_palette.Gray200, 1f);
            e.Graphics.DrawLine(pen, 0, row.Height - 1, row.Width - 1, row.Height - 1);
        };

        var primaryLabel = new Label
        {
            Text = primaryText,
            Font = _typography?.BodyUI ?? SystemFonts.DefaultFont,
            ForeColor = _palette.Ink,
            BackColor = _palette.Background,
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var dateLabel = new Label
        {
            Text = dateText,
            Font = _typography?.InputMono ?? SystemFonts.DefaultFont,
            ForeColor = _palette.TextMuted,
            BackColor = _palette.Background,
            Dock = DockStyle.Right,
            Width = 104,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var badgeHost = new Panel
        {
            Dock = DockStyle.Right,
            Width = isCritical ? 180 : 124,
            Padding = new Padding(4, 9, 0, 9),
            BackColor = _palette.Background
        };
        var badge = new StatusPillLabel
        {
            Text = badgeText,
            Variant = isCritical ? StatusBadgeVariant.CriticalAlert : StatusBadgeVariant.Neutral,
            Dock = DockStyle.Fill
        };
        if (_typography is not null)
        {
            badge.ApplyTheme(_palette, _typography, _reducedMotion);
        }
        badgeHost.Controls.Add(badge);

        row.Controls.Add(primaryLabel);
        row.Controls.Add(dateLabel);
        row.Controls.Add(badgeHost);
        return row;
    }

    private void OnDomainEventReceived(DomainEventEnvelope envelope)
    {
        if (IsDisposed)
        {
            return;
        }

        if (envelope.EventType is not (
            DomainEventTypes.StudioProfileUpdated or
            DomainEventTypes.StudioDatabaseRestored or
            DomainEventTypes.SystemDatabaseInitialized or
            DomainEventTypes.SystemMigrationApplied or
            DomainEventTypes.SystemDemoDataSeeded or
            DomainEventTypes.SystemDemoDataCleared or
            DomainEventTypes.ClientRecordCreated or
            DomainEventTypes.ClientRecordUpdated or
            DomainEventTypes.ClientRecordArchived or
            DomainEventTypes.ClientRecordUnarchived or
            DomainEventTypes.ProjectRecordCreated or
            DomainEventTypes.ProjectRecordUpdated or
            DomainEventTypes.ProjectStatusChanged or
            DomainEventTypes.ProjectDeliverableCreated or
            DomainEventTypes.ProjectDeliverableToggled or
            DomainEventTypes.ProjectDeliverableDeleted or
            DomainEventTypes.InvoiceRecordCreated or
            DomainEventTypes.InvoiceRecordUpdated or
            DomainEventTypes.InvoiceStatusIssued or
            DomainEventTypes.InvoiceStatusVoided or
            DomainEventTypes.InvoiceStatusOverdueDetected or
            DomainEventTypes.InvoicePaymentRecorded or
            DomainEventTypes.InvoiceStatusPaidInFull))
        {
            return;
        }

        if (IsHandleCreated && InvokeRequired)
        {
            try
            {
                BeginInvoke(RefreshData);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return;
        }

        RefreshData();
    }

    private sealed class KpiCell : Panel
    {
        private readonly Label _title = new();
        private readonly Label _hero = new();
        private readonly Label _footer = new();
        private readonly StatusPillLabel? _alertPill;
        private readonly Action _onClick;
        private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
        private bool _criticalAlertActive;

        public KpiCell(string titleText, string footerText, Action onClick, bool supportsCriticalAlert = false)
        {
            _onClick = onClick;
            Dock = DockStyle.Fill;
            Margin = new Padding(0);
            Padding = new Padding(16, 14, 16, 12);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleName = titleText;
            AccessibleRole = AccessibleRole.PushButton;
            SetStyle(ControlStyles.Selectable, true);

            _title.Text = titleText;
            _title.Location = new Point(16, 14);
            _title.AutoSize = true;
            _title.Cursor = Cursors.Hand;

            _hero.Text = "00";
            _hero.Location = new Point(16, 38);
            _hero.Size = new Size(210, 42);
            _hero.Cursor = Cursors.Hand;

            _footer.Text = footerText;
            _footer.Location = new Point(16, 92);
            _footer.AutoSize = true;
            _footer.Cursor = Cursors.Hand;

            Controls.Add(_title);
            Controls.Add(_hero);
            Controls.Add(_footer);

            if (supportsCriticalAlert)
            {
                _alertPill = new StatusPillLabel
                {
                    Text = "! OVERDUE",
                    Variant = StatusBadgeVariant.CriticalAlert,
                    Location = new Point(16, 88),
                    Width = 98,
                    Visible = false
                };
                _alertPill.Click += (_, _) => _onClick();
                _alertPill.MouseEnter += (_, _) => UpdateHoverFromPointer();
                _alertPill.MouseLeave += (_, _) => UpdateHoverFromPointer();
                Controls.Add(_alertPill);
            }

            Click += (_, _) => _onClick();
            _title.Click += (_, _) => _onClick();
            _hero.Click += (_, _) => _onClick();
            _footer.Click += (_, _) => _onClick();

            MouseEnter += (_, _) => UpdateHoverFromPointer();
            MouseLeave += (_, _) => UpdateHoverFromPointer();
            _title.MouseEnter += (_, _) => UpdateHoverFromPointer();
            _title.MouseLeave += (_, _) => UpdateHoverFromPointer();
            _hero.MouseEnter += (_, _) => UpdateHoverFromPointer();
            _hero.MouseLeave += (_, _) => UpdateHoverFromPointer();
            _footer.MouseEnter += (_, _) => UpdateHoverFromPointer();
            _footer.MouseLeave += (_, _) => UpdateHoverFromPointer();

            GotFocus += (_, _) => Invalidate();
            LostFocus += (_, _) => Invalidate();
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                e.Handled = true;
                _onClick();
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Focused)
            {
                using var pen = new Pen(_palette.ControlBorder, 1f);
                e.Graphics.DrawRectangle(pen, 2, 2, Math.Max(1, Width - 5), Math.Max(1, Height - 5));
            }
        }

        private void UpdateHoverFromPointer()
        {
            var isHovered = ClientRectangle.Contains(PointToClient(Cursor.Position));
            BackColor = isHovered ? _palette.HoverRowBack : _palette.Background;
        }

        public string HeroText => _hero.Text;

        public bool IsCriticalAlertActive => _criticalAlertActive;

        public void TriggerClick() => _onClick();

        public void SetValue(string text, bool showCriticalAlert = false)
        {
            _hero.Text = text;
            _criticalAlertActive = showCriticalAlert;
            if (_alertPill is not null)
            {
                _alertPill.Visible = showCriticalAlert;
                _footer.Visible = !showCriticalAlert;
            }
        }

        public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography, bool reducedMotion)
        {
            _palette = palette;
            BackColor = palette.Background;
            _title.Font = typography.MicroLabel;
            _title.ForeColor = palette.TextMuted;
            _title.BackColor = Color.Transparent;

            _hero.Font = typography.KpiHero;
            _hero.ForeColor = palette.Ink;
            _hero.BackColor = Color.Transparent;

            _footer.Font = typography.MicroLabel;
            _footer.ForeColor = palette.Gray500;
            _footer.BackColor = Color.Transparent;

            _alertPill?.ApplyTheme(palette, typography, reducedMotion);
        }
    }
}
