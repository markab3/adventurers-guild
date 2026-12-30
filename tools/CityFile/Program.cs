using System.Reflection;
using AdventurersGuild.Core;

// Command line tool for city files (docs/city-files.md).
//   dotnet run --project tools/CityFile -- export <mapId> <out.json> [--maps <folder>]
//   dotnet run --project tools/CityFile -- validate <file.json>
//   dotnet run --project tools/CityFile -- new <out.json>
// Exit codes: 0 success (validate: the file has no errors; warnings do not change the code), 1 the file is invalid, 2 usage or file error.
return Cli.Run(args, Console.Out, Console.Error);

static class Cli
{
    const string Usage = """
        CityFile: export, validate and create city files (docs/city-files.md)

          export <mapId> <out.json> [--maps <folder>]   write a built-in city (default folder: game/data/maps) as a city file
          validate <file.json>                          check a city file; prints every problem; exit code 0 only when valid
          new <out.json>                                write a copy of the template (game/data/maps/_template.json)

        Exit codes: 0 ok, 1 the file is not valid, 2 usage or file error.
        """;

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Length == 0 || args[0] is "-h" or "--help" or "help") { output.WriteLine(Usage); return args.Length == 0 ? 2 : 0; }
            switch (args[0])
            {
                case "validate" when args.Length == 2: return Validate(args[1], output, error);
                case "new" when args.Length == 2: return New(args[1], output, error);
                case "export" when args.Length >= 3: return Export(args, output, error);
                default:
                    error.WriteLine("Unknown or incomplete command.\n" + Usage);
                    return 2;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine("Error: " + e.Message);
            return 2;
        }
    }

    static int Validate(string path, TextWriter output, TextWriter error)
    {
        if (!File.Exists(path)) { error.WriteLine($"Error: file not found: {path}"); return 2; }
        var report = CityFile.Validate(File.ReadAllText(path));
        foreach (var e in report.Errors) output.WriteLine(e);
        foreach (var w in report.Warnings) output.WriteLine(w);
        if (!report.IsValid)
        {
            output.WriteLine($"INVALID: {report.Errors.Count} error(s), {report.Warnings.Count} warning(s) in {path}");
            return 1;
        }
        output.WriteLine($"OK: {report.Map!.Districts.Count} districts, {report.Warnings.Count} warning(s) in {path}");
        return 0;
    }

    static int New(string outPath, TextWriter output, TextWriter error)
    {
        if (File.Exists(outPath)) { error.WriteLine($"Error: {outPath} already exists; it is not overwritten."); return 2; }
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CityFile.template.json")
            ?? throw new IOException("The template is missing from the tool.");
        using var reader = new StreamReader(stream);
        WriteFile(outPath, reader.ReadToEnd());
        output.WriteLine($"Wrote {outPath} (the template). Change \"id\" and \"name\", edit it, then run: validate {outPath}");
        return 0;
    }

    static int Export(string[] args, TextWriter output, TextWriter error)
    {
        string mapId = args[1], outPath = args[2];
        string? folder = null;
        for (int i = 3; i < args.Length; i++)
        {
            if (args[i] == "--maps" && i + 1 < args.Length) folder = args[++i];
            else { error.WriteLine($"Unknown option '{args[i]}'.\n" + Usage); return 2; }
        }
        folder ??= FindMapsFolder();
        if (folder == null || !Directory.Exists(folder))
        {
            error.WriteLine("Error: cannot find game/data/maps (run from inside the repository, or give --maps <folder>).");
            return 2;
        }
        var catalogue = MapCatalogue.FromDirectory(folder);
        if (!catalogue.Contains(mapId))
        {
            error.WriteLine($"Error: no map '{mapId}' in {folder}. Maps: {string.Join(", ", catalogue.Maps.Select(m => m.Id))}");
            return 2;
        }
        string text = CityFile.ToJson(catalogue.Load(mapId), mapId);
        var check = CityFile.Validate(text);
        foreach (var e in check.Errors) error.WriteLine(e);
        if (!check.IsValid) { error.WriteLine("Error: the exported city does not validate; nothing written."); return 1; }
        WriteFile(outPath, text);
        output.WriteLine($"Wrote {outPath}: {check.Map!.Districts.Count} districts, {check.Warnings.Count} warning(s). To use it as a new city, change \"id\" and \"name\" first.");
        return 0;
    }

    static void WriteFile(string path, string text)
    {
        string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (dir != null) Directory.CreateDirectory(dir);
        File.WriteAllText(path, text, new System.Text.UTF8Encoding(false));
    }

    static string? FindMapsFolder()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var dir = new DirectoryInfo(start);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "game", "data", "maps");
                if (Directory.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
        }
        return null;
    }
}
