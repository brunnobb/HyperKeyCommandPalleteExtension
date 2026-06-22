// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HyperKeyCommandPalleteExtension;

internal sealed partial class ActivateHyperKeyCommand : InvokableCommand
{
    private readonly HyperKeyCommandPalleteExtensionPage _page;

    public ActivateHyperKeyCommand(HyperKeyCommandPalleteExtensionPage page)
    {
        _page = page;
    }

    public override string Name => HyperKeyHookManager.IsEnabled ? "Deactivate HyperKey" : "Activate HyperKey";
    public override IconInfo Icon => new("\uE7E6"); // Power button icon

    public override CommandResult Invoke()
    {
        if (HyperKeyHookManager.IsEnabled)
        {
            HyperKeyHookManager.StopHook();
            _page.Refresh();
            return CommandResult.ShowToast("HyperKey Deactivated");
        }
        else
        {
            HyperKeyHookManager.StartHook();
            _page.Refresh();
            return CommandResult.ShowToast("HyperKey Activated");
        }
    }
}
