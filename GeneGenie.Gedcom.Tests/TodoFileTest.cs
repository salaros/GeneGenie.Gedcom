// <copyright file="TodoFileTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// Tests that TODO.md at the repository root keeps the todo-md shape (https://github.com/todo-md/todo-md): one open
/// entry a line, each with a kind and a source that can be followed. A settled entry is deleted, not ticked.
/// </summary>
public sealed partial class TodoFileTest
{
    private const string FileName = "TODO.md";
    private const string Header = "# TODO";
    private const string CodeExtension = ".cs";

    private static readonly string[] Kinds = ["question", "assumption", "deferred"];

    // What a code source can name: the library, the tests and the tools.
    private static readonly Assembly[] Assemblies = [typeof(GedcomDatabase).Assembly, typeof(TodoFileTest).Assembly, typeof(Convert.Program).Assembly];

    /// <summary>
    /// The file opens with the header todo-md asks for.
    /// </summary>
    [Fact]
    public void File_opens_with_the_todo_header()
    {
        var lines = ReadLines();

        var first = lines.FirstOrDefault(line => line.Trim().Length > 0);

        Assert.Equal(Header, first);
    }

    /// <summary>
    /// A list line with a checkbox is an entry in todo-md's shape, <c>- [ ] text</c>, so the other rules see it. A
    /// line such as <c>* [ ] text</c>, <c>- [] text</c> or <c>- [ ]text</c> would otherwise be skipped by all of them.
    /// </summary>
    [Fact]
    public void Every_checkbox_line_is_an_entry()
    {
        var lines = ReadLines();

        var malformed = lines.Where(line => CheckboxPattern().IsMatch(line) && !EntryPattern().IsMatch(line)).ToList();

        Assert.Empty(malformed);
    }

    /// <summary>
    /// A settled entry leaves the file in the commit that settles it, so no entry is ticked or declined.
    /// </summary>
    [Fact]
    public void Every_entry_is_open()
    {
        var lines = ReadLines();

        var settled = Entries(lines).Where(entry => entry.State != ' ').Select(entry => entry.Line).ToList();

        Assert.Empty(settled);
    }

    /// <summary>
    /// Every entry says what would settle it with exactly one of the three kinds, and carries no other tag.
    /// </summary>
    [Fact]
    public void Every_entry_has_a_known_kind()
    {
        var lines = ReadLines();

        var unknown = TopLevelEntries(lines)
            .Where(entry => !HasOneKnownKind(entry.Text))
            .Select(entry => entry.Line)
            .ToList();

        Assert.Empty(unknown);
    }

    /// <summary>
    /// Every entry ends with a source in brackets that can be followed: a web address, a tracker key such as
    /// <c>jira:KEY-123</c>, a file in the repository, or a folder written with its slash, such as <c>docs/</c>. A
    /// folder without the slash is read as a file, as todo-md treats a bare name as prose.
    /// </summary>
    [Fact]
    public void Every_entry_names_a_source_that_exists()
    {
        var lines = ReadLines();

        var broken = TopLevelEntries(lines)
            .Where(entry => !SourceExists(Source(entry.Text)))
            .Select(entry => entry.Line)
            .ToList();

        Assert.Empty(broken);
    }

    /// <summary>
    /// A source in the code names no line, as a line's number changes with every edit above it. It names the member it is
    /// about, such as <c>GedcomDate.cs#ParseDateString</c>, or only the file when it is about the whole type.
    /// </summary>
    [Fact]
    public void No_code_source_names_a_line()
    {
        var lines = ReadLines();

        var withLine = TopLevelEntries(lines)
            .Where(entry => Source(entry.Text) is { } source && LinePattern().IsMatch(source) && WithoutPlace(source).EndsWith(CodeExtension, StringComparison.Ordinal))
            .Select(entry => entry.Line)
            .ToList();

        Assert.Empty(withLine);
    }

    /// <summary>
    /// The member a source names is in the type its file is named after. One that isn't was renamed, moved or deleted, so
    /// the entry points nowhere, or may be settled.
    /// </summary>
    [Fact]
    public void Every_member_a_source_names_exists()
    {
        var lines = ReadLines();

        var missing = TopLevelEntries(lines)
            .Where(entry => !MemberExists(Source(entry.Text)))
            .Select(entry => entry.Line)
            .ToList();

        Assert.Empty(missing);
    }

