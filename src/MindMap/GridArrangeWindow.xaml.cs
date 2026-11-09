using System.Windows;
using MindMap.Services.Layout;

namespace MindMap;

/// <summary>
/// 格子状に並べる数を尋ねるダイアログ。横に並べる数（列）か縦に並べる数（行）のどちらかを指定する。
///
/// 前に入れた指定は、アプリを閉じるまで覚えておく。同じ形の部分木をいくつも並べるとき、
/// 毎回入れ直さずに済むようにするため（ファイルには残さない）。
/// </summary>
public partial class GridArrangeWindow : Window
{
    private static GridArrangement? _last;

    private readonly int _childCount;

    public GridArrangeWindow(int childCount)
    {
        InitializeComponent();

        _childCount = childCount;
        CountText.Text = $"子ノード {childCount} 個を並べます。";

        // 初めては、正方形に近くなる列の数を出しておく。
        var initial = _last ?? new GridArrangement((int)Math.Ceiling(Math.Sqrt(childCount)), false);
        ByRowsOption.IsChecked = initial.ByRows;
        ByColumnsOption.IsChecked = !initial.ByRows;
        CountBox.Text = initial.Count.ToString();

        Loaded += (_, _) =>
        {
            CountBox.Focus();
            CountBox.SelectAll();
        };
    }

    /// <summary>決まった指定。取り消したときは null。</summary>
    public GridArrangement? Result { get; private set; }

    private GridArrangement? Parse() =>
        int.TryParse(CountBox?.Text.Trim(), out var count) && count > 0
            ? new GridArrangement(Math.Min(count, _childCount), ByRowsOption?.IsChecked == true)
            : null;

    private void Input_Changed(object sender, RoutedEventArgs e)
    {
        // 初期化の途中（InitializeComponent の中）でも呼ばれるので、まだ無い部品は飛ばす。
        if (PreviewText is null || OkButton is null || CountBox is null)
        {
            return;
        }

        if (Parse() is not { } grid)
        {
            PreviewText.Text = "1 以上の数を入れてください。";
            OkButton.IsEnabled = false;
            return;
        }

        var lines = (_childCount + grid.Count - 1) / grid.Count;
        var (columns, rows) = grid.ByRows ? (lines, grid.Count) : (grid.Count, lines);
        PreviewText.Text = $"→ {columns} 列 × {rows} 行";
        OkButton.IsEnabled = true;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (Parse() is not { } grid)
        {
            return;
        }

        _last = grid;
        Result = grid;
        DialogResult = true;
    }
}
