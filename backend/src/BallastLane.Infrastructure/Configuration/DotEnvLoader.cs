namespace BallastLane.Infrastructure.Configuration;

public static class DotEnvLoader
{
    public static IReadOnlyDictionary<string, string?> LoadFromAncestorDotEnv()
    {
        var loaded = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var envFilePath = FindDotEnvFile(Directory.GetCurrentDirectory())
            ?? FindDotEnvFile(AppContext.BaseDirectory);

        if (envFilePath is null || !File.Exists(envFilePath))
        {
            return loaded;
        }

        foreach (var rawLine in File.ReadAllLines(envFilePath))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.Ordinal))
            {
                line = line["export ".Length..].TrimStart();
            }

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            var value = StripQuotes(line[(separatorIndex + 1)..].Trim());

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }

            var configKey = key.Replace("__", ":", StringComparison.Ordinal);
            loaded[configKey] = Environment.GetEnvironmentVariable(key) ?? value;
        }

        return loaded;
    }

    private static string? FindDotEnvFile(string? startPath)
    {
        if (string.IsNullOrWhiteSpace(startPath))
        {
            return null;
        }

        var current = new DirectoryInfo(startPath);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, ".env");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        return null;
    }

    private static string StripQuotes(string value)
    {
        if (value.Length >= 2 &&
            ((value.StartsWith('"') && value.EndsWith('"')) ||
             (value.StartsWith('\'') && value.EndsWith('\''))))
        {
            return value[1..^1];
        }

        return value;
    }
}
