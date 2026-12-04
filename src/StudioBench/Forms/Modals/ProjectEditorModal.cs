using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.Services.Validation;
using StudioBench.UI;

namespace StudioBench.Forms.Modals;

/// <summary>
/// Centered monochrome Add / Edit Project dialog (<c>CodeAnastasyaMinimal.md</c> §6.3.C)
/// wired to <see cref="IProjectService"/> with dirty-form, <c>Escape</c>, and <see cref="MonochromeErrorProvider"/> protection.
/// </summary>
public sealed class ProjectEditorModal : Form
{
    private readonly IProjectService _projectService;
    private readonly IClientService _clientService;
    private readonly int? _editingProjectId;
    private readonly Project? _existingProject;
    private readonly CodeAnastasyaPalette _palette;
    private readonly TypographyRegistry _typography;
    private readonly MonochromeErrorProvider _errorProvider = new();

    private readonly Label _clientSectionLabel = new();
    private readonly Panel _clientBoxHost = new();
    private readonly ComboBox _clientCombo = new();
    private readonly Label _clientErrorLabel = new();
    private readonly List<ClientOption> _clientOptions = [];

    private readonly MonochromeInputField _titleField = new()
    {
        FieldLabel = "Project Title *",
        PlaceholderText = "e.g. Brand Identity System",
        MaxInputLength = 150
    };

    private readonly MonochromeInputField _categoryField = new()
    {
        FieldLabel = "Category",
        PlaceholderText = "Optional (Branding, Web, Video)",
        MaxInputLength = 60
    };

    private readonly Label _statusSectionLabel = new();
    private readonly Panel _statusBoxHost = new();
    private readonly ComboBox _statusCombo = new();
    private readonly Label _statusErrorLabel = new();
    private readonly List<ProjectStatus> _statusOptions = [];

    private readonly MonochromeInputField _agreedRateField = new()
    {
        FieldLabel = "Agreed Rate *",
        PlaceholderText = "0.00",
        MaxInputLength = 14
    };

    private readonly MonochromeInputField _maxRevisionsField = new()
    {
        FieldLabel = "Max Revisions *",
        PlaceholderText = "3",
        MaxInputLength = 2
    };

    private readonly MonochromeInputField _dueDateField = new()
    {
        FieldLabel = "Due Date (YYYY-MM-DD)",
        PlaceholderText = "Optional e.g. 2026-06-30",
        MaxInputLength = 10
    };

    private readonly Label _bannerLabel = new();
    private readonly MonochromeButton _saveButton = new() { Kind = MonochromeButtonKind.Primary };
    private readonly MonochromeButton _cancelButton = new() { Kind = MonochromeButtonKind.Secondary };

    private readonly string _baselineRateText;
    private readonly string _baselineMaxRevText;
    private readonly string _baselineDueDateText;
    private readonly int _baselineClientId;
    private readonly ProjectStatus _baselineStatus;
    private readonly string _baselineTitle;
    private readonly string _baselineCategory;
    private bool _dirtyTrackingEnabled;

    public ProjectEditorModal(
        IProjectService projectService,
        IClientService clientService,
        CodeAnastasyaPalette palette,
        TypographyRegistry typography,
        Project? existingProject = null,
        int? preselectedClientId = null)
    {
        ArgumentNullException.ThrowIfNull(projectService);
        ArgumentNullException.ThrowIfNull(clientService);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(typography);

        _projectService = projectService;
        _clientService = clientService;
        _existingProject = existingProject;
        _editingProjectId = existingProject?.Id;
        _palette = palette;
        _typography = typography;

        _baselineTitle = existingProject?.Title ?? string.Empty;
        _baselineCategory = existingProject?.Category ?? string.Empty;
        _baselineRateText = existingProject is null
            ? "0.00"
            : existingProject.AgreedRate.ToString("0.00", CultureInfo.InvariantCulture);
        _baselineMaxRevText = existingProject is null
            ? "3"
            : existingProject.MaxRevisions.ToString(CultureInfo.InvariantCulture);
        _baselineDueDateText = existingProject?.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
        _baselineStatus = existingProject?.Status ?? ProjectStatus.Lead;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoScroll = true;
        DoubleBuffered = true;
        KeyPreview = true;
        BackColor = palette.Background;
        Padding = new Padding(28);

        _errorProvider.ApplyTheme(palette);
        _errorProvider.Inner.ContainerControl = this;

        var titleLabel = new Label
        {
            Text = typography.FormatDisplayText(existingProject is null ? "new project" : "edit project"),
            Font = typography.Heading2,
            ForeColor = palette.Ink,
            BackColor = palette.Background,
            AutoSize = true,
            Dock = DockStyle.Left
        };

        var closeBtn = new MonochromeButton
        {
            Text = "×",
            Kind = MonochromeButtonKind.InlineLink,
            Size = new Size(32, 28),
            Dock = DockStyle.Right,
            AccessibleName = "Close project dialog"
        };
        closeBtn.ApplyTheme(palette, typography);
        closeBtn.Click += (_, _) => AttemptCancelClose();

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = palette.Background
        };
        headerPanel.Controls.Add(closeBtn);
        headerPanel.Controls.Add(titleLabel);

