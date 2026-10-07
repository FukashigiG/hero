using System;
using UnityEngine;

public static class CSVParserHelper
{
    public static string[] GetLines(string csvTxt)
    {
        if (string.IsNullOrEmpty(csvTxt)) return Array.Empty<string>();
        return csvTxt.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);
    }
}
