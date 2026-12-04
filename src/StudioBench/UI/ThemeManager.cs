using System.Windows.Forms;
using Microsoft.Win32;
using StudioBench.Contracts;

namespace StudioBench.UI;

/// <summary>
/// Manages dual Light/Dark themes, automatic Windows High Contrast overrides, reduced-motion state,
/// and <c>ui-prefs.json</c> persistence.
/// </summary>
public sealed class ThemeManager : IDisposable
{
    private readonly UiPrefsStore _prefsStore;
    private readonly TypographyRegistry _typography;
    private readonly Func<bool> _isHighContrast;
    private readonly Func<bool> _isOsLightTheme;
    private readonly Func<bool> _isReducedMotion;
    private readonly bool _hookSystemEvents;
    private bool _disposed;

    public ThemeManager(
        UiPrefsStore? prefsStore = null,
        TypographyRegistry? typography = null,
        IAppLogger? logger = null,
        Func<bool>? isHighContrastOverride = null,
        Func<bool>? isOsLightThemeOverride = null,
        Func<bool>? isReducedMotionOverride = null,
        bool hookSystemEvents = true)
    {
        _prefsStore = prefsStore ?? new UiPrefsStore(logger: logger);
        _typography = typography ?? new TypographyRegistry(logger: logger);
        _isHighContrast = isHighContrastOverride ?? (() => SystemInformation.HighContrast);
        _isOsLightTheme = isOsLightThemeOverride ?? ReadWindowsAppsUseLightTheme;
        _isReducedMotion = isReducedMotionOverride ?? (() => !SystemInformation.UIEffectsEnabled);
        _hookSystemEvents = hookSystemEvents;

        CurrentMode = _prefsStore.LoadThemeMode();
        CurrentPalette = ResolvePalette(CurrentMode);

        if (_hookSystemEvents)
        {
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }
    }

    public event EventHandler? ThemeChanged;

    public ThemeMode CurrentMode { get; private set; }

    public CodeAnastasyaPalette CurrentPalette { get; private set; }

    public TypographyRegistry Typography => _typography;

    public bool ReducedMotion => _isReducedMotion();

    public string PaletteButtonLabel =>
        CurrentPalette.IsHighContrast
            ? "HIGH CONTRAST"
            : CurrentMode switch
            {
                ThemeMode.Light => "LIGHT",
                ThemeMode.Dark => "DARK",
                _ => "SYSTEM"
            };

    public string CompactPaletteButtonLabel =>
        CurrentPalette.IsHighContrast
            ? "HC"
            : CurrentMode switch
            {
                ThemeMode.Light => "LGT",
                ThemeMode.Dark => "DRK",
                _ => "SYS"
            };

    public void SetMode(ThemeMode mode)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var normalized = Enum.IsDefined(mode) ? mode : ThemeMode.System;
        var newPalette = ResolvePalette(normalized);
        var changed = normalized != CurrentMode || !Equals(newPalette, CurrentPalette);

        CurrentMode = normalized;
        CurrentPalette = newPalette;
        _prefsStore.TrySaveThemeMode(normalized);

        if (changed)
        {
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ThemeMode CycleMode()
    {
        var next = CurrentMode switch
        {
            ThemeMode.System => ThemeMode.Light,
            ThemeMode.Light => ThemeMode.Dark,
            _ => ThemeMode.System
        };
        SetMode(next);
        return next;
    }

    public void RefreshSystemPreference()
    {
        if (_disposed)
        {
            return;
        }

        var resolved = ResolvePalette(CurrentMode);
        if (!Equals(resolved, CurrentPalette))
        {
            CurrentPalette = resolved;
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private CodeAnastasyaPalette ResolvePalette(ThemeMode mode)
    {
        if (_isHighContrast())
        {
            return CodeAnastasyaPalette.CreateHighContrast();
        }

        return mode switch
        {
            ThemeMode.Light => CodeAnastasyaPalette.CreateLight(),
            ThemeMode.Dark => CodeAnastasyaPalette.CreateDark(),
            _ => _isOsLightTheme() ? CodeAnastasyaPalette.CreateLight() : CodeAnastasyaPalette.CreateDark()
        };
    }

    private static bool ReadWindowsAppsUseLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            if (value is int dword)
            {
                return dword != 0;
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            // Default cleanly to Light theme if registry access is restricted.
        }

        return true;
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General
            or UserPreferenceCategory.Accessibility
            or UserPreferenceCategory.Color
            or UserPreferenceCategory.VisualStyle)
        {
            RefreshSystemPreference();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_hookSystemEvents)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        }
        _typography.Dispose();
    }
}
