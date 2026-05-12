namespace StaringOver.Models;

public sealed record HotkeyRegistrationStatus(bool IsRegistered, string? ErrorMessage)
{
    public static HotkeyRegistrationStatus Disabled { get; } = new(false, null);
    public static HotkeyRegistrationStatus Registered { get; } = new(true, null);
}
