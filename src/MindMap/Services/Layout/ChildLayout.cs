namespace MindMap.Services.Layout;

/// <summary>子ノードの並べ方。</summary>
public enum LayoutOrientation
{
    /// <summary>親の右に、縦一列に積む。</summary>
    Vertical,

    /// <summary>親の下に、横一列に並べる。</summary>
    Horizontal,
}

/// <summary>
/// 直接の子だけを 1 列（または格子状）に並べる位置を決める。
///
/// ここには画面も ViewModel も出てこない。入れた数値から位置が決まるだけなので、
/// 画面を出さずに実測できる。並べた結果をノードへ入れる・1 回の Undo にまとめるのは
/// 呼ぶ側（<c>DocumentViewModel</c>）の仕事。
///
/// 大きさは<b>倍率を掛けたあと</b>の値（WorldWidth / WorldHeight）を渡すこと。
/// 縮めた子は画面上でも小さいので、実測値のまま渡すと間が空きすぎる。
/// </summary>
public static class ChildLayout
{
    /// <param name="children">並べる順に並べた、子の画面上の大きさ。</param>
    /// <returns>子ごとの、キャンバス上の絶対位置（左上）。</returns>
    public static List<(double X, double Y)> Arrange(
        LayoutOrientation orientation,
        double parentX,
        double parentY,
        double parentWidth,
        double parentHeight,
        IReadOnlyList<(double Width, double Height)> children,
        double horizontalGap,
        double verticalGap)
    {
        var result = new List<(double X, double Y)>(children.Count);
        if (children.Count == 0)
        {
            return result;
        }

        if (orientation == LayoutOrientation.Vertical)
        {
            var x = parentX + parentWidth + horizontalGap;

            // 列の高さの合計が親の中心に来るようにする（上端を揃えるより、
            // 親から線が左右対称に出るぶん、どこに繋がっているか追いやすい）。
            var total = children.Sum(c => c.Height) + (verticalGap * (children.Count - 1));
            var y = Math.Max(0, parentY + (parentHeight / 2) - (total / 2));

            foreach (var (_, height) in children)
            {
                result.Add((x, y));
                y += height + verticalGap;
            }

            return result;
        }

        var top = parentY + parentHeight + verticalGap;
        var width = children.Sum(c => c.Width) + (horizontalGap * (children.Count - 1));
        var left = Math.Max(0, parentX + (parentWidth / 2) - (width / 2));

        foreach (var (childWidth, _) in children)
        {
            result.Add((left, top));
            left += childWidth + horizontalGap;
        }

        return result;
    }

    /// <summary>
    /// 格子状に並べる。かたまりは親の右に置き、縦の中心を親に合わせる（縦一列のときと同じ）。
    ///
    /// 列ごとの幅はその列でいちばん広い子に、行ごとの高さはその行でいちばん高い子に合わせる。
    /// 大きさの違う子が混ざっても重ならず、列と行の線がそろう。
    /// </summary>
    /// <param name="children">並べる順に並べた、子の画面上の大きさ。</param>
    /// <param name="count">
    /// <paramref name="byRows"/> が false なら横に並べる数（列の数）、true なら縦に並べる数（行の数）。
    /// </param>
    /// <param name="byRows">
    /// false なら左から右へ埋めて次の行へ（横に count 個ずつ）、
    /// true なら上から下へ埋めて次の列へ（縦に count 個ずつ）。
    /// </param>
    /// <returns>子ごとの、キャンバス上の絶対位置（左上）。</returns>
    public static List<(double X, double Y)> ArrangeGrid(
        double parentX,
        double parentY,
        double parentWidth,
        double parentHeight,
        IReadOnlyList<(double Width, double Height)> children,
        int count,
        bool byRows,
        double horizontalGap,
        double verticalGap)
    {
        var result = new List<(double X, double Y)>(children.Count);
        if (children.Count == 0)
        {
            return result;
        }

        var perLine = Math.Clamp(count, 1, children.Count);
        var lines = (children.Count + perLine - 1) / perLine;
        var columns = byRows ? lines : perLine;
        var rows = byRows ? perLine : lines;

        (int Column, int Row) CellOf(int index) => byRows
            ? (index / perLine, index % perLine)
            : (index % perLine, index / perLine);

        var columnWidths = new double[columns];
        var rowHeights = new double[rows];

        for (var i = 0; i < children.Count; i++)
        {
            var (column, row) = CellOf(i);
            columnWidths[column] = Math.Max(columnWidths[column], children[i].Width);
            rowHeights[row] = Math.Max(rowHeights[row], children[i].Height);
        }

        var columnLefts = new double[columns];
        var left = parentX + parentWidth + horizontalGap;
        for (var c = 0; c < columns; c++)
        {
            columnLefts[c] = left;
            left += columnWidths[c] + horizontalGap;
        }

        var total = rowHeights.Sum() + (verticalGap * (rows - 1));
        var rowTops = new double[rows];
        var top = Math.Max(0, parentY + (parentHeight / 2) - (total / 2));
        for (var r = 0; r < rows; r++)
        {
            rowTops[r] = top;
            top += rowHeights[r] + verticalGap;
        }

        for (var i = 0; i < children.Count; i++)
        {
            var (column, row) = CellOf(i);
            result.Add((columnLefts[column], rowTops[row]));
        }

        return result;
    }
}
