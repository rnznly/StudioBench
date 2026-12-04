using System.Drawing;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.UI;

namespace StudioBench.Forms.Modals;

/// <summary>
/// Centered monochrome Add / Edit Client dialog (<c>CodeAnastasyaMinimal.md</c> §6.3.C)
/// wired directly to <see cref="IClientService"/> with dirty-form &amp; <c>Escape</c> protection.
/// </summary>
public sealed class ClientEditorModal : Form
{
    private readonly IClientService _clientService;
    private readonly int? _editingClientId;
    private readonly CodeAnastasyaPalette _palette;
    private readonly TypographyRegistry _typography;
    private readonly MonochromeErrorProvider _errorProvider = new();

    private readonly MonochromeInputField _fullNameField = new() { FieldLabel = "Full Name *", PlaceholderText = "e.g. Carla Mendoza", MaxInputLength = 100 };
    private readonly MonochromeInputField _companyField = new() { FieldLabel = "Company Name", PlaceholderText = "Optional studio or company", MaxInputLength = 120 };
    private readonly MonochromeInputField _emailField = new() { FieldLabel = "Email", PlaceholderText = "client@example.com", MaxInputLength = 150 };
    private readonly MonochromeInputField _phoneField = new() { FieldLabel = "Phone", PlaceholderText = "+63 917 555 0100", MaxInputLength = 30 };
    private readonly MonochromeInputField _notesField = new() { FieldLabel = "Notes", PlaceholderText = "Optional billing or engagement notes", IsMultiline = true, MaxInputLength = 1000 };
    private readonly Label _bannerLabel = new();
    private readonly MonochromeButton _saveButton = new() { Kind = MonochromeButtonKind.Primary };
    private readonly MonochromeButton _cancelButton = new() { Kind = MonochromeButtonKind.Secondary };

    private CreateClientRequest _baseline;
    private bool _dirtyTrackingEnabled;

    public ClientEditorModal(
        IClientService clientService,
        CodeAnastasyaPalette palette,
        TypographyRegistry typography,
        Client? existingClient = null)
    {
        ArgumentNullException.ThrowIfNull(clientService);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(typography);

        _clientService = clientService;
        _editingClientId = existingClient?.Id;
        _palette = palette;
        _typography = typography;

        _baseline = existingClient is null
            ? new CreateClientRequest()
            : new CreateClientRequest
            {
                FullName = existingClient.FullName,
                CompanyName = existingClient.CompanyName,
                Email = existingClient.Email,
                Phone = existingClient.Phone,
                Notes = existingClient.Notes
            };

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
            Text = typography.FormatDisplayText(existingClient is null ? "new client" : "edit client"),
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
            AccessibleName = "Close client dialog"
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

        var fields = new MonochromeInputField[] { _fullNameField, _companyField, _emailField, _phoneField, _notesField };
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
                }
            };
        }

        _cancelButton.Text = "cancel";
        _cancelButton.Size = new Size(92, 36);
        _cancelButton.ApplyTheme(palette, typography);
        _cancelButton.Click += (_, _) => AttemptCancelClose();

        _saveButton.Text = existingClient is null ? "create client" : "save client";
        _saveButton.Size = new Size(128, 36);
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
        // Dock = Top adds in reverse order visually.
        bodyStack.Controls.Add(footerPanel);
        bodyStack.Controls.Add(_notesField);
        bodyStack.Controls.Add(_phoneField);
        bodyStack.Controls.Add(_emailField);
        bodyStack.Controls.Add(_companyField);
        bodyStack.Controls.Add(_fullNameField);
        bodyStack.Controls.Add(_bannerLabel);

        Controls.Add(bodyStack);
        Controls.Add(headerPanel);

        LoadBaselineInputs();
        _dirtyTrackingEnabled = true;

        ModalDialogHelper.ClampModalToWorkingArea(this, null, 460, 520);
    }

    public Client? SavedClient { get; private set; }

    public bool HasUnsavedChanges =>
        !string.Equals(_fullNameField.Value, _baseline.FullName, StringComparison.Ordinal)
        || !string.Equals(_companyField.Value, _baseline.CompanyName ?? string.Empty, StringComparison.Ordinal)
        || !string.Equals(_emailField.Value, _baseline.Email ?? string.Empty, StringComparison.Ordinal)
        || !string.Equals(_phoneField.Value, _baseline.Phone ?? string.Empty, StringComparison.Ordinal)
        || !string.Equals(_notesField.Value, _baseline.Notes ?? string.Empty, StringComparison.Ordinal);

    internal void SetInputsForTest(string fullName, string? company = null, string? email = null, string? phone = null, string? notes = null)
    {
        _fullNameField.Value = fullName;
        _companyField.Value = company ?? string.Empty;
        _emailField.Value = email ?? string.Empty;
        _phoneField.Value = phone ?? string.Empty;
        _notesField.Value = notes ?? string.Empty;
    }

    internal string? GetFieldErrorForTest(string fieldName) => fieldName switch
    {
        "fullName" => _fullNameField.ErrorMessage,
        "companyName" => _companyField.ErrorMessage,
        "email" => _emailField.ErrorMessage,
        "phone" => _phoneField.ErrorMessage,
        "notes" => _notesField.ErrorMessage,
        _ => null
    };

    public bool TrySubmit()
    {
        ClearErrors();

        var request = new CreateClientRequest
        {
            FullName = _fullNameField.Value,
            CompanyName = _companyField.Value,
            Email = _emailField.Value,
            Phone = _phoneField.Value,
            Notes = _notesField.Value
        };

        var result = _editingClientId.HasValue
            ? _clientService.UpdateClient(_editingClientId.Value, request)
            : _clientService.CreateClient(request);

        if (result.IsSuccess && result.Data is not null)
        {
            SavedClient = result.Data;
            _baseline = new CreateClientRequest
            {
                FullName = result.Data.FullName,
                CompanyName = result.Data.CompanyName,
                Email = result.Data.Email,
                Phone = result.Data.Phone,
                Notes = result.Data.Notes
            };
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

        if (keyData == Keys.Enter && ActiveControl != _notesField.InnerTextBox)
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

    private void LoadBaselineInputs()
    {
        _fullNameField.Value = _baseline.FullName;
        _companyField.Value = _baseline.CompanyName ?? string.Empty;
        _emailField.Value = _baseline.Email ?? string.Empty;
        _phoneField.Value = _baseline.Phone ?? string.Empty;
        _notesField.Value = _baseline.Notes ?? string.Empty;
    }

    private void ClearErrors()
    {
        _errorProvider.Clear();
        _bannerLabel.Visible = false;
        _bannerLabel.Text = string.Empty;
        _fullNameField.ClearError();
        _companyField.ClearError();
        _emailField.ClearError();
        _phoneField.ClearError();
        _notesField.ClearError();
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
                    case "fullName":
                        _fullNameField.SetError(fieldError.Message);
                        break;
                    case "companyName":
                        _companyField.SetError(fieldError.Message);
                        break;
                    case "email":
                        _emailField.SetError(fieldError.Message);
                        break;
                    case "phone":
                        _phoneField.SetError(fieldError.Message);
                        break;
                    case "notes":
                        _notesField.SetError(fieldError.Message);
                        break;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(error.Message))
        {
            _bannerLabel.Text = $"! {error.Message.ToUpperInvariant()}";
            _bannerLabel.Visible = true;
        }
    }
}
