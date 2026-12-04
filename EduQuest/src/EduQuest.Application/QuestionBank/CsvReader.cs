using System.Text;

namespace EduQuest.Application.QuestionBank;

/// <summary>
/// Minimal RFC 4180 CSV reader (quoted fields, escaped quotes, line breaks inside quotes).
/// The delimiter (';' or ',') is detected from the header, so files saved by French Excel work too.
/// </summary>
public static class CsvReader
{
    public static IReadOnlyList<(int Line, IReadOnlyList<string> Fields)> Parse(string text)
    {
        var rows = new List<(int, IReadOnlyList<string>)>();
        if (string.IsNullOrWhiteSpace(text)) return rows;

        text = text.TrimStart('﻿');
        var firstLineEnd = text.IndexOfAny(['\r', '\n']);
        var header = firstLineEnd < 0 ? text : text[..firstLineEnd];
        var delimiter = header.Count(c => c == ';') >= header.Count(c => c == ',') ? ';' : ',';

        var field = new StringBuilder();
        var fields = new List<string>();
        var inQuotes = false;
        var line = 1;
        var rowStartLine = 1;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') inQuotes = false;
                else
                {
                    if (c == '\n') line++;
                    field.Append(c);
                }
                continue;
            }

            if (c == '"' && field.Length == 0) inQuotes = true;
            else if (c == delimiter) { fields.Add(field.ToString()); field.Clear(); }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                fields.Add(field.ToString());
                field.Clear();
                if (fields.Any(f => f.Length > 0)) rows.Add((rowStartLine, fields.ToList()));
                fields.Clear();
                line++;
                rowStartLine = line;
            }
            else field.Append(c);
        }

        fields.Add(field.ToString());
        if (fields.Any(f => f.Length > 0)) rows.Add((rowStartLine, fields));
        return rows;
    }
}
