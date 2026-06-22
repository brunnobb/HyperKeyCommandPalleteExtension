// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Microsoft.Win32;
using Windows.UI.ViewManagement;

namespace HyperKeyCommandPalleteExtension;

internal sealed partial class HyperKeyDockBand : ListItem
{
    private readonly UISettings _uiSettings;

    public HyperKeyDockBand(HyperKeyCommandPalleteExtensionPage page) : base(new ActivateHyperKeyCommand(page))
    {
        Title = "HyperKey";
        _uiSettings = new UISettings();
        UpdateState();

        // Reactively update whenever the active/inactive state changes
        HyperKeyHookManager.StateChanged += OnStateChanged;

        // Reactively update when the Windows Light/Dark theme changes
        try
        {
            _uiSettings.ColorValuesChanged += OnColorValuesChanged;
        }
        catch { }
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        UpdateState();
    }

    private void OnColorValuesChanged(UISettings sender, object args)
    {
        UpdateState();
    }

    private void UpdateState()
    {
        bool isActive = HyperKeyHookManager.IsEnabled;
        bool isDarkTheme = IsWindowsDarkTheme();

        string lightIconPath;
        string darkIconPath;

        if (isActive)
        {
            // Colored icons when active
            lightIconPath = "Assets\\ActiveLight.png";
            darkIconPath = "Assets\\ActiveDark.png";
            Subtitle = "Active";
        }
        else
        {
            // Greyscale icons when inactive
            lightIconPath = "Assets\\InactiveLight.png";
            darkIconPath = "Assets\\InactiveDark.png";
            Subtitle = "Inactive";
        }

        // Create a theme-aware IconInfo specifying separate light and dark theme assets
        Icon = IconHelpers.FromRelativePaths(lightIconPath, darkIconPath);
    }

    private static bool IsWindowsDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            if (value is int lightThemeValue)
            {
                return lightThemeValue == 0;
            }
        }
        catch { }
        return true; // Default to dark theme
    }
}
