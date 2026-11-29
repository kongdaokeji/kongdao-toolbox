using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using KongdaoToolbox.Services;

namespace KongdaoToolbox.Controls;

/// <summary>
/// 节日彩蛋弹窗：每个节日的可点「小动作」。
/// 元旦的「放烟花」由主窗口叠加层接住；其余节日为随机祝福语。
/// 全部内容本地生成，无任何网络请求。
/// </summary>
public sealed partial class FestivalEggDialog : ContentDialog
{
    private readonly FestivalOccasion _occasion;
    private int _actionIndex = -1;

    public FestivalEggDialog(FestivalOccasion occasion)
    {
        InitializeComponent();
        _occasion = occasion;

        Title = FestivalCopy.DialogTitle(occasion);
        PrimaryButtonText = FestivalCopy.AcceptButton();
        CloseButtonText = FestivalCopy.CloseButton();
        HeroEmoji.Text = occasion.Definition.HeroEmoji;
        BodyText.Text = FestivalCopy.DialogBody(occasion.Definition);
        ActionButton.Content = FestivalCopy.ActionLabel(occasion.Definition);
    }

    private void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        _actionIndex++;
        if (_occasion.Definition.Id == FestivalCatalog.NewYear)
        {
            FestivalService.RequestFireworks();
        }

        ResultText.Text = FestivalCopy.ActionResult(_occasion.Definition, _actionIndex);
        ResultText.Visibility = Visibility.Visible;
    }
}
