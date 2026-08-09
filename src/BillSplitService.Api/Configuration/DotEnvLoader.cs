namespace BillSplitService.Api.Configuration;

internal static class DotEnvLoader
{
    private const string FileName = ".env";

    public static void Load()
    {
        string? path = FindEnvFile(Directory.GetCurrentDirectory());
        if (path is null)
        {
            return;
        }

        foreach (string rawLine in File.ReadLines(path))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.Ordinal))
            {
                line = line[7..].TrimStart();
            }

            int separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            string key = line[..separatorIndex].Trim();
            if (key.Length == 0 || Environment.GetEnvironmentVariable(key) is not null)
            {
                continue;
            }

            string value = Unquote(line[(separatorIndex + 1)..].Trim());
            Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string? FindEnvFile(string startDirectory)
    {
        DirectoryInfo? directory = new(startDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, FileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static string Unquote(string value)
    {
        if (value.Length < 2)
        {
            return value;
        }

        char first = value[0];
        char last = value[^1];
        return (first == '"' && last == '"') || (first == '\'' && last == '\'')
            ? value[1..^1]
            : value;
    }
}
