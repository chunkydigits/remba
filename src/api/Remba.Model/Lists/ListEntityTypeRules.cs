namespace Remba.Model.Lists;

/// <summary>
/// A list may accept one type or several. Older documents store only <c>entityType</c>.
/// </summary>
public static class ListEntityTypeRules
{
    public const int MaxTypes = 8;

    public static IReadOnlyList<string> Resolve(ListConfigurationDbo? configuration)
    {
        var configured = NormaliseMany(configuration?.EntityTypes, throwOnInvalid: false);
        if (configured.Count > 0)
        {
            return configured;
        }

        var single = Normalise(configuration?.EntityType, throwOnInvalid: false);
        return single is null ? [] : [single];
    }

    public static void Apply(ListConfigurationDbo configuration, IEnumerable<string>? types)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var normalised = NormaliseMany(types, throwOnInvalid: true);
        configuration.EntityTypes = normalised.ToList();
        configuration.EntityType = normalised.Count == 1 ? normalised[0] : null;
    }

    public static string? Normalise(string? value, bool throwOnInvalid = true)
    {
        var normalised = NormaliseWhitespace(value).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalised))
        {
            return null;
        }

        if (normalised.Length > 40)
        {
            if (throwOnInvalid)
            {
                throw new ArgumentException("An entity type must be 40 characters or fewer.");
            }

            return normalised[..40];
        }

        return normalised;
    }

    private static List<string> NormaliseMany(IEnumerable<string>? types, bool throwOnInvalid)
    {
        var result = new List<string>();
        if (types is null)
        {
            return result;
        }

        foreach (var type in types)
        {
            var normalised = Normalise(type, throwOnInvalid);
            if (normalised is null || result.Contains(normalised, StringComparer.Ordinal))
            {
                continue;
            }

            result.Add(normalised);
        }

        if (throwOnInvalid && result.Count > MaxTypes)
        {
            throw new ArgumentException($"A list can accept at most {MaxTypes} types.");
        }

        if (!throwOnInvalid && result.Count > MaxTypes)
        {
            return result.Take(MaxTypes).ToList();
        }

        return result;
    }

    private static string NormaliseWhitespace(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
