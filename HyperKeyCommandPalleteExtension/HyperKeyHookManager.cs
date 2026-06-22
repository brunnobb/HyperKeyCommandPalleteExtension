// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace HyperKeyCommandPalleteExtension;

public static class HyperKeyHookManager
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;
    private const uint WM_QUIT = 0x0012;

    private const ushort VK_CAPITAL = 0x14;
    private const ushort VK_LSHIFT = 0xA0;
    private const ushort VK_RSHIFT = 0xA1;
    private const ushort VK_LCONTROL = 0xA2;
    private const ushort VK_RCONTROL = 0xA3;
    private const ushort VK_LMENU = 0xA4; // Left Alt
    private const ushort VK_RMENU = 0xA5; // Right Alt
    private const ushort VK_LWIN = 0x5B;
    private const ushort VK_RWIN = 0x5C;
    private const ushort VK_SHIFT = 0x10;
    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_MENU = 0x12;

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    // Use a unique signature in dwExtraInfo to prevent processing our own simulated events
    private static readonly IntPtr HYPERKEY_EXTRA_INFO = new(0x12345678);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUT_UNION
    {
        [FieldOffset(0)]
        public MOUSEINPUT mi;
        [FieldOffset(0)]
        public KEYBDINPUT ki;
        [FieldOffset(0)]
        public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUT_UNION U;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr Hwnd;
        public uint Message;
        public IntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public POINT Pt;
        public uint Private;
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint idThread, uint Msg, IntPtr wParam, IntPtr lParam);

    private static readonly object _lock = new();
    
    public static event EventHandler? StateChanged;
    
    private static bool _isEnabled;
    private static Thread? _hookThread;
    private static volatile uint _hookThreadId;
    private static IntPtr _hookHandle = IntPtr.Zero;
    private static LowLevelKeyboardProc? _hookProc;

    // Configurable state
    private static ushort _modifierVk = VK_CAPITAL;
    private static bool _includeShift = true;
    private static string _modifierKeyName = "CapsLock";

    // Hook tracking state
    private static bool _isHolding;
    private static bool _anyOtherKeyPressed;
    private static DateTime _pressStartTime;

    public static bool IsEnabled
    {
        get
        {
            lock (_lock)
            {
                return _isEnabled;
            }
        }
    }

    public static void UpdateSettings(string modifierKey, bool includeShiftKey)
    {
        lock (_lock)
        {
            ushort newVk = MapKeyToVk(modifierKey);
            bool newShift = includeShiftKey;

            if (_isHolding && (newVk != _modifierVk || newShift != _includeShift))
            {
                // Release the simulated hold of the old key combination
                SimulateHyperKeyHold(false);
                _isHolding = false;
            }

            _modifierVk = newVk;
            _includeShift = newShift;
            _modifierKeyName = modifierKey;
        }
    }

    public static string GetStatusDescription()
    {
        lock (_lock)
        {
            if (!_isEnabled)
            {
                return "HyperKey is INACTIVE";
            }

            if (_modifierVk == 0)
            {
                return "HyperKey is ACTIVE (None - effectively disabled)";
            }

            string keyName = _modifierKeyName switch
            {
                "CapsLock" => "CapsLock",
                "LeftCtrl" => "Left Ctrl",
                "LeftShift" => "Left Shift",
                "LeftAlt" => "Left Alt",
                "LeftWin" => "Left Win",
                "RightCtrl" => "Right Ctrl",
                "RightShift" => "Right Shift",
                "RightAlt" => "Right Alt",
                "RightWin" => "Right Win",
                _ => _modifierKeyName
            };

            string modifiers = _includeShift ? "Shift+Ctrl+Win+Alt" : "Ctrl+Win+Alt";
            return $"HyperKey is ACTIVE ({keyName} holds {modifiers})";
        }
    }

    public static void StartHook()
    {
        lock (_lock)
        {
            if (_isEnabled) return;

            _hookThread = new Thread(HookThreadProc)
            {
                IsBackground = true,
                Name = "HyperKey Hook Thread"
            };
            _hookThread.SetApartmentState(ApartmentState.STA);
            _hookThread.Start();
            _isEnabled = true;
            StateChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public static void StopHook()
    {
        lock (_lock)
        {
            if (!_isEnabled) return;

            if (_isHolding)
            {
                _isHolding = false;
                SimulateHyperKeyHold(false);
            }

            if (_hookThreadId != 0)
            {
                PostThreadMessage(_hookThreadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
                _hookThreadId = 0;
            }

            _isEnabled = false;
            StateChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    private static void HookThreadProc()
    {
        _hookThreadId = GetCurrentThreadId();
        _hookProc = HookCallback;
        _hookHandle = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, IntPtr.Zero, 0);

        if (_hookHandle == IntPtr.Zero)
        {
            lock (_lock)
            {
                _isEnabled = false;
                _hookThreadId = 0;
                StateChanged?.Invoke(null, EventArgs.Empty);
            }
            return;
        }

        MSG msg;
        while (GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        if (_hookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }
        _hookProc = null;
    }

    private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var kbd = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);

            // Bypass hook logic if the event is simulated by us
            if (kbd.dwExtraInfo == HYPERKEY_EXTRA_INFO)
            {
                return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
            }

            ushort targetVk;
            lock (_lock)
            {
                targetVk = _modifierVk;
            }

            if (targetVk != 0 && kbd.vkCode == targetVk)
            {
                bool isKeyDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
                bool isKeyUp = wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP;

                if (isKeyDown)
                {
                    if (!_isHolding)
                    {
                        _isHolding = true;
                        _anyOtherKeyPressed = false;
                        _pressStartTime = DateTime.UtcNow;

                        // Simulate remapped modifier hold
                        SimulateHyperKeyHold(true);
                    }
                    return new IntPtr(1); // Swallow physical key down
                }
                else if (isKeyUp)
                {
                    if (_isHolding)
                    {
                        _isHolding = false;

                        // Simulate remapped modifier release
                        SimulateHyperKeyHold(false);

                        var duration = DateTime.UtcNow - _pressStartTime;
                        if (duration.TotalMilliseconds < 300 && !_anyOtherKeyPressed)
                        {
                            // Toggle/activate original key function
                            SendKeyTapped(targetVk);
                        }
                    }
                    return new IntPtr(1); // Swallow physical key up
                }
            }
            else
            {
                bool isKeyDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
                if (isKeyDown && _isHolding)
                {
                    if (!IsModifierKey(kbd.vkCode))
                    {
                        _anyOtherKeyPressed = true;
                    }
                }
            }
        }

        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private static bool IsModifierKey(uint vkCode)
    {
        return vkCode == VK_LSHIFT || vkCode == VK_RSHIFT || vkCode == VK_SHIFT ||
               vkCode == VK_LCONTROL || vkCode == VK_RCONTROL || vkCode == VK_CONTROL ||
               vkCode == VK_LMENU || vkCode == VK_RMENU || vkCode == VK_MENU ||
               vkCode == VK_LWIN || vkCode == VK_RWIN;
    }

    private static void SimulateHyperKeyHold(bool press)
    {
        bool includeShift;
        lock (_lock)
        {
            includeShift = _includeShift;
        }

        ushort[] keys = includeShift 
            ? [VK_LCONTROL, VK_LSHIFT, VK_LWIN, VK_LMENU]
            : [VK_LCONTROL, VK_LWIN, VK_LMENU];

        INPUT[] inputs = new INPUT[keys.Length];

        for (int i = 0; i < keys.Length; i++)
        {
            inputs[i] = new INPUT
            {
                type = INPUT_KEYBOARD,
                U = new INPUT_UNION
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = keys[i],
                        wScan = 0,
                        dwFlags = press ? 0 : KEYEVENTF_KEYUP,
                        time = 0,
                        dwExtraInfo = HYPERKEY_EXTRA_INFO
                    }
                }
            };
        }

        _ = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    private static void SendKeyTapped(ushort vk)
    {
        INPUT[] inputs = new INPUT[2];
        inputs[0] = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new INPUT_UNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    wScan = 0,
                    dwFlags = 0, // Key down
                    time = 0,
                    dwExtraInfo = HYPERKEY_EXTRA_INFO
                }
            }
        };
        inputs[1] = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new INPUT_UNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    wScan = 0,
                    dwFlags = KEYEVENTF_KEYUP,
                    time = 0,
                    dwExtraInfo = HYPERKEY_EXTRA_INFO
                }
            }
        };

        _ = SendInput(2, inputs, Marshal.SizeOf<INPUT>());
    }

    private static ushort MapKeyToVk(string keyName)
    {
        return keyName switch
        {
            "CapsLock" => VK_CAPITAL,
            "LeftCtrl" => VK_LCONTROL,
            "LeftShift" => VK_LSHIFT,
            "LeftAlt" => VK_LMENU,
            "LeftWin" => VK_LWIN,
            "RightCtrl" => VK_RCONTROL,
            "RightShift" => VK_RSHIFT,
            "RightAlt" => VK_RMENU,
            "RightWin" => VK_RWIN,
            "F1" => 0x70,
            "F2" => 0x71,
            "F3" => 0x72,
            "F4" => 0x73,
            "F5" => 0x74,
            "F6" => 0x75,
            "F7" => 0x76,
            "F8" => 0x77,
            "F9" => 0x78,
            "F10" => 0x79,
            "F11" => 0x7A,
            "F12" => 0x7B,
            _ => 0 // None or invalid
        };
    }
}
