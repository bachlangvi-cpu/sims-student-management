using Microsoft.VisualBasic.FileIO;

namespace SIM.Repositories.Csv;

internal sealed class CsvTable<T>(string path, string header, Func<string[], T> fromRow, Func<T, string[]> toRow)
{
    public IReadOnlyList<T> Read()
    {
        if (!File.Exists(path))
            return [];

        using var parser = new TextFieldParser(path);
        parser.SetDelimiters(",");
        parser.TrimWhiteSpace = false;

        var columns = header.Split(',');
        if (!(parser.ReadFields() ?? []).SequenceEqual(columns))
            throw new InvalidDataException($"Invalid CSV header: {Path.GetFileName(path)}.");

        var rows = new List<T>();
        while (!parser.EndOfData)
        {
            var fields = parser.ReadFields();
            if (fields?.Length != columns.Length)
                throw new InvalidDataException($"Unexpected CSV column count: {Path.GetFileName(path)}.");

            rows.Add(fromRow(fields));
        }

        return rows.AsReadOnly();
    }

    public void Write(IReadOnlyList<T> rows)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            // Replace only after the entire new file has been written and closed.
            using (var writer = new StreamWriter(tempPath))
            {
                writer.WriteLine(header);
                foreach (var row in rows)
                    writer.WriteLine(string.Join(",", toRow(row).Select(Escape)));
            }

            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }

    private static string Escape(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}