    /// <summary>
    /// A line number in a source is inside its file. A number past the end means the text moved and the entry
    /// points nowhere.
    /// </summary>
    [Fact]
    public void Every_source_line_is_inside_its_file()
    {
        var lines = ReadLines();

        var pastTheEnd = TopLevelEntries(lines)
            .Where(entry => !LineIsInsideFile(Source(entry.Text)))
            .Select(entry => entry.Line)
            .ToList();

        Assert.Empty(pastTheEnd);
    }

    private static string[] ReadLines()
    {
        return File.ReadAllLines(Path.Combine(Repository.Root, FileName));
    }

    private static IEnumerable<Entry> Entries(string[] lines)
    {
        foreach (var line in lines)
        {
            var match = EntryPattern().Match(line);

            if (match.Success)
            {
                // Markdown takes less than two spaces for an entry of its own.
                var isSubtask = match.Groups["indent"].Length > 1;

                yield return new Entry(line, isSubtask, match.Groups["state"].Value[0], match.Groups["text"].Value);
            }
        }
    }

    /// <summary>
    /// The entries that are not subtasks. A subtask takes its kind and source from the entry above it.
    /// </summary>
    private static IEnumerable<Entry> TopLevelEntries(string[] lines)
    {
        return Entries(lines).Where(entry => !entry.IsSubtask);
    }

    private static bool HasOneKnownKind(string text)
    {
        var tags = TagPattern().Matches(text).Select(match => match.Groups["tag"].Value).ToList();

        return tags.Count == 1 && Kinds.Contains(tags[0]);
    }

    private static string Source(string text)
    {
        var match = SourcePattern().Match(text);

        return match.Success ? match.Groups["source"].Value.Trim() : null;
    }

    private static bool SourceExists(string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return false;
        }

        var isWebAddress = Uri.TryCreate(source, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

        if (isWebAddress)
        {
            return true;
        }

        if (TrackerKeyPattern().IsMatch(source))
        {
            return true;
        }

        var path = Path.Combine(Repository.Root, WithoutPlace(source));

        return source.EndsWith('/') ? Directory.Exists(path) : File.Exists(path);
    }

    private static bool MemberExists(string source)
    {
        var match = string.IsNullOrEmpty(source) ? Match.Empty : MemberPattern().Match(source);

        if (!match.Success)
        {
            return true;
        }

        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var typeName = Path.GetFileNameWithoutExtension(WithoutPlace(source));

        // A generic type's name ends with ` and how many type parameters it has.
        return Assemblies.SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Name.Split('`')[0] == typeName)
            .Any(type => type.GetMember(match.Groups["member"].Value, Declared).Length > 0);
    }

    private static bool LineIsInsideFile(string source)
    {
        var match = string.IsNullOrEmpty(source) ? Match.Empty : LinePattern().Match(source);

        if (!match.Success)
        {
            return true;
        }

        var path = Path.Combine(Repository.Root, WithoutPlace(source));
        var first = int.Parse(match.Groups["first"].Value, CultureInfo.InvariantCulture);
        var lastGroup = match.Groups["last"].Success ? "last" : "first";
        var last = int.Parse(match.Groups[lastGroup].Value, CultureInfo.InvariantCulture);

        return File.Exists(path) && first > 0 && first <= last && last <= File.ReadAllLines(path).Length;
    }

    // The source's path, without the line or member after it.
    private static string WithoutPlace(string source)
    {
        return MemberPattern().Replace(LinePattern().Replace(source, string.Empty), string.Empty);
    }

    [GeneratedRegex(@"^(?<indent>\s*)-\s\[(?<state>[^\]])\]\s+(?<text>.*)$")]
    private static partial Regex EntryPattern();

    [GeneratedRegex(@"^\s*[-*+]\s*\[")]
    private static partial Regex CheckboxPattern();

    [GeneratedRegex(@"(?:^|\s)#(?<tag>[A-Za-z][\w-]*)")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\((?<source>[^()]+)\)\s*$")]
    private static partial Regex SourcePattern();

    [GeneratedRegex(@"^[a-z]+:[A-Z][A-Z0-9]*-\d+$")]
    private static partial Regex TrackerKeyPattern();

    [GeneratedRegex(@":(?<first>\d+)(?:-(?<last>\d+))?$")]
    private static partial Regex LinePattern();

    [GeneratedRegex(@"(?<=\.cs)#(?<member>\w+)$")]
    private static partial Regex MemberPattern();

    private sealed record Entry(string Line, bool IsSubtask, char State, string Text);
}
