using System;
using System.Globalization;
using System.IO;
using System.Text;

/// <summary>
/// ログ用の CSV を1行ずつ書き出す。
/// 毎フレーム呼ばれるため、行は使い回しの StringBuilder に組み立て、数値は文字列を作らずに書き込む
/// </summary>
public class CsvLogWriter : IDisposable
{
    // 1行ずつディスクに書くと重いため、ある程度ためてから書き出す
    private const int BufferSize = 64 * 1024;

    // 小数は4桁あれば分析に十分で、ファイルも大きくなりすぎない
    private const string FloatFormat = "0.####";

    // float / int の書式化に使う一時領域。どの値もこの長さに収まる
    private const int NumberBufferLength = 32;

    private readonly StreamWriter _writer;
    private readonly StringBuilder _row = new StringBuilder(512);
    private bool _isFirstColumn = true;

    /// <summary>
    /// 閉じた後か。シーン終了時は破棄の順番が決まらないため、閉じた後の書き込みは無視する
    /// </summary>
    public bool IsClosed { get; private set; }

    /// <param name="path">書き出すファイルのパス（既にあれば上書きする）</param>
    /// <param name="header">1行目に書くヘッダー（カンマ区切り）</param>
    public CsvLogWriter(string path, string header)
    {
        // プロジェクトの規約に合わせ UTF-8（BOM 付き）・CRLF で書く
        _writer = new StreamWriter(path, false, new UTF8Encoding(true), BufferSize);
        _writer.NewLine = "\r\n";
        _writer.WriteLine(header);
    }

    /// <summary>
    /// 列を1つ追加する
    /// </summary>
    public CsvLogWriter Add(float value)
    {
        BeginColumn();

        Span<char> buffer = stackalloc char[NumberBufferLength];
        // 実行環境の言語設定によって小数点がカンマになると CSV が壊れるため、カルチャを固定する
        if (value.TryFormat(buffer, out int written, FloatFormat, CultureInfo.InvariantCulture))
        {
            _row.Append(buffer.Slice(0, written));
        }

        return this;
    }

    /// <summary>
    /// 列を1つ追加する
    /// </summary>
    public CsvLogWriter Add(int value)
    {
        BeginColumn();

        Span<char> buffer = stackalloc char[NumberBufferLength];
        if (value.TryFormat(buffer, out int written, default, CultureInfo.InvariantCulture))
        {
            _row.Append(buffer.Slice(0, written));
        }

        return this;
    }

    /// <summary>
    /// 列を1つ追加する。集計側で数値として扱えるよう 1 / 0 で書く
    /// </summary>
    public CsvLogWriter Add(bool value)
    {
        BeginColumn();
        _row.Append(value ? '1' : '0');

        return this;
    }

    /// <summary>
    /// 列を1つ追加する。パーサがカンマで単純分割するため、カンマや改行を含む文字列は渡さないこと
    /// </summary>
    public CsvLogWriter Add(string value)
    {
        BeginColumn();
        _row.Append(value);

        return this;
    }

    /// <summary>
    /// 値の無い列を1つ追加する
    /// </summary>
    public CsvLogWriter AddEmpty()
    {
        BeginColumn();

        return this;
    }

    /// <summary>
    /// 組み立てた行を書き出し、次の行の組み立てを始める
    /// </summary>
    public void EndRow()
    {
        if (!IsClosed)
        {
            _writer.Write(_row);
            _writer.WriteLine();
        }

        _row.Clear();
        _isFirstColumn = true;
    }

    /// <summary>
    /// ためている内容をファイルに書き出す。異常終了したときに失うログを減らすため、定期的に呼ぶ
    /// </summary>
    public void Flush()
    {
        if (IsClosed) return;

        _writer.Flush();
    }

    public void Dispose()
    {
        if (IsClosed) return;

        IsClosed = true;
        _writer.Dispose();
    }

    private void BeginColumn()
    {
        if (!_isFirstColumn) _row.Append(',');
        _isFirstColumn = false;
    }
}
