enum EntryKind
{
    Script,
    Project,
    Command
}

sealed class LocalEntry
{
    public string Id;
    public EntryKind Kind;
    public string ParentId;
    public string Name;
    public string Target;
    public string Arguments;
    public string Directory;
    public bool RunAsAdministrator;
    public string SortKey { get { return Name.ToUpperInvariant() + "\u0001" + Id; } }

    public override string ToString()
    {
        return Name;
    }
}
