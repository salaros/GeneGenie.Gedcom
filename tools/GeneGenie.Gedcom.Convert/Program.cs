// <copyright file="Program.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Convert;

/// <summary>
/// Reads a GEDCOM file with the library, prints the reader's warnings, and writes the file back as 5.5.1 or 7.0.
/// Run it to see what the library makes of a file without writing a test first.
/// </summary>
public static class Program
{
    private const int Succeeded = 0;
    private const int ReadFailed = 1;
    private const int BadArguments = 2;

    private const string Gedcom7 = "7";
    private const string Gedcom551 = "551";

    private const string Usage = """
        Reads a GEDCOM file, prints the reader's warnings to standard error, and writes the file again.

        Usage: dotnet run --project tools/GeneGenie.Gedcom.Convert -- <file.ged> [options]

          --to 7|551     The version to write: 7 for 7.0 (the default), 551 for 5.5.1.
          --out <file>   Where to write it, in a folder that is made if it isn't there. Without it the file
                         goes to standard output.
          --check        Read the file and print its warnings, but write nothing.
          --renumber     Give the records new ids, as the reader does by default. Without it the ids in the
                         file are kept, so the output lines up with the input.

        Exit code: 0 when the file was read, 1 when the reader gave up on it, 2 for bad arguments.
        """;

    /// <summary>
    /// Runs the conversion.
    /// </summary>
    /// <param name="args">The input file and the options, as <see cref="Usage"/> lists them.</param>
    /// <returns>The exit code.</returns>
    public static int Main(string[] args)
    {
        var options = Options.Parse(args);

        if (options == null)
        {
            Console.Error.WriteLine(Usage);
            return BadArguments;
        }

        if (!File.Exists(options.Input))
        {
            Console.Error.WriteLine($"{options.Input}: no such file");
            return ReadFailed;
        }

        var reader = GedcomRecordReader.CreateReader(options.Input, replaceXRefs: options.Renumber);

        foreach (var warning in reader.Warnings)
        {
            Console.Error.WriteLine($"{options.Input}:{warning.LineNumber}: {warning.Code}: {warning.Message}");
        }

        // The parser's error state holds only the last line's, so a line the reader gave up on shows as a warning.
        if (reader.Warnings.Any(warning => warning.Code == GedcomReaderWarningCode.ParseError))
        {
            return ReadFailed;
        }

        if (reader.Parser.ErrorState != GedcomErrorState.NoError)
        {
            Console.Error.WriteLine($"{options.Input}: {GedcomParser.GedcomErrorString(reader.Parser.ErrorState)}");
            return ReadFailed;
        }

        if (!options.Check)
        {
            Write(reader.Database, options);
        }

        return Succeeded;
    }

    // The file is written whole or not at all: a writer that throws leaves no file behind, rather than an empty one.
    private static void Write(GedcomDatabase database, Options options)
    {
        using var buffer = new MemoryStream();

        if (options.Version == Gedcom7)
        {
            Gedcom7RecordWriter.OutputGedcom(database, buffer);
        }
        else
        {
            GedcomRecordWriter.OutputGedcom(database, buffer);
        }

        if (options.Output != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(options.Output)));
        }

        using var output = options.Output == null ? Console.OpenStandardOutput() : File.Create(options.Output);
        buffer.WriteTo(output);
    }

    /// <summary>
    /// The command line, read.
    /// </summary>
    private sealed record Options(string Input, string Version, string Output, bool Check, bool Renumber)
    {
        /// <summary>
        /// Reads the command line.
        /// </summary>
        /// <returns>The options, or null when the command line is wrong or asks for help.</returns>
        public static Options Parse(string[] args)
        {
            var options = new Options(null, Gedcom7, null, false, false);

            for (var i = 0; i < args.Length; i++)
            {
                var hasValue = i + 1 < args.Length;

                switch (args[i])
                {
                    case "--to" when hasValue && args[i + 1] is Gedcom7 or Gedcom551:
                        options = options with { Version = args[++i] };
                        break;
                    // A file whose name starts with a dash can still be given, as ./-name.
                    case "--out" when hasValue && args[i + 1] is not ("" or ['-', ..]):
                        options = options with { Output = args[++i] };
                        break;
                    case "--check":
                        options = options with { Check = true };
                        break;
                    case "--renumber":
                        options = options with { Renumber = true };
                        break;
                    default:
                        if (args[i].StartsWith('-') || options.Input != null)
                        {
                            return null;
                        }

                        options = options with { Input = args[i] };
                        break;
                }
            }

            return options.Input == null ? null : options;
        }
    }
}
