using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace KongdaoToolbox.Services;

/// <summary>
/// 空岛品牌强调色单点注入。
/// 在 App 启动期将空岛品牌蓝覆盖进 <see cref="Application.Current.Resources.ThemeDictionaries"/>
/// 的 Light / Dark 主题字典，全站 XAML（{ThemeResource SystemAccentColor*}）与 C#（ThemeColors.*）
/// 读取路径自动跟随，无需逐文件硬编码颜色。
/// </summary>
internal static class BrandAccent
{
    // 空岛品牌蓝（决策 D2 确认值）
    // 主色 #2F79EA / 亮色 #5D9FFF / 深色主题主色 #1B5FE0
    // Light2 / Dark2 为保持对比度的一致派生值。
    private static readonly Color LightAccent = Color.FromArgb(255, 0x2F, 0x79, 0xEA);
    private static readonly Color LightAccentLight1 = Color.FromArgb(255, 0x5D, 0x9F, 0xFF);
    private static readonly Color LightAccentLight2 = Color.FromArgb(255, 0x8F, 0xB8, 0xFF);
    private static readonly Color LightAccentDark1 = Color.FromArgb(255, 0x1B, 0x5F, 0xE0);
    private static readonly Color LightAccentDark2 = Color.FromArgb(255, 0x16, 0x4F, 0xB8);

    private static readonly Color DarkAccent = Color.FromArgb(255, 0x61, 0xB5, 0xEF);
    private static readonly Color DarkAccentLight1 = Color.FromArgb(255, 0x81, 0xC8, 0xF8);
    private static readonly Color DarkAccentLight2 = Color.FromArgb(255, 0xA6, 0xD9, 0xFC);
    private static readonly Color DarkAccentDark1 = Color.FromArgb(255, 0x3E, 0x8F, 0xD6);
    private static readonly Color DarkAccentDark2 = Color.FromArgb(255, 0x2B, 0x6F, 0xB0);

    private static bool _applied;

    // 空岛玻璃令牌（对齐参考主题引擎 themes.json 的 silver 主题，色值@不透明度原样照搬）
    //   card  #1D2F44 @46%   panel #172732 @50%   rail #101E24 @66%
    //   border#CFEAFC @16%   highlight #74BEF1 @34%   bg base #07111C
    private static readonly Color GlassCard = Color.FromArgb(0xA6, 0x1D, 0x2F, 0x44);
    private static readonly Color GlassCardSecondary = Color.FromArgb(0x99, 0x18, 0x27, 0x39);
    private static readonly Color GlassStroke = Color.FromArgb(0x29, 0xCF, 0xEA, 0xFC);
    private static readonly Color SpaceControl = Color.FromArgb(0x4D, 0x61, 0xB5, 0xEF);

    /// <summary>
    /// 向 Light / Dark 主题字典覆盖 5 个强调色键。需在任意窗口创建前调用（建议 App 构造函数 InitializeComponent 之后）。
    /// 幂等：多次调用仅首次生效。
    /// </summary>
    public static void Apply()
    {
        if (_applied)
            return;

        try
        {
            var resources = Application.Current?.Resources;
            if (resources is null)
                return;

            ApplyToTheme(resources, "Light",
                LightAccent, LightAccentLight1, LightAccentLight2, LightAccentDark1, LightAccentDark2);
            ApplyToTheme(resources, "Dark",
                DarkAccent, DarkAccentLight1, DarkAccentLight2, DarkAccentDark1, DarkAccentDark2);

            ApplyDeepSpaceTheme(resources);

            _applied = true;
        }
        catch
        {
            // 注入失败不应阻断启动；退化为系统强调色。
        }
    }

    /// <summary>
    /// 深空玻璃主题：仅覆盖 Dark 字典的面板/背景/描边刷，让全站页面、卡片、侧栏
    /// 进入空岛安装器同款深空质感（用户切到浅色主题时不受影响）。
    /// </summary>
    private static void ApplyDeepSpaceTheme(ResourceDictionary resources)
    {
        if (!resources.ThemeDictionaries.TryGetValue("Dark", out var themeObj) || themeObj is not ResourceDictionary dark)
        {
            dark = new ResourceDictionary();
            resources.ThemeDictionaries["Dark"] = dark;
        }

        void Set(string key, Color color) => dark[key] = new SolidColorBrush(color);

        // 只覆盖「卡片/控件」这一层：这些是用户直接看到内容的地方，给深空玻璃质感。
        Set("CardBackgroundFillColorDefaultBrush", GlassCard);
        Set("CardBackgroundFillColorSecondaryBrush", GlassCardSecondary);
        Set("CardStrokeColorDefaultBrush", GlassStroke);
        Set("ControlFillColorDefaultBrush", SpaceControl);
        Set("ControlFillColorSecondaryBrush", SpaceControl);

        // 文字对比度兜底：玻璃底上默认的次级/三级灰在亮色背景会发虚，
        // 这里按参考主题的 textColor/mutedTextColor 令牌钉死。
        Set("TextFillColorPrimaryBrush", Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF));
        Set("TextFillColorSecondaryBrush", Color.FromArgb(0xFF, 0xDC, 0xEB, 0xF5));
        Set("TextFillColorTertiaryBrush", Color.FromArgb(0xFF, 0xAE, 0xCB, 0xDB));

        // 刻意**不**覆盖整页/大图层底色（ApplicationPageBackgroundThemeBrush、
        // SolidBackgroundFillColor*、LayerFillColor*）：这些键是窗口材质的兜底面，
        // 一旦写成近黑不透明色，Mica/Acrylic 就被整块盖住，界面变成死黑底，
        // 用户自定义壁纸也看不到（2026-12-03 实测：覆盖后壁纸完全消失）。
        // 侧栏/内容区保持透明，交给窗口材质透出桌面。
    }

    private static void ApplyToTheme(ResourceDictionary resources, string key,
        Color accent, Color light1, Color light2, Color dark1, Color dark2)
    {
        if (!resources.ThemeDictionaries.TryGetValue(key, out var themeObj) || themeObj is not ResourceDictionary theme)
        {
            theme = new ResourceDictionary();
            resources.ThemeDictionaries[key] = theme;
        }

        // 使用 SolidColorBrush 以同时兼容 XAML {ThemeResource} 与 C# 端读取 Color（ThemeColors.GetColor 两者皆支持）。
        theme["SystemAccentColor"] = new SolidColorBrush(accent);
        theme["SystemAccentColorLight1"] = new SolidColorBrush(light1);
        theme["SystemAccentColorLight2"] = new SolidColorBrush(light2);
        theme["SystemAccentColorDark1"] = new SolidColorBrush(dark1);
        theme["SystemAccentColorDark2"] = new SolidColorBrush(dark2);
    }
}
