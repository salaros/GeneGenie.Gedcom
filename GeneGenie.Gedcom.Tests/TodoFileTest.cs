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
    private const string SolutionFileName = "GeneGenie.Gedcom.sln";
    private const string Header = "# TODO";
    private const string CodeExtension = ".cs";

    private static readonly string[] Kinds = ["question", "assumption", "deferred"];

    private static readonly Lazy<string> RepositoryFolder = new(FindRepositoryFolder);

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
    /// A source in the code names the line it is about, so it can be opened there.
    /// </summary>
    [Fact]
    public void Every_code_source_names_a_line()
    {
        var lines = ReadLines();

        var withoutLine = TopLevelEntries(lines)
            .Where(entry => Source(entry.Text)?.EndsWith(CodeExtension, StringComparison.Ordinal) == true)
            .Select(entry => entry.Line)
            .ToList();

        Assert.Empty(withoutLine);
    }

    /// <summary>
    /// A line number in a source is inside its file. A number past the end means the code moved and the entry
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
        return File.ReadAllLines(Path.Combine(RepositoryFolder.Value, FileName));
    }

    private static IEnumerable<Entry> Entries(string[] lines)
    {
        foreach (var line in lines)
        {
            var match = EntryPattern().Match(line);

            if (match.Success)
            {
                var isSubtask = match.Groups["indent"].Length > 0;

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

        var path = Path.Combine(RepositoryFolder.Value, WithoutLine(source));

        return source.EndsWith('/') ? Directory.Exists(path) : File.Exists(path);
    }

    private static bool LineIsInsideFile(string source)
    {
        var match = string.IsNullOrEmpty(source) ? Match.Empty : LinePattern().Match(source);

        if (!match.Success)
        {
            return true;
        }

        var path = Path.Combine(RepositoryFolder.Value, WithoutLine(source));
        var lastGroup = match.Groups["last"].Success ? "last" : "first";
        var last = int.Parse(match.Groups[lastGroup].Value, CultureInfo.InvariantCulture);

        return File.Exists(path) && last <= File.ReadAllLines(path).Length;
    }

    private static string WithoutLine(string source)
    {
        return LinePattern().Replace(source, string.Empty);
    }

    /// <summary>
    /// Finds the repository root: the first folder above the tests' own that holds the solution.
    /// </summary>
    private static string FindRepositoryFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
            {
                return folder.FullName;
            }
        }

        throw new DirectoryNotFoundException($"No folder above {AppContext.BaseDirectory} holds {SolutionFileName}.");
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

    private sealed record Entry(string Line, bool IsSubtask, char State, string Text);
}
