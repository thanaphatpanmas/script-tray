using System;
using System.Runtime.InteropServices;

// Windows supplies SQLite, so the portable exe needs no database DLL beside it.
sealed class CatalogDatabase : IDisposable
{
    const string Library = "winsqlite3.dll";
    const CallingConvention Call = CallingConvention.Cdecl;
    const int Row = 100;
    const int Done = 101;
    IntPtr handle;

    [DllImport(Library, CallingConvention = Call, CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int sqlite3_open16(string path, out IntPtr database);
    [DllImport(Library, CallingConvention = Call)]
    static extern int sqlite3_close(IntPtr database);
    [DllImport(Library, CallingConvention = Call)]
    static extern int sqlite3_busy_timeout(IntPtr database, int milliseconds);
    [DllImport(Library, CallingConvention = Call)]
    static extern int sqlite3_changes(IntPtr database);
    [DllImport(Library, CallingConvention = Call, CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int sqlite3_prepare16_v2(IntPtr database, string sql, int bytes, out IntPtr statement, IntPtr tail);
    [DllImport(Library, CallingConvention = Call, CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int sqlite3_bind_text16(IntPtr statement, int index, string text, int bytes, IntPtr destructor);
    [DllImport(Library, CallingConvention = Call)]
    static extern IntPtr sqlite3_column_text16(IntPtr statement, int index);
    [DllImport(Library, CallingConvention = Call)]
    static extern int sqlite3_step(IntPtr statement);
    [DllImport(Library, CallingConvention = Call)]
    static extern int sqlite3_finalize(IntPtr statement);

    public CatalogDatabase(string path)
    {
        try
        {
            Check(sqlite3_open16(path, out handle));
            Check(sqlite3_busy_timeout(handle, 1000));
            Execute("PRAGMA encoding = 'UTF-8'");
            Execute("PRAGMA foreign_keys = ON");
            Execute("CREATE TABLE IF NOT EXISTS entries (" +
                "id TEXT PRIMARY KEY NOT NULL, kind INTEGER NOT NULL, parent TEXT REFERENCES entries(id) ON DELETE CASCADE, " +
                "name TEXT NOT NULL, target TEXT NOT NULL, args TEXT NOT NULL, folder TEXT NOT NULL, sort_key TEXT NOT NULL, " +
                "run_as_admin INTEGER NOT NULL DEFAULT 0)");
            if (!HasAdminColumn())
            {
                Execute("BEGIN IMMEDIATE");
                // Another connection may have migrated while this one waited for the write lock.
                if (!HasAdminColumn())
                    Execute("ALTER TABLE entries ADD COLUMN run_as_admin INTEGER NOT NULL DEFAULT 0");
                Execute("COMMIT");
            }
            Execute("CREATE INDEX IF NOT EXISTS entries_by_parent_and_name ON entries(parent, kind, sort_key)");
            Execute("CREATE TABLE IF NOT EXISTS repository_script_admin (" +
                "folder TEXT NOT NULL, label TEXT NOT NULL, PRIMARY KEY(folder, label)) WITHOUT ROWID");
            Execute("CREATE TABLE IF NOT EXISTS repository_project_admin (" +
                "folder TEXT NOT NULL, label TEXT NOT NULL, PRIMARY KEY(folder, label)) WITHOUT ROWID");
            Execute("CREATE TABLE IF NOT EXISTS repository_command_admin (" +
                "folder TEXT NOT NULL, project TEXT NOT NULL, label TEXT NOT NULL, PRIMARY KEY(folder, project, label)) WITHOUT ROWID");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public int Changes { get { return sqlite3_changes(handle); } }

    bool HasAdminColumn()
    {
        using (var columns = Prepare("PRAGMA table_info(entries)"))
            while (columns.Read())
                if (columns.Text(1) == "run_as_admin") return true;
        return false;
    }

    public Statement Prepare(string sql)
    {
        return new Statement(handle, sql);
    }

    void Execute(string sql)
    {
        using (var statement = Prepare(sql)) statement.Read();
    }

    static void Check(int result)
    {
        if (result != 0)
            throw new InvalidOperationException(string.Format(Loc.T("local.databaseError"), result));
    }

    public void Dispose()
    {
        if (handle == IntPtr.Zero) return;
        sqlite3_close(handle);
        handle = IntPtr.Zero;
    }

    public sealed class Statement : IDisposable
    {
        IntPtr handle;

        internal Statement(IntPtr database, string sql)
        {
            Check(sqlite3_prepare16_v2(database, sql, -1, out handle, IntPtr.Zero));
        }

        public void Bind(int index, string value)
        {
            Check(sqlite3_bind_text16(handle, index, value, -1, new IntPtr(-1)));
        }

        public string Text(int index)
        {
            return Marshal.PtrToStringUni(sqlite3_column_text16(handle, index));
        }

        public bool Read()
        {
            int result = sqlite3_step(handle);
            if (result == Row) return true;
            if (result != Done) Check(result);
            return false;
        }

        public void Dispose()
        {
            if (handle == IntPtr.Zero) return;
            sqlite3_finalize(handle);
            handle = IntPtr.Zero;
        }
    }
}
