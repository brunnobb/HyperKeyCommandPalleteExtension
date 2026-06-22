// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.CommandPalette.Extensions;

namespace HyperKeyCommandPalleteExtension;

[Guid("2e371914-d73f-4378-8d30-7228e285fec7")]
public sealed partial class HyperKeyCommandPalleteExtension : IExtension, IDisposable
{
    private readonly ManualResetEvent _extensionDisposedEvent;

    private readonly HyperKeyCommandPalleteExtensionCommandsProvider _provider = new();

    public HyperKeyCommandPalleteExtension(ManualResetEvent extensionDisposedEvent)
    {
        this._extensionDisposedEvent = extensionDisposedEvent;
        HyperKeyHookManager.StartHook();
    }

    public object? GetProvider(ProviderType providerType)
    {
        return providerType switch
        {
            ProviderType.Commands => _provider,
            _ => null,
        };
    }

    public void Dispose()
    {
        HyperKeyHookManager.StopHook();
        this._extensionDisposedEvent.Set();
    }
}
