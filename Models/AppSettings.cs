namespace StaringOver.Models;

public sealed class AppSettings
{
    public bool IsEnabled { get; set; } = true;
    public DimmingMode DimmingMode { get; set; } = DimmingMode.Solid;
    public double DimmingOpacity { get; set; } = 0.35;
    public byte DimColorRed { get; set; } = 0;
    public byte DimColorGreen { get; set; } = 0;
    public byte DimColorBlue { get; set; } = 0;
    public bool LaunchAtLogin { get; set; }
    public bool HotkeyEnabled { get; set; } = true;
    public uint HotkeyModifiers { get; set; } = StaringOver.Native.NativeMethods.MOD_CONTROL | StaringOver.Native.NativeMethods.MOD_ALT;
    public uint HotkeyVirtualKey { get; set; } = StaringOver.Native.NativeMethods.VK_D;
    public int AnimationMilliseconds { get; set; } = 250;

    public AppSettings Clone()
    {
        return new AppSettings
        {
            IsEnabled = IsEnabled,
            DimmingMode = DimmingMode,
            DimmingOpacity = DimmingOpacity,
            DimColorRed = DimColorRed,
            DimColorGreen = DimColorGreen,
            DimColorBlue = DimColorBlue,
            LaunchAtLogin = LaunchAtLogin,
            HotkeyEnabled = HotkeyEnabled,
            HotkeyModifiers = HotkeyModifiers,
            HotkeyVirtualKey = HotkeyVirtualKey,
            AnimationMilliseconds = AnimationMilliseconds
        };
    }
}