        _bannerLabel.Dock = DockStyle.Top;
        _bannerLabel.Height = 28;
        _bannerLabel.Font = typography.MicroLabel;
        _bannerLabel.ForeColor = palette.Ink;
        _bannerLabel.BackColor = palette.Gray50;
        _bannerLabel.Visible = false;
        _bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _bannerLabel.Padding = new Padding(8, 0, 8, 0);

        var clientPanel = BuildComboContainer(
            "CLIENT *",
            _clientSectionLabel,
            _clientBoxHost,
            _clientCombo,
            _clientErrorLabel);
        var statusPanel = BuildComboContainer(
            "STATUS *",
            _statusSectionLabel,
            _statusBoxHost,
            _statusCombo,
            _statusErrorLabel);

        PopulateClientsCombo(existingProject, preselectedClientId);
        _baselineClientId = SelectedClientId;
        PopulateStatusCombo(existingProject);
        _statusCombo.SelectedIndexChanged += (_, _) => ClearBanner();
        _clientCombo.SelectedIndexChanged += (_, _) =>
        {
            ClearComboError(_clientErrorLabel, _clientBoxHost);
            ClearBanner();
        };

        var fields = new MonochromeInputField[] { _titleField, _categoryField, _agreedRateField, _maxRevisionsField, _dueDateField };
        foreach (var field in fields)
        {
            field.Dock = DockStyle.Top;
            field.ApplyTheme(palette, typography);
            field.AttachErrorProvider(_errorProvider);
            field.InputTextChanged += (_, _) =>
            {
                if (_dirtyTrackingEnabled)
                {
                    field.ClearError();
                    ClearBanner();
                }
            };
        }

        _cancelButton.Text = "cancel";
        _cancelButton.Size = new Size(92, 36);
        _cancelButton.ApplyTheme(palette, typography);
        _cancelButton.Click += (_, _) => AttemptCancelClose();

        _saveButton.Text = existingProject is null ? "create project" : "save project";
        _saveButton.Size = new Size(136, 36);
        _saveButton.ApplyTheme(palette, typography);
        _saveButton.Click += (_, _) => TrySubmit();

