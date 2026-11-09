using System.IO;
using System.Text;

namespace MindMap.Services.Settings;

/// <summary>
/// マップごとの設定。config.txt の値の上に、ルートノードの本文に書いた値を重ねる。
///
/// 本文のうち <c>```config</c> で始まり <c>```</c> で終わる囲みの中だけを読む。
/// 中の書き方は config.txt とまったく同じ（<c>名前 : "値"</c>、<c>#</c> の行は覚え書き）。
/// 本文はふつうのメモとしても使うので、全行を読むと、たまたま <c>:</c> を含む文章まで
/// 設定として拾ってしまう。囲みにしておけば、ビューアでもコードブロックとして見分けられる。
///
/// 新しいマップには、その時点の config.txt の写しを<b>すべて # 付きで</b>入れる
/// （<see cref="Template"/>）。何が上書きできるかは見えるが、# を外すまでは何も変えない。
/// 有効なまま写すと、あとで config.txt を変えてもそのマップだけ古い値に固定されてしまう。
///
/// フォルダーの項目（Root Path / Data Path）は、相対パスで書くと<b>マップのファイルが
/// あるフォルダー</b>を基準に解く。<c>.</c> と書けばマップのフォルダーそのもの
/// （<c>/.</c> と <c>\.</c> も同じ意味として受ける）。マップとファイル群を
/// フォルダーごと動かしてもリンクが切れないようにするため。config.txt に書いた
/// 相対パスも同じ解き方をするので、config.txt に <c>.</c> と書けばすべてのマップが
/// 自分のフォルダーを Root にする。まだ保存していないマップでは基準が無いので、空として扱う。
/// </summary>
public static class MapSettings
{
    /// <summary>囲みの開始行に書く言葉。<c>```config</c>。</summary>
    public const string FenceTag = "config";

    private const string Fence = "```";

    /// <summary>
    /// このマップで効く設定。<paramref name="global"/> には触らず、写しを返す。
    /// </summary>
    /// <param name="global">config.txt の設定。</param>
    /// <param name="rootBody">ルートノードの本文。</param>
    /// <param name="mapFilePath">マップのファイル。まだ保存していなければ null。</param>
    public static AppSettings Effective(AppSettings global, string? rootBody, string? mapFilePath)
    {
        var settings = global.Clone();

        foreach (var (key, value) in ReadOverrides(rootBody))
        {
            settings[key] = value;
        }

        foreach (var definition in AppSettings.Definitions.Where(d => d.Kind == SettingKind.Folder))
        {
            settings[definition.Key] = ResolveFolder(settings[definition.Key], mapFilePath);
        }

        return settings;
    }

    /// <summary>本文の <c>```config</c> の囲みに書かれた項目。囲みが複数あれば、後に書いたほうが勝つ。</summary>
    public static List<KeyValuePair<string, string>> ReadOverrides(string? body)
    {
        if (string.IsNullOrEmpty(body))
        {
            return [];
        }

        var lines = new List<string>();
        var inside = false;

        foreach (var raw in body.Replace("\r\n", "\n").Split('\n'))
        {
            var text = raw.Trim();

            if (!inside)
            {
                inside = text.StartsWith(Fence, StringComparison.Ordinal) &&
                         string.Equals(text[Fence.Length..].Trim(), FenceTag, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (text.StartsWith(Fence, StringComparison.Ordinal))
            {
                inside = false;
                continue;
            }

            lines.Add(text);
        }

        return SettingsFile.Parse(lines);
    }

    /// <summary>
    /// 新しいマップのルートの本文に入れる、config.txt の写し。項目はすべて # 付き。
    /// </summary>
    public static string Template(AppSettings global)
    {
        var builder = new StringBuilder();
        builder.Append(Fence).AppendLine(FenceTag);
        builder.AppendLine("# このマップだけの設定。書き方は config.txt と同じ。");
        builder.AppendLine("# 行頭の # を外した項目だけが config.txt の値を上書きする。");
        builder.AppendLine("# Root Path に \".\" と書くと、このマップのファイルがあるフォルダーが Root になる。");

        foreach (var (key, value) in global.ToEntries())
        {
            builder.Append("# ").Append(key).Append(" : \"").Append(value).AppendLine("\"");
        }

        builder.Append(Fence);
        return builder.ToString();
    }

    /// <summary>
    /// フォルダーの項目の値を、絶対パスに直す。空ならそのまま。
    /// 相対パスはマップのフォルダーを基準にし、基準が無ければ空にする。
    /// </summary>
    public static string ResolveFolder(string value, string? mapFilePath)
    {
        var text = value.Trim();

        if (text.Length == 0)
        {
            return string.Empty;
        }

        // Windows では "/." も "\." も「いまのドライブの直下」と読めてしまうが、
        // Root にドライブの直下を指すつもりで書くことはまず無いので、「ここ」として受ける。
        if (text is "/." or "\\." or "./" or ".\\")
        {
            text = ".";
        }

        try
        {
            if (Path.IsPathRooted(text))
            {
                return text;
            }

            var directory = mapFilePath is { Length: > 0 } ? Path.GetDirectoryName(Path.GetFullPath(mapFilePath)) : null;

            return directory is { Length: > 0 }
                ? Path.GetFullPath(Path.Combine(directory, text))
                : string.Empty;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // パスに使えない文字が入っているなど。設定されていないものとして扱う。
            return string.Empty;
        }
    }
}
