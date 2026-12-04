using System;
using System.Collections.Generic;
using System.IO;

sealed class LocalCatalog
{
    public const int PageSize = 20;
    readonly string path;

    public LocalCatalog(string path)
    {
        this.path = path;
    }

    // One extra row tells the caller whether there is a next page.
    public LocalEntry[] List(EntryKind kind, string parent, string search, string after)
    {
        if (!File.Exists(path)) return new LocalEntry[0];
        string prefix = search.Trim().ToUpperInvariant();
        string upper = NextPrefix(prefix);
        using (var db = Open())
        using (var query = db.Prepare(
            "SELECT id, name, target, args, folder FROM entries WHERE kind = ? AND parent IS ? " +
            (after == null ? "AND sort_key >= ? " : "AND sort_key > ? ") + (upper == null ? "" : "AND sort_key < ? ") +
            "ORDER BY sort_key LIMIT " + (PageSize + 1)))
        {
            query.Bind(1, ((int)kind).ToString(System.Globalization.CultureInfo.InvariantCulture));
            query.Bind(2, parent);
            query.Bind(3, after ?? prefix);
            if (upper != null) query.Bind(4, upper);
            var entries = new List<LocalEntry>();
            while (query.Read())
                entries.Add(new LocalEntry
                {
                    Id = query.Text(0), Kind = kind, ParentId = parent, Name = query.Text(1),
                    Target = query.Text(2), Arguments = query.Text(3), Directory = query.Text(4)
                });
            return entries.ToArray();
        }
    }

    public LocalEntry Get(string id)
    {
        if (!File.Exists(path)) throw new InvalidOperationException(Loc.T("local.entryMissing"));
        using (var db = Open())
        using (var query = db.Prepare("SELECT kind, parent, name, target, args, folder FROM entries WHERE id = ?"))
        {
            query.Bind(1, id);
            if (!query.Read()) throw new InvalidOperationException(Loc.T("local.entryMissing"));
            return new LocalEntry
            {
                Id = id, Kind = (EntryKind)int.Parse(query.Text(0), System.Globalization.CultureInfo.InvariantCulture),
                ParentId = query.Text(1), Name = query.Text(2), Target = query.Text(3),
                Arguments = query.Text(4), Directory = query.Text(5)
            };
        }
    }

    public void Save(LocalEntry entry)
    {
        LocalRun.Validate(entry);
        if (entry.Kind == EntryKind.Command && Get(entry.ParentId).Kind != EntryKind.Project)
            throw new InvalidOperationException(Loc.T("local.entryMissing"));
        string id = entry.Id ?? Guid.NewGuid().ToString("N");
        string kind = ((int)entry.Kind).ToString(System.Globalization.CultureInfo.InvariantCulture);
        string sortKey = entry.Name.ToUpperInvariant() + "\u0001" + id;
        using (var db = Open())
        using (var query = db.Prepare(entry.Id == null
            ? "INSERT INTO entries (name, target, args, folder, sort_key, id, kind, parent) VALUES (?, ?, ?, ?, ?, ?, ?, ?)"
            : "UPDATE entries SET name = ?, target = ?, args = ?, folder = ?, sort_key = ? WHERE id = ? AND kind = ? AND parent IS ?"))
        {
            query.Bind(1, entry.Name);
            query.Bind(2, entry.Target ?? "");
            query.Bind(3, entry.Arguments ?? "");
            query.Bind(4, entry.Directory ?? "");
            query.Bind(5, sortKey);
            query.Bind(6, id);
            query.Bind(7, kind);
            query.Bind(8, entry.ParentId);
            query.Read();
            if (db.Changes == 0) throw new InvalidOperationException(Loc.T("local.entryMissing"));
            entry.Id = id;
        }
    }

    public void Delete(string id)
    {
        using (var db = Open())
        using (var query = db.Prepare("DELETE FROM entries WHERE id = ?"))
        {
            query.Bind(1, id);
            query.Read();
        }
    }

    CatalogDatabase Open()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return new CatalogDatabase(path);
        }
        catch (IOException) { throw new InvalidOperationException(Loc.T("local.storeError")); }
        catch (UnauthorizedAccessException) { throw new InvalidOperationException(Loc.T("local.storeError")); }
    }

    // Increment the last Unicode scalar to bound a prefix search in the UTF-8 index.
    static string NextPrefix(string prefix)
    {
        for (int i = prefix.Length - 1; i >= 0; i--)
        {
            int scalar = prefix[i];
            if (char.IsLowSurrogate(prefix[i]) && i > 0 && char.IsHighSurrogate(prefix[i - 1]))
                scalar = char.ConvertToUtf32(prefix, --i);
            else if (char.IsSurrogate(prefix[i]))
                scalar = 0xfffd;
            if (scalar < 0x10ffff)
                return prefix.Substring(0, i) + char.ConvertFromUtf32(scalar == 0xd7ff ? 0xe000 : scalar + 1);
        }
        return null;
    }
}
