// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HyperKeyCommandPalleteExtension;

internal sealed class SettingsManager
{
    private readonly Settings _settings;

    public SettingsManager()
    {
        _settings = new Settings();

        var choices = new List<ChoiceSetSetting.Choice>
        {
            new("None (effectively disabled)", "None"),
            new("Caps Lock (⇪)", "CapsLock"),
            new("Left Ctrl", "LeftCtrl"),
            new("Left Shift", "LeftShift"),
            new("Left Alt", "LeftAlt"),
            new("Left Win", "LeftWin"),
            new("Right Ctrl", "RightCtrl"),
            new("Right Shift", "RightShift"),
            new("Right Alt", "RightAlt"),
            new("Right Win", "RightWin"),
            new("F1", "F1"),
            new("F2", "F2"),
            new("F3", "F3"),
            new("F4", "F4"),
            new("F5", "F5"),
            new("F6", "F6"),
            new("F7", "F7"),
            new("F8", "F8"),
            new("F9", "F9"),
            new("F10", "F10"),
            new("F11", "F11"),
            new("F12", "F12")
        };

        var modifierKey = new ChoiceSetSetting(
            "modifierKey",
            "Modifier Key",
            "Select the key to use as the HyperKey modifier",
            choices
        )
        {
            Value = "CapsLock"
        };

        var includeShiftKey = new ToggleSetting(
            "includeShiftKey",
            "Include shift key",
            "When hyper key is held, set if Shift is also pressed or not",
            true
        );

        _settings.Add(modifierKey);
        _settings.Add(includeShiftKey);

        // React to settings changes
        _settings.SettingsChanged += OnSettingsChanged;

        // Apply initial settings to hook manager
        ApplySettings();
    }

    public Settings Settings => _settings;

    public string ModifierKey =>
        _settings.GetSetting<string>("modifierKey") ?? "CapsLock";

    public bool IncludeShiftKey =>
        _settings.GetSetting<bool>("includeShiftKey");

    private void OnSettingsChanged(object sender, Settings args)
    {
        ApplySettings();
    }

    private void ApplySettings()
    {
        HyperKeyHookManager.UpdateSettings(ModifierKey, IncludeShiftKey);
    }
}
