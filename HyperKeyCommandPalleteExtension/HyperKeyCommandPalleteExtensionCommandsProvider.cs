// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HyperKeyCommandPalleteExtension;

public partial class HyperKeyCommandPalleteExtensionCommandsProvider : CommandProvider
{
    private readonly SettingsManager _settingsManager;
    private readonly ICommandItem[] _commands;
    private readonly ICommandItem _wrappedBand;

    public HyperKeyCommandPalleteExtensionCommandsProvider()
    {
        DisplayName = "HyperKey for CommandPallete";
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");
        Id = "com.hyperkey";

        _settingsManager = new SettingsManager();
        Settings = _settingsManager.Settings;

        var mainPage = new HyperKeyCommandPalleteExtensionPage(_settingsManager);
        _commands = [
            new CommandItem(mainPage) { Title = DisplayName },
        ];

        var dockItem = new HyperKeyDockBand(mainPage);
        _wrappedBand = new WrappedDockItem(
            [dockItem],
            "com.hyperkey.dockBand",
            "HyperKey"
        );
    }

    public override ICommandItem[] TopLevelCommands()
    {
        return _commands;
    }

    public override ICommandItem[]? GetDockBands()
    {
        return [_wrappedBand];
    }

}
