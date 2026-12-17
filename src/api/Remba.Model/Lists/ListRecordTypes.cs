namespace Remba.Model.Lists;

public static class ListRecordTypes
{
    public const string List = "list";

    public const string Entry = "entry";

    public const string ListShare = "list-share";

    public const string ShareGroup = "share-group";

    public const string ListInvite = "list-invite";
}

public static class ListVisibility
{
    public const string Private = "private";

    public const string Public = "public";
}

public static class ListSortDirections
{
    public const string Ascending = "ascending";

    public const string Descending = "descending";
}

public static class ListViewModes
{
    public const string List = "list";

    public const string Grid = "grid";
}

public static class ListAttributeTypes
{
    public const string Text = "text";

    public const string Number = "number";

    public const string Boolean = "boolean";

    public const string Url = "url";

    /// <summary>
    /// Comma-separated values, shown as chips in the UI.
    /// </summary>
    public const string List = "list";
}

/// <summary>
/// Built-in entry fields an owner may choose to show on a public list.
/// Name and image are always shown. Personal flags are not in this set.
/// </summary>
public static class PublicEntryFields
{
    public const string Author = "author";

    public const string Director = "director";

    public const string Actors = "actors";

    public const string Genre = "genre";

    public const string Themes = "themes";

    public const string Link = "link";

    public static readonly string[] Allowed =
    [
        Author,
        Director,
        Actors,
        Genre,
        Themes,
        Link
    ];
}
