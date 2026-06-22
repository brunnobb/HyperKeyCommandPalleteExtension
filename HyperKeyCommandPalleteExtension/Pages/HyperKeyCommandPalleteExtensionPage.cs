// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HyperKeyCommandPalleteExtension;

internal sealed partial class HyperKeyCommandPalleteExtensionPage : ListPage
{
    private readonly SettingsManager _settingsManager;

    public HyperKeyCommandPalleteExtensionPage(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");
        Title = "HyperKey for CommandPallete";
        Name = "Open";
    }

    public override IListItem[] GetItems()
    {
        var command = new ActivateHyperKeyCommand(this);
        var settingsPage = new HyperKeySettingsPage(_settingsManager);
        return [
            new ListItem(command)
            {
                Title = command.Name,
                Subtitle = HyperKeyHookManager.GetStatusDescription()
            },
            new ListItem(settingsPage)
            {
                Title = "Settings",
                Subtitle = "Configure modifier keys and options",
                Icon = new IconInfo("\uE713")
            }
        ];
    }

    public void Refresh()
    {
        RaiseItemsChanged();
    }
}
