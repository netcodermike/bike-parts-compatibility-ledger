using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    CheckFields(data.RootElement);
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement, Path.GetDirectoryName(path)!),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static void CheckFields(JsonElement node)
{
    if (node.ValueKind == JsonValueKind.Array)
    {
        foreach (var item in node.EnumerateArray()) CheckFields(item);
    }
    else if (node.ValueKind == JsonValueKind.Object)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in node.EnumerateObject())
        {
            if (!keys.Add(field.Name)) throw new ArgumentException($"Duplicate field: {field.Name}");
            CheckFields(field.Value);
        }
    }
}

static object Analyze(JsonElement input, string directory)
{
    var adapters = new Dictionary<(string, string, string), List<string>>();
    var adapterIds = new HashSet<string>(StringComparer.Ordinal);
    foreach (var row in input.GetProperty("adapters").EnumerateArray())
    {
        string id = RequiredText(row, "id");
        string kind = RequiredText(row, "kind");
        string from = RequiredText(row, "fromFrameTag");
        string to = RequiredText(row, "toPartTag");
        if (from == to || !adapterIds.Add(id))
            throw new ArgumentException("Use unique adapter IDs and different source and destination tags.");
        if (!adapters.TryGetValue((kind, from, to), out var items))
            adapters.Add((kind, from, to), items = []);
        items.Add(id);
    }

    var checks = new HashSet<string>(StringComparer.Ordinal);
    var matches = new List<Connection>();
    foreach (var row in input.GetProperty("connections").EnumerateArray())
    {
        string name = RequiredText(row, "name");
        string kind = RequiredText(row, "kind");
        string frame = RequiredText(row, "frameTag");
        string part = RequiredText(row, "partTag");
        if (!checks.Add(name))
            throw new ArgumentException("Use unique connection names.");
        adapters.TryGetValue((kind, frame, part), out var candidates);
        adapters.TryGetValue((kind, part, frame), out var reverseOnly);
        string status = frame == part ? "direct" : candidates?.Count switch
        {
            1 => "adapter-found",
            > 1 => "multiple-candidates",
            _ => "missing-adapter"
        };
        matches.Add(new Connection(name, kind, frame, part, status,
            candidates?.Order(StringComparer.Ordinal).ToArray() ?? [],
            status == "missing-adapter" ? reverseOnly?.Order(StringComparer.Ordinal).ToArray() ?? [] : []));
    }
    return new { reverseOnlyConnections = matches.Where(row => row.ReverseDirectionOnly.Length > 0).Select(row => row.Name),
        connectionCount = matches.Count, catalogAdapterCount = adapterIds.Count,
        directCount = matches.Count(row => row.Status == "direct"),
        matchedAdapterCount = matches.Count(row => row.Status == "adapter-found"),
        reviewCount = matches.Count(row => row.Status == "multiple-candidates"),
        missingCount = matches.Count(row => row.Status == "missing-adapter"), connections = matches };
}

sealed record Connection(string Name, string Kind, string FrameTag, string PartTag, string Status,
    string[] CandidateAdapters, string[] ReverseDirectionOnly);
