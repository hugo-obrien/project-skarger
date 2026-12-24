using System.Collections.Generic;

namespace _Project.Scripts.Config
{
    public sealed class ConfigValidationError
    {
        public ConfigValidationError(string file, int? line, string field, string message)
        {
            File = file;
            Line = line;
            Field = field;
            Message = message;
        }

        public string File { get; }
        public int? Line { get; }
        public string Field { get; }
        public string Message { get; }

        public override string ToString()
        {
            string location = File ?? "<unknown>";
            if (Line.HasValue)
            {
                location += $":{Line.Value}";
            }

            if (!string.IsNullOrEmpty(Field))
            {
                location += $" [{Field}]";
            }

            return $"{location}: {Message}";
        }
    }

    public sealed class ConfigLoadException : System.Exception
    {
        public ConfigLoadException(IReadOnlyList<ConfigValidationError> errors)
            : base(BuildMessage(errors))
        {
            Errors = errors;
        }

        public IReadOnlyList<ConfigValidationError> Errors { get; }

        private static string BuildMessage(IReadOnlyList<ConfigValidationError> errors)
        {
            if (errors == null || errors.Count == 0)
            {
                return "Config loading failed.";
            }

            var lines = new List<string> { $"Config loading failed with {errors.Count} error(s):" };
            foreach (ConfigValidationError error in errors)
            {
                lines.Add("  " + error);
            }

            return string.Join("\n", lines);
        }
    }
}
