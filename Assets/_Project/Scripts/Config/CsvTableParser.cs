using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace _Project.Scripts.Config
{
    public sealed class ParsedCsvRow<T>
    {
        public ParsedCsvRow(T value, int line)
        {
            Value = value;
            Line = line;
        }

        public T Value { get; }
        public int Line { get; }
    }

    public static class CsvTableParser
    {
        public static List<ParsedCsvRow<T>> Parse<T>(string csvText, string file, List<ConfigValidationError> errors)
            where T : class, new()
        {
            List<CsvRow> rows = ReadRows(csvText, file, errors);
            List<ParsedCsvRow<T>> result = new List<ParsedCsvRow<T>>();

            if (rows.Count == 0)
            {
                return result;
            }

            CsvRow headerRow = rows[0];
            string[] headers = headerRow.Cells;

            FieldInfo[] fields = typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public);
            var fieldByHeader = new Dictionary<string, FieldInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (FieldInfo field in fields)
            {
                fieldByHeader[field.Name] = field;
            }

            var seenHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < headers.Length; i++)
            {
                string header = headers[i].Trim();
                headers[i] = header;

                if (string.IsNullOrEmpty(header))
                {
                    errors.Add(new ConfigValidationError(file, headerRow.Line, null,
                        "CSV header contains an empty column name."));
                    continue;
                }

                if (!seenHeaders.Add(header))
                {
                    errors.Add(new ConfigValidationError(file, headerRow.Line, header,
                        $"Duplicate CSV column '{header}'."));
                    continue;
                }

                if (!fieldByHeader.ContainsKey(header))
                {
                    errors.Add(new ConfigValidationError(file, headerRow.Line, header,
                        $"Unknown CSV column '{header}' for {typeof(T).Name}."));
                }
            }

            for (int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
            {
                CsvRow row = rows[rowIndex];
                if (row.Cells.Length != headers.Length)
                {
                    errors.Add(new ConfigValidationError(file, row.Line, null,
                        $"Expected {headers.Length} columns, got {row.Cells.Length}."));
                    continue;
                }

                var instance = new T();
                bool rowValid = true;

                for (int col = 0; col < headers.Length; col++)
                {
                    string header = headers[col];
                    if (string.IsNullOrEmpty(header) || !fieldByHeader.TryGetValue(header, out FieldInfo field))
                    {
                        continue;
                    }

                    if (!TrySetField(instance, field, row.Cells[col], out string error))
                    {
                        errors.Add(new ConfigValidationError(file, row.Line, header, error));
                        rowValid = false;
                    }
                }

                if (rowValid)
                {
                    result.Add(new ParsedCsvRow<T>(instance, row.Line));
                }
            }

            return result;
        }

        private static bool TrySetField(object target, FieldInfo field, string rawValue, out string error)
        {
            error = null;

            if (field.FieldType == typeof(string))
            {
                field.SetValue(target, rawValue ?? string.Empty);
                return true;
            }

            string value = rawValue?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                error = $"Empty value for field '{field.Name}'.";
                return false;
            }

            if (field.FieldType == typeof(int))
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    field.SetValue(target, parsed);
                    return true;
                }

                error = $"Cannot parse '{value}' as int.";
                return false;
            }

            if (field.FieldType == typeof(float))
            {
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) &&
                    !float.IsNaN(parsed) && !float.IsInfinity(parsed))
                {
                    field.SetValue(target, parsed);
                    return true;
                }

                error = $"Cannot parse '{value}' as a finite float.";
                return false;
            }

            if (field.FieldType == typeof(bool))
            {
                if (bool.TryParse(value, out bool parsed))
                {
                    field.SetValue(target, parsed);
                    return true;
                }

                error = $"Cannot parse '{value}' as bool (expected true/false).";
                return false;
            }

            if (field.FieldType.IsEnum)
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    error = $"Cannot parse '{value}' as {field.FieldType.Name}: numeric values are not allowed.";
                    return false;
                }

                if (Enum.TryParse(field.FieldType, value, true, out object parsed) &&
                    Enum.IsDefined(field.FieldType, parsed))
                {
                    field.SetValue(target, parsed);
                    return true;
                }

                error = $"Cannot parse '{value}' as {field.FieldType.Name}.";
                return false;
            }

            error = $"Unsupported CSV field type '{field.FieldType.Name}' for '{field.Name}'.";
            return false;
        }

        private static List<CsvRow> ReadRows(string csvText, string file, List<ConfigValidationError> errors)
        {
            var rows = new List<CsvRow>();
            if (string.IsNullOrEmpty(csvText))
            {
                return rows;
            }

            var cells = new List<string>();
            var cell = new System.Text.StringBuilder();
            bool inQuotes = false;
            int line = 1;
            int rowLine = 1;
            bool fieldStartedWithQuote = false;
            bool hasAnyContent = false;

            for (int i = 0; i < csvText.Length; i++)
            {
                char c = csvText[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < csvText.Length && csvText[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        if (c == '\n')
                        {
                            line++;
                        }

                        cell.Append(c);
                    }

                    continue;
                }

                if (c == '"' && cell.Length == 0 && !fieldStartedWithQuote)
                {
                    inQuotes = true;
                    fieldStartedWithQuote = true;
                    hasAnyContent = true;
                    continue;
                }

                if (c == ',')
                {
                    cells.Add(cell.ToString());
                    cell.Clear();
                    fieldStartedWithQuote = false;
                    hasAnyContent = true;
                    continue;
                }

                if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < csvText.Length && csvText[i + 1] == '\n')
                    {
                        i++;
                    }

                    cells.Add(cell.ToString());
                    cell.Clear();
                    fieldStartedWithQuote = false;

                    if (hasAnyContent || cells.Count > 1 || !string.IsNullOrEmpty(cells[0]))
                    {
                        if (!IsEmptyRow(cells))
                        {
                            rows.Add(new CsvRow(rowLine, cells.ToArray()));
                        }
                    }

                    cells.Clear();
                    line++;
                    rowLine = line;
                    hasAnyContent = false;
                    continue;
                }

                if (c != ' ' && c != '\t')
                {
                    hasAnyContent = true;
                }

                cell.Append(c);
            }

            if (inQuotes)
            {
                errors.Add(new ConfigValidationError(file, rowLine, null, "Unterminated quoted CSV field."));
                return rows;
            }

            if (cell.Length > 0 || cells.Count > 0)
            {
                cells.Add(cell.ToString());
                if (!IsEmptyRow(cells))
                {
                    rows.Add(new CsvRow(rowLine, cells.ToArray()));
                }
            }

            return rows;
        }

        private static bool IsEmptyRow(List<string> cells)
        {
            foreach (string cell in cells)
            {
                if (!string.IsNullOrWhiteSpace(cell))
                {
                    return false;
                }
            }

            return true;
        }

        private sealed class CsvRow
        {
            public CsvRow(int line, string[] cells)
            {
                Line = line;
                Cells = cells;
            }

            public int Line { get; }
            public string[] Cells { get; }
        }
    }
}
