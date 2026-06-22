// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HyperKeyCommandPalleteExtension;

internal sealed partial class HyperKeyCommandPalleteExtensionPage : ListPage
{
    public HyperKeyCommandPalleteExtensionPage()
    {
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");
        Title = "HyperKey for CommandPallete";
        Name = "Open";
    }

    public override IListItem[] GetItems()
    {
        var command = new ActivateHyperKeyCommand(this);
        return [
            new ListItem(command)
            {
                Title = command.Name,
                Subtitle = HyperKeyHookManager.IsEnabled ? "HyperKey is ACTIVE (CapsLock holds Shift+Ctrl+Win+Alt)" : "HyperKey is INACTIVE"
            }
        ];
    }

    public void Refresh()
    {
        RaiseItemsChanged();
    }
}
