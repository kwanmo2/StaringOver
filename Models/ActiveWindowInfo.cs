using System.Drawing;

namespace StaringOver.Models;

public sealed record ActiveWindowInfo(IntPtr Handle, Rectangle Bounds);