        var footerPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 48,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = palette.Background
        };
        footerPanel.Controls.Add(_saveButton);
        footerPanel.Controls.Add(_cancelButton);

        var bodyStack = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = palette.Background,
            Padding = new Padding(0, 8, 0, 0)
        };
        bodyStack.Controls.Add(footerPanel);
        bodyStack.Controls.Add(_dueDateField);
        bodyStack.Controls.Add(_maxRevisionsField);
        bodyStack.Controls.Add(_agreedRateField);
        bodyStack.Controls.Add(statusPanel);
        bodyStack.Controls.Add(_categoryField);
        bodyStack.Controls.Add(_titleField);
        bodyStack.Controls.Add(clientPanel);
        bodyStack.Controls.Add(_bannerLabel);

        Controls.Add(bodyStack);
        Controls.Add(headerPanel);

        LoadBaselineInputs();
        _dirtyTrackingEnabled = true;

        ModalDialogHelper.ClampModalToWorkingArea(this, null, 480, 620);
    }

    public Project? SavedProject { get; private set; }

    public bool HasUnsavedChanges =>
        SelectedClientId != _baselineClientId
        || !string.Equals(_titleField.Value, _baselineTitle, StringComparison.Ordinal)
        || !string.Equals(_categoryField.Value, _baselineCategory, StringComparison.Ordinal)
        || SelectedStatus != _baselineStatus
        || !string.Equals(_agreedRateField.Value, _baselineRateText, StringComparison.Ordinal)
        || !string.Equals(_maxRevisionsField.Value, _baselineMaxRevText, StringComparison.Ordinal)
        || !string.Equals(_dueDateField.Value, _baselineDueDateText, StringComparison.Ordinal);

    private int SelectedClientId =>
        _clientCombo.SelectedIndex >= 0 && _clientCombo.SelectedIndex < _clientOptions.Count
            ? _clientOptions[_clientCombo.SelectedIndex].Client.Id
            : 0;

    private ProjectStatus SelectedStatus =>
        _statusCombo.SelectedIndex >= 0 && _statusCombo.SelectedIndex < _statusOptions.Count
            ? _statusOptions[_statusCombo.SelectedIndex]
            : _baselineStatus;

    internal void SetInputsForTest(
        int clientId,
        string title,
        string? category = null,
        ProjectStatus? status = null,
        string agreedRate = "0.00",
        string maxRevisions = "3",
        string? dueDate = null)
    {
        var clientIdx = _clientOptions.FindIndex(o => o.Client.Id == clientId);
        if (clientIdx >= 0)
        {
            _clientCombo.SelectedIndex = clientIdx;
        }

        _titleField.Value = title;
        _categoryField.Value = category ?? string.Empty;

        if (status.HasValue)
        {
            var statusIdx = _statusOptions.IndexOf(status.Value);
            if (statusIdx >= 0)
            {
                _statusCombo.SelectedIndex = statusIdx;
            }
        }

        _agreedRateField.Value = agreedRate;
        _maxRevisionsField.Value = maxRevisions;
        _dueDateField.Value = dueDate ?? string.Empty;
    }

    internal string? GetFieldErrorForTest(string fieldName) => fieldName switch
    {
        "clientId" => _clientErrorLabel.Visible ? _clientErrorLabel.Text : null,
        "title" => _titleField.ErrorMessage,
        "category" => _categoryField.ErrorMessage,
        "status" => _statusErrorLabel.Visible ? _statusErrorLabel.Text : null,
        "agreedRate" => _agreedRateField.ErrorMessage,
        "maxRevisions" => _maxRevisionsField.ErrorMessage,
        "dueDate" => _dueDateField.ErrorMessage,
        _ => null
    };

    public bool TrySubmit()
    {
        ClearErrors();

        var valid = true;

        if (SelectedClientId <= 0)
        {
            SetComboError(_clientErrorLabel, _clientBoxHost, "Client selection is required.");
            valid = false;
        }

        if (!decimal.TryParse(_agreedRateField.Value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var rate))
        {
            _agreedRateField.SetError("Enter a valid numeric rate.");
            valid = false;
        }

        if (!int.TryParse(_maxRevisionsField.Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxRevisions))
        {
            _maxRevisionsField.SetError("Enter a whole number between 0 and 99.");
            valid = false;
        }

        DateOnly? dueDate = null;
        var rawDueDate = _dueDateField.Value.Trim();
        if (rawDueDate.Length > 0)
        {
            if (!DateOnly.TryParseExact(rawDueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDue))
            {
                _dueDateField.SetError("Enter due date as YYYY-MM-DD.");
                valid = false;
            }
            else
            {
                dueDate = parsedDue;
            }
        }

        if (!valid)
        {
            ShowBanner("Check highlighted fields before saving.");
            return false;
        }

        var request = new CreateProjectRequest
        {
            ClientId = SelectedClientId,
            Title = _titleField.Value,
            Category = _categoryField.Value,
            Status = SelectedStatus,
            AgreedRate = rate,
            MaxRevisions = maxRevisions,
            DueDate = dueDate
        };

        var result = _editingProjectId.HasValue
            ? _projectService.UpdateProject(_editingProjectId.Value, request)
            : _projectService.CreateProject(request);

        if (result.IsSuccess && result.Data is not null)
        {
            SavedProject = result.Data;
            _dirtyTrackingEnabled = false;
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }

        ApplyErrorResponse(result.Error);
        return false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            AttemptCancelClose();
            return true;
        }

        if (keyData == Keys.Enter && !_clientCombo.DroppedDown && !_statusCombo.DroppedDown)
        {
            TrySubmit();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        RoundedDrawing.FillAndDrawRounded(
            e.Graphics,
            ClientRectangle,
            radius: 16,
            fill: _palette.Background,
            border: _palette.ControlBorder,
            borderWidth: 1f);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _errorProvider.Dispose();
        }
        base.Dispose(disposing);
    }

    private Panel BuildComboContainer(
        string labelText,
        Label sectionLabel,
        Panel boxHost,
        ComboBox combo,
        Label errorLabel)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(0, 0, 22, 0),
            BackColor = _palette.Background,
            Height = 60
        };

        sectionLabel.Text = labelText;
        sectionLabel.Dock = DockStyle.Top;
        sectionLabel.Height = Math.Max(16, _typography.MicroLabel.Height + 4);
        sectionLabel.Font = _typography.MicroLabel;
        sectionLabel.ForeColor = _palette.TextMuted;
        sectionLabel.BackColor = _palette.Background;
        sectionLabel.TextAlign = ContentAlignment.BottomLeft;
        sectionLabel.Padding = new Padding(0, 0, 0, 2);

        boxHost.Dock = DockStyle.Top;
        boxHost.Height = 34;
        boxHost.Padding = new Padding(8, 4, 8, 4);
        boxHost.BackColor = _palette.Background;
        boxHost.Paint += (_, e) =>
        {
            var hasErr = errorLabel.Visible;
            var border = (combo.Focused || hasErr) ? _palette.Ink : _palette.ControlBorder;
            RoundedDrawing.FillAndDrawRounded(e.Graphics, boxHost.ClientRectangle, 6, _palette.Gray50, border, 1f);
        };

        combo.Dock = DockStyle.Fill;
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.FlatStyle = FlatStyle.Flat;
        combo.Font = _typography.InputMono;
        combo.BackColor = _palette.Gray50;
        combo.ForeColor = _palette.Ink;
        combo.Enter += (_, _) => boxHost.Invalidate();
        combo.Leave += (_, _) => boxHost.Invalidate();
        boxHost.Controls.Add(combo);
        _errorProvider.Inner.SetIconPadding(boxHost, 4);

        errorLabel.Dock = DockStyle.Top;
        errorLabel.Height = Math.Max(16, _typography.MicroLabel.Height + 4);
        errorLabel.Font = _typography.MicroLabel;
        errorLabel.ForeColor = _palette.Ink;
        errorLabel.BackColor = _palette.Background;
        errorLabel.Visible = false;
        errorLabel.TextAlign = ContentAlignment.BottomLeft;

        panel.Controls.Add(errorLabel);
        panel.Controls.Add(boxHost);
        panel.Controls.Add(sectionLabel);
        UpdateComboPanelHeight(panel, sectionLabel, boxHost, errorLabel);
        return panel;
    }

    private void PopulateClientsCombo(Project? existingProject, int? preselectedClientId)
    {
        _clientOptions.Clear();
        _clientCombo.Items.Clear();

        var clientsResult = _clientService.ListClients(search: null, includeArchived: existingProject is not null);
        if (clientsResult.IsSuccess && clientsResult.Data is not null)
        {
            foreach (var client in clientsResult.Data)
            {
                // On edit, allow retaining the project's own archived client while hiding unrelated archived clients.
                if (client.IsArchived && existingProject?.ClientId != client.Id)
                {
                    continue;
                }

                var label = client.IsArchived
                    ? $"{client.FullName} (Archived)"
                    : string.IsNullOrWhiteSpace(client.CompanyName)
                        ? client.FullName
                        : $"{client.FullName} — {client.CompanyName}";

                _clientOptions.Add(new ClientOption(client, label));
                _clientCombo.Items.Add(label);
            }
        }

        if (_clientOptions.Count == 0)
        {
            _clientCombo.Items.Add("No active clients available");
            _clientCombo.SelectedIndex = 0;
            _clientCombo.Enabled = false;
            return;
        }

        var targetId = existingProject?.ClientId ?? preselectedClientId;
        var selectedIdx = targetId.HasValue
            ? _clientOptions.FindIndex(o => o.Client.Id == targetId.Value)
            : 0;
        _clientCombo.SelectedIndex = selectedIdx >= 0 ? selectedIdx : 0;
    }

    private void PopulateStatusCombo(Project? existingProject)
    {
        _statusOptions.Clear();
        _statusCombo.Items.Clear();

        var allStatuses = Enum.GetValues<ProjectStatus>();
        foreach (var candidate in allStatuses)
        {
            if (existingProject is not null &&
                candidate != existingProject.Status &&
                !ProjectValidators.IsTransitionAllowed(existingProject.Status, candidate))
            {
                continue;
            }

            _statusOptions.Add(candidate);
            _statusCombo.Items.Add(candidate.ToString());
        }

        var idx = _statusOptions.IndexOf(_baselineStatus);
        _statusCombo.SelectedIndex = idx >= 0 ? idx : 0;
    }

    private void LoadBaselineInputs()
    {
        _titleField.Value = _baselineTitle;
        _categoryField.Value = _baselineCategory;
        _agreedRateField.Value = _baselineRateText;
        _maxRevisionsField.Value = _baselineMaxRevText;
        _dueDateField.Value = _baselineDueDateText;
    }

    private void AttemptCancelClose()
    {
        if (!HasUnsavedChanges)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        var choice = DirtyChangesPrompt.ShowPrompt(this, _palette, _typography);
        if (choice == DialogResult.Yes)
        {
            TrySubmit();
        }
        else if (choice == DialogResult.No)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private void ClearBanner()
    {
        _bannerLabel.Visible = false;
        _bannerLabel.Text = string.Empty;
    }

    private void ShowBanner(string message)
    {
        _bannerLabel.Text = $"! {message.ToUpperInvariant()}";
        _bannerLabel.Visible = true;
    }

    private void SetComboError(Label errorLabel, Panel boxHost, string message)
    {
        errorLabel.Text = $"! {message.ToUpperInvariant()}";
        errorLabel.Visible = true;
        _errorProvider.SetError(boxHost, message);
        if (errorLabel.Parent is Panel container && container.Controls[^1] is Label sectionLabel)
        {
            UpdateComboPanelHeight(container, sectionLabel, boxHost, errorLabel);
        }
        boxHost.Invalidate();
    }

    private void ClearComboError(Label errorLabel, Panel boxHost)
    {
        errorLabel.Visible = false;
        errorLabel.Text = string.Empty;
        _errorProvider.SetError(boxHost, null);
        if (errorLabel.Parent is Panel container && container.Controls[^1] is Label sectionLabel)
        {
            UpdateComboPanelHeight(container, sectionLabel, boxHost, errorLabel);
        }
        boxHost.Invalidate();
    }

    private static void UpdateComboPanelHeight(Panel container, Label sectionLabel, Panel boxHost, Label errorLabel)
    {
        container.Height = sectionLabel.Height + boxHost.Height + (errorLabel.Visible ? errorLabel.Height : 0) + 4;
    }

    private void ClearErrors()
    {
        _errorProvider.Clear();
        ClearBanner();
        ClearComboError(_clientErrorLabel, _clientBoxHost);
        ClearComboError(_statusErrorLabel, _statusBoxHost);
        _titleField.ClearError();
        _categoryField.ClearError();
        _agreedRateField.ClearError();
        _maxRevisionsField.ClearError();
        _dueDateField.ClearError();
    }

    private void ApplyErrorResponse(ErrorResponse? error)
    {
        if (error is null)
        {
            return;
        }

        if (error.FieldErrors is not null)
        {
            foreach (var fieldError in error.FieldErrors)
            {
                switch (fieldError.Field)
                {
                    case "clientId":
                        SetComboError(_clientErrorLabel, _clientBoxHost, fieldError.Message);
                        break;
                    case "title":
                        _titleField.SetError(fieldError.Message);
                        break;
                    case "category":
                        _categoryField.SetError(fieldError.Message);
                        break;
                    case "status":
                        SetComboError(_statusErrorLabel, _statusBoxHost, fieldError.Message);
                        break;
                    case "agreedRate":
                        _agreedRateField.SetError(fieldError.Message);
                        break;
                    case "maxRevisions":
                        _maxRevisionsField.SetError(fieldError.Message);
                        break;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(error.Message))
        {
            ShowBanner(error.Message);
        }
    }

    private sealed record ClientOption(Client Client, string DisplayLabel);
}
