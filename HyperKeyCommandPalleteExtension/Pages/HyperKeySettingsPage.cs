// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HyperKeyCommandPalleteExtension;

internal sealed partial class HyperKeySettingsPage : ContentPage
{
    private readonly SettingsManager _settingsManager;

    public HyperKeySettingsPage(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
        Name = "Settings";
        Icon = new IconInfo("\uE713"); // Settings gear icon
        Title = "HyperKey Settings";
    }

    public override IContent[] GetContent()
    {
        return _settingsManager.Settings.ToContent();
    }
}
