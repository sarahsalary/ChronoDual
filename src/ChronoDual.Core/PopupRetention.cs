using System;

namespace ChronoDual.Core;

/// <summary>Pure policy, independent of WPF and wall-clock changes.</summary>
public static class PopupRetention
{
    public const int IdleSeconds = 120;

    public static bool ShouldRelease(bool cached, bool visible, bool modal, bool immediate, TimeSpan hiddenFor)
        => cached && !visible && !modal && (immediate || hiddenFor >= TimeSpan.FromSeconds(IdleSeconds));
}
