using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace KongdaoToolbox.Services;

/// <summary>
/// 空岛卡片 3D 交互特效（对齐空岛安装器）：
/// 鼠标跟随轻微倾斜（PlaneProjection）+ 悬停蓝色辉光描边。
///
/// <para>
/// 用法：挂到卡片根 Border 的 PointerEntered / PointerMoved / PointerExited。
/// 卡片由 GridView 虚拟化回收，退出时必须把原描边画刷还回去、并把 Projection 摘掉，
/// 否则复用的卡片会带着上一次的辉光或常驻合成层（一两百张卡片叠一起会明显吃帧）。
/// </para>
/// </summary>
public static class KdCardFx
{
    private const double MaxTilt = 6.0;

    // 空岛亮蓝半透明辉光，只创建一次
    private static readonly SolidColorBrush GlowBrush =
        new(Windows.UI.Color.FromArgb(0xB4, 0x5D, 0x9F, 0xFF));

    // 进入前的原描边：模板里是 {ThemeResource CardStrokeColorDefaultBrush}（局部值），
    // 直接用 ClearValue 会把它清成 null，卡片边框就消失了，所以必须存下来再还。
    private static readonly ConditionalWeakTable<Border, Brush?> OriginalBrush = new();

    public static void Enter(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border card)
            return;

        if (card.Projection is not PlaneProjection)
            card.Projection = new PlaneProjection { RotationX = 0, RotationY = 0 };

        // 只在没有记录时快照原描边：PointerEntered 正常不会连续触发两次，
        // 但跨虚拟化容器时可能漏掉 Exited，此时若再快照一次会把辉光笔刷当成原色存下来。
        if (!OriginalBrush.TryGetValue(card, out _))
        {
            OriginalBrush.Add(card, card.ReadLocalValue(Border.BorderBrushProperty) as Brush
                                   ?? card.BorderBrush);
        }
        card.BorderBrush = GlowBrush;

        Move(sender, e);
    }

    public static void Move(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border card || card.Projection is not PlaneProjection proj)
            return;
        var p = e.GetCurrentPoint(card).Position;
        double w = Math.Max(card.ActualWidth, 1);
        double h = Math.Max(card.ActualHeight, 1);
        double nx = p.X / w * 2 - 1;
        double ny = p.Y / h * 2 - 1;
        proj.RotationY = Math.Clamp(nx * MaxTilt, -MaxTilt, MaxTilt);
        proj.RotationX = Math.Clamp(-ny * MaxTilt, -MaxTilt, MaxTilt);
    }

    public static void Exit(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border card)
            return;

        // 摘掉 Projection：卡片回到无 3D 变换的普通元素，不再常驻合成层
        card.Projection = null;

        if (OriginalBrush.TryGetValue(card, out var brush))
        {
            card.BorderBrush = brush;   // null 也照样写回，等价于模板初始状态
            OriginalBrush.Remove(card);
        }
        else
        {
            card.ClearValue(Border.BorderBrushProperty);
        }
    }
}
