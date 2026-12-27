// <copyright file="GedcomConvertTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Tools;

/// <summary>
/// Tests the converter in tools/GeneGenie.Gedcom.Convert, which compare-output.ps1 and show-lines.ps1 also run.
/// </summary>
public sealed class GedcomConvertTest : IDisposable
{
    // As the converter's usage lists them.
    private const int Succeeded = 0;
    private const int BadArguments = 2;

    private readonly TempGedcomFiles files = new();
    private readonly string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly string input;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomConvertTest"/> class, with a small file to convert.
    /// </summary>
    public GedcomConvertTest()
    {
        input = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI"));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();

        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// A folder that isn't there yet is made for the output, rather than the conversion ending in an exception.
    /// </summary>
    [Fact]
    public void Output_folder_that_does_not_exist_is_made()
    {
        var output = Path.Combine(folder, "new", "output.ged");

        Convert.Program.Main([input, "--out", output]);

        Assert.True(File.Exists(output));
    }

    /// <summary>
    /// An option that has to be followed by a value, and isn't, is refused. <c>--out --check</c> once wrote a file
    /// named --check. The value is empty when a script's variable for it isn't set.
    /// </summary>
    /// <param name="options">The options, separated by spaces.</param>
    [Theory]
    [InlineData("--out")]
    [InlineData("--out ")]
    [InlineData("--out --check")]
    [InlineData("--to")]
    [InlineData("--to --check")]
    public void Option_without_its_value_is_refused(string options)
    {
        var exitCode = Convert.Program.Main([input, .. options.Split(' ')]);

        Assert.Equal(BadArguments, exitCode);
    }

    /// <summary>
    /// Checking a file is reading it, so it leaves no output even when an output file is named.
    /// </summary>
    [Fact]
    public void Check_writes_no_file()
    {
        var output = Path.Combine(folder, "output.ged");

        Convert.Program.Main([input, "--check", "--out", output]);

        Assert.False(File.Exists(output));
    }

    /// <summary>
    /// Each version that can be asked for is the one written.
    /// </summary>
    /// <param name="option">The value of <c>--to</c>.</param>
    /// <param name="version">The version in the header of the file written.</param>
    [Theory]
    [InlineData("7", "2 VERS 7.0")]
    [InlineData("551", "2 VERS 5.5.1")]
    public void Version_asked_for_is_written(string option, string version)
    {
        var output = files.NewPath();

        Convert.Program.Main([input, "--to", option, "--out", output]);

        Assert.Contains(version, File.ReadAllLines(output));
    }

    /// <summary>
    /// A file that was read and written gives the exit code that says so, as compare-output.ps1 relies on it.
    /// </summary>
    [Fact]
    public void Conversion_that_worked_says_so()
    {
        var exitCode = Convert.Program.Main([input, "--out", files.NewPath()]);

        Assert.Equal(Succeeded, exitCode);
    }
}
