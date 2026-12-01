using System;
using Avalonia.Controls;
using ClassIsland.LiquidGlass.Models;

namespace ClassIsland.LiquidGlass.Backdrop;

/// <summary>
/// 按设置与平台能力挑选背景来源：
/// 实时桌面 → 壁纸 → 程序化色场，逐级降级。
/// </summary>
internal static class BackdropSourceFactory
{
    public static IBackdropSource Create(GlassSettings settings, Window? window)
    {
        var mode = (settings.BackdropMode ?? "auto").Trim().ToLowerInvariant();
        var handle = window?.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;

        switch (mode)
        {
            case "none":
                return new ProceduralBackdropSource();
            case "wallpaper":
                return new WallpaperBackdropSource();
            case "file":
                return new WallpaperBackdropSource(settings.BackdropImagePath);
            case "live":
                // 不排除自身窗口时，BitBlt 会抓到上一帧已经画好的玻璃和文字，
                // 折射再把它贴回去，文字会逐帧叠加成灰块/重影。宁可退化成静态壁纸，
                // 也不能把这种自捕获回环交给用户去发现。
                if (!settings.ExcludeWindowFromCapture)
                {
                    return new WallpaperBackdropSource();
                }

                return OperatingSystem.IsWindows()
                    ? new ScreenBackdropSource(handle, true)
                    : new ProceduralBackdropSource();
            default:
                // 「自动」不再默认去抓桌面：
                // BitBlt 屏幕 DC 会让合成器每帧同步渲染一遍整个桌面（30fps 时相当于每秒 30 次），
                // 叠加 SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE) 把本窗口踢出常规合成路径，
                // 结果就是拖动别的窗口时整台机器像卡住。抓桌面改成需要用户显式选择。
                return new WallpaperBackdropSource();
        }
    }
}
