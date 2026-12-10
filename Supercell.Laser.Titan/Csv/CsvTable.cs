using System.Text;

namespace Supercell.Laser.Titan.Csv;
public class CsvTable(string fileName, int id)
{
    string[] columns = Array.Empty<string>();
    List<string[]> rows = new();
    List<int> entries = new();
    public string file() => fileName;
    public int classId() => id;
    public int size() => entries.Count;
    static string[] Parse(string line)
    {
        List<string> fields = new();
        StringBuilder b = new();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    b.Append('"');
                    i++;
                }
                else if (c == '"')
                    quoted = false;
                else
                    b.Append(c);
            }
            else if (c == '"')
                quoted = true;
            else if (c == ',')
            {
                fields.Add(b.ToString());
                b.Clear();
            }
            else if (c != '\r')
                b.Append(c);
        }

        fields.Add(b.ToString());
        return fields.ToArray();
    }

    public void load(string path)
    {
        rows.Clear();
        entries.Clear();
        using var input = new StreamReader(path);
        columns = Parse(input.ReadLine() ?? "");
        input.ReadLine();
        string line;
        while ((line = input.ReadLine()) != null)
        {
            if (line.Length == 0)
                continue;
            var fields = Parse(line);
            Array.Resize(ref fields, columns.Length);
            for (int i = 0; i < fields.Length; i++)
                fields[i] ??= "";
            if (fields[0] != "")
                entries.Add(rows.Count);
            rows.Add(fields);
        }
    }

    public int column(string n) => Array.IndexOf(columns, n);
    public int find(string n) => entries.FindIndex(i => rows[i][0] == n);
    public string name(int e) => value(e, 0);
    public string value(int e, int c) => e < 0 || e >= entries.Count || c < 0 || c >= columns.Length ? "" : rows[entries[e]][c];
    public string value(int e, string c) => value(e, column(c));
    public bool flag(int e, string c) => value(e, c).Equals("true", StringComparison.OrdinalIgnoreCase);
    public Vec<string> values(int e, string c)
    {
        Vec<string> result = new();
        int col = column(c);
        if (e < 0 || e >= entries.Count || col < 0)
            return result;
        int end = e + 1 < entries.Count ? entries[e + 1] : rows.Count;
        for (int i = entries[e]; i < end; i++)
            result.Add(rows[i][col]);
        return result;
    }
}
