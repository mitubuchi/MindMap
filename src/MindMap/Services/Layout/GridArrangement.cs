namespace MindMap.Services.Layout;

/// <summary>
/// 格子状に並べるときの指定。<see cref="ByRows"/> が false なら横に <see cref="Count"/> 個ずつ
/// （列の数）、true なら縦に <see cref="Count"/> 個ずつ（行の数）並べる。
/// </summary>
public sealed record GridArrangement(int Count, bool ByRows);
