# HyperKey PowerToys Command Palette Extension

A PowerToys Command Palette extension that adds **HyperKey** functionality to Windows. It allows you to use your `CapsLock` key as a powerful modifier key that simulates holding down `Ctrl + Shift + Alt + Win`.

---

## Features

- **HyperKey Modifier**: Hold `CapsLock` and press any other key (e.g. `CapsLock + C`) to trigger shortcuts bound to `Ctrl + Shift + Alt + Win + C`.
- **Quick Press (Toggle CapsLock)**: Press and release `CapsLock` quickly (within 300 ms) to toggle standard capitalization lock behavior.
- **Dynamic Command Palette Toggle**: A single "Activate/Deactivate HyperKey" command within the PowerToys Command Palette manages the hook.
- **Isolated Hook Process**: Runs in a dedicated background STA thread within the extension COM out-of-process server, keeping the PowerToys process clean and responsive.
- **Zero Orphaned Hooks**: The keyboard hook is automatically unregistered upon extension disposal or unloading.

---

## How It Works

### Architecture
The extension is built on top of the Microsoft Command Palette Extensions SDK and runs as an out-of-process WinRT COM server.

```
┌─────────────────────────────────┐
│     PowerToys Command Palette   │
└────────────────┬────────────────┘
                 │ (WinRT COM IPC)
┌────────────────▼────────────────┐
│   HyperKey COM Server Process   │
│  ┌───────────────────────────┐  │
│  │    Extension Page & UI    │  │
│  └───────────────────────────┘  │
│  ┌───────────────────────────┐  │
│  │   HyperKey Hook Thread    │  │
│  │   - WH_KEYBOARD_LL        │  │
│  │   - STA Message Pump      │  │
│  └───────────────────────────┘  │
└─────────────────────────────────┘
```

### Low-Level Hook (`WH_KEYBOARD_LL`)
1. **Activation**: When "Activate HyperKey" is invoked, the extension starts a dedicated background thread configured with a Win32 message loop (`GetMessage`) and registers a low-level keyboard hook.
2. **Press Interception**: When `CapsLock` is pressed down, the hook swallows the keypress, records the start time, and uses `SendInput` to simulate key downs for `Left Ctrl`, `Left Shift`, `Left Win`, and `Left Alt`.
3. **Release Interception**: When `CapsLock` is released, the hook releases the simulated modifier keys. If the press duration was under 300 ms and no other keys were pressed, a simulated Caps Lock key cycle (down/up) is sent to toggle standard capitalization lock.
4. **Recursion Prevention**: Simulated keystrokes sent by the extension are flagged with a unique signature in `dwExtraInfo`. The hook intercepts these and passes them along directly to avoid recursive loops.

---

## Getting Started

### Prerequisites
- Windows 10 or 11
- .NET 10 SDK
- PowerToys (with Command Palette enabled)

### Build and Run
1. Open the solution in Visual Studio or your preferred C# IDE, or use the .NET CLI:
   ```bash
   dotnet build
   ```
2. Build and deploy the project. (To register the COM server, ensure the MSIX package is deployed or run in development mode).
3. Open the **Command Palette** in PowerToys.
4. Search for and select **"Reload Command Palette extensions"**.
5. Locate the **"HyperKey for CommandPallete"** page to activate the hook.
