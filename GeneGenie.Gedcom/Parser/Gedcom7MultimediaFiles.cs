// <copyright file="Gedcom7MultimediaFiles.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Writes a multimedia file's location and format the way GEDCOM 7.0 requires them: the location as a URL (the
/// FilePath data type, a WHATWG valid URL string) and the format as a media type, where 5.5.1 had a path and a
/// format word such as jpg.
/// </summary>
internal static partial class Gedcom7MultimediaFiles
{
    // The media type of arbitrary data (RFC 2046, section 4.5.1).
    private const string ArbitraryData = "application/octet-stream";

    // RFC 2045 section 5.1 allows a subtype that starts with x- for a format that has no registered media type.
    private const string UnregisteredApplication = "application/x-";

    // The characters a media subtype may have besides ASCII letters and digits (RFC 6838 section 4.2).
    private const string SubtypeSymbols = "!#$&-^_.+";

    // The ASCII characters a URL can't hold as they are, which are percent-encoded: those outside the WHATWG URL code
    // points, % when it doesn't start an escape, and ? and #, which would start a query or a fragment where the path
    // had a file name. A 7.0 local file path has no query or fragment (gedcom-2-data-types.md, File Path).
    private const string UrlEscapedSymbols = " \"#%<>?[]^`{|}";

    // Those that a URL which already has its scheme can't have either. Its %, ?, #, [ and ] mean what they do in any URL.
    private const string UrlSymbolsNeverAllowed = " \"<>\\^`{|}";

    // The number of hexadecimal digits after % in a percent-encoded byte (RFC 3986 section 2.1).
    private const int EscapeDigits = 2;

    // The migration guide's table (migrate.md, Non-pointer OBJE Substructures), then the guide's own example, jpg,
    // and the media types the IANA registers for other formats 5.5.1 files use.
    private static readonly Dictionary<string, string> MediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bmp"] = "image/bmp",
        ["gif"] = "image/gif",
        ["jpeg"] = "image/jpeg",
        ["ole"] = "application/ole",
        ["pcx"] = "image/vnd.zbrush.pcx",
        ["tiff"] = "image/tiff",
        ["wav"] = "audio/wav",

        ["jpg"] = "image/jpeg",
        ["tif"] = "image/tiff",
        ["png"] = "image/png",
        ["svg"] = "image/svg+xml",
        ["webp"] = "image/webp",
        ["mp3"] = "audio/mpeg",
        ["mp4"] = "video/mp4",
        ["mpg"] = "video/mpeg",
        ["mpeg"] = "video/mpeg",
        ["mov"] = "video/quicktime",
        ["pdf"] = "application/pdf",
        ["doc"] = "application/msword",
        ["rtf"] = "application/rtf",
        ["xml"] = "application/xml",
        ["txt"] = "text/plain",
        ["htm"] = "text/html",
        ["html"] = "text/html",
        ["ged"] = "text/vnd.familysearch.gedcom",
    };

    // The formats GEDCOM 5.5.1 lists (MULTIMEDIA_FORMAT: bmp, gif, jpg, ole, pcx, tif, wav) for the media types the
    // migration guide's table maps them to, and image/jpg, which FamilySearch's filename-1.ged gives.
    private static readonly Dictionary<string, string> Gedcom551Formats = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/bmp"] = "bmp",
        ["image/gif"] = "gif",
        ["image/jpeg"] = "jpg",
        ["image/jpg"] = "jpg",
        ["application/ole"] = "ole",
        ["image/vnd.zbrush.pcx"] = "pcx",
        ["image/tiff"] = "tif",
        ["audio/wav"] = "wav",
    };

    /// <summary>
    /// Gives the media type for a file's format.
    /// </summary>
    /// <param name="format">
    /// The format: a 5.5.1 format such as jpg, a file name extension such as .jpg, or a media type read from a 7.0 file.
    /// </param>
    /// <returns>
    /// The media type. A media type is kept, and a format with no registered media type gets an unregistered
    /// application/x- type.
    /// </returns>
    public static string MediaType(string format)
    {
        var trimmed = format.Trim();

        if (trimmed.Length == 0)
        {
            return format;
        }

        if (IsMediaType(trimmed))
        {
            return trimmed;
        }

        var extension = trimmed.TrimStart('.');

        if (MediaTypes.TryGetValue(extension, out var mediaType))
        {
            return mediaType;
        }

        var subtype = new string(extension.ToLowerInvariant().Where(IsSubtypeCharacter).ToArray());
        return subtype.Length == 0 ? ArbitraryData : UnregisteredApplication + subtype;
    }

    /// <summary>
    /// Checks whether a text is a media type.
    /// </summary>
    /// <param name="text">The text, such as image/jpeg or text/plain; charset=utf-8.</param>
    /// <returns>True if it is one.</returns>
    public static bool IsMediaType(string text)
    {
        return MediaTypeGrammar().IsMatch(text);
    }

    /// <summary>
    /// Gives the GEDCOM 5.5.1 format for a GEDCOM 7.0 file's media type, for writing it to 5.5.1, whose
    /// MULTIMEDIA_FORMAT is a format word rather than a media type.
    /// </summary>
    /// <param name="mediaType">The media type, such as image/jpeg.</param>
    /// <param name="filename">The file's location, whose extension names a format 5.5.1 doesn't list.</param>
    /// <returns>
    /// One of the words 5.5.1 lists, such as jpg, for a media type the migration guide maps from it; else the
    /// extension the library maps to the media type, such as txt for text/plain; else the file name's extension;
    /// else the media type's subtype without an x- prefix, such as other for application/x-other.
    /// </returns>
    public static string Gedcom551Format(string mediaType, string filename)
    {
        var trimmed = mediaType.Trim();

        if (Gedcom551Formats.TryGetValue(trimmed, out var format))
        {
            return format;
        }

        foreach (var (extension, type) in MediaTypes)
        {
            if (string.Equals(type, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return extension;
            }
        }

        var path = (filename ?? string.Empty).Split('?', '#')[0];
        var name = path[(path.LastIndexOf('/') + 1)..];
        var dot = name.LastIndexOf('.');

        if (dot > 0 && name[(dot + 1)..] is { Length: > 0 } fileExtension && fileExtension.All(char.IsAsciiLetterOrDigit))
        {
            return fileExtension.ToLowerInvariant();
        }

        var subtype = trimmed[(trimmed.IndexOf('/') + 1)..];
        return subtype.StartsWith("x-", StringComparison.OrdinalIgnoreCase) ? subtype[2..] : subtype;
    }

    /// <summary>
    /// Gives the URL for a file's location.
    /// </summary>
    /// <param name="path">A 5.5.1 path, such as d:\Media\scan.jpg, or a URL.</param>
    /// <returns>
    /// The URL. A URL with a scheme is kept, with the characters that no URL has percent-encoded. An absolute path becomes a file URL in RFC 8089's form, such as
    /// file:///d:/Media/scan.jpg, and a relative path a relative URL with slashes. A character a URL can't hold is
    /// percent-encoded, and an existing percent-encoded byte is kept, so a URL read from a 7.0 file is unchanged.
    /// </returns>
    public static string Url(string path)
    {
        var trimmed = path.Trim();

        if (trimmed.Length == 0)
        {
            return path;
        }

        if (UrlScheme().IsMatch(trimmed))
        {
            // A file URL's backslashes are a path's.
            var isFile = trimmed.StartsWith("file:", StringComparison.OrdinalIgnoreCase);
            return Encode(isFile ? trimmed.Replace('\\', '/') : trimmed, UrlSymbolsNeverAllowed);
        }

        var slashed = trimmed.Replace('\\', '/');

        if (DriveLetter().IsMatch(slashed))
        {
            // RFC 8089 appendix E.2: a DOS drive letter is the first segment of the path, file:///c:/path.
            return $"file:///{slashed[..2]}/{Encode(slashed[2..].TrimStart('/'), UrlEscapedSymbols)}";
        }

        if (slashed.StartsWith("//", StringComparison.Ordinal))
        {
            // RFC 8089 appendix E.3: a UNC path \\host\share is the URL file://host/share.
            return "file:" + Encode(slashed, UrlEscapedSymbols);
        }

        return (slashed.StartsWith('/') ? "file://" : string.Empty) + Encode(slashed, UrlEscapedSymbols);
    }

    private static bool IsSubtypeCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || SubtypeSymbols.Contains(character);
    }

    // Percent-encodes, byte by byte in UTF-8 (RFC 3986 sections 2.1 and 2.5), the ASCII characters a URL can't hold.
    // A letter outside ASCII is a URL code point, which a valid URL string may hold as it is.
    private static string Encode(string path, string escapedSymbols)
    {
        var url = new StringBuilder();

        for (var i = 0; i < path.Length; i++)
        {
            var character = path[i];
            var isEscape = character == '%' && i + EscapeDigits < path.Length
                && char.IsAsciiHexDigit(path[i + 1]) && char.IsAsciiHexDigit(path[i + 2]);

            if (!isEscape && ((char.IsAscii(character) && char.IsControl(character)) || escapedSymbols.Contains(character)))
            {
                url.Append(CultureInfo.InvariantCulture, $"%{(int)character:X2}");
            }
            else
            {
                url.Append(character);
            }
        }

        return url.ToString();
    }

    // A URL scheme (RFC 3986 section 3.1), such as https: or file:. A single letter before the colon is a drive letter.
    [GeneratedRegex("^[A-Za-z][A-Za-z0-9+.-]+:")]
    private static partial Regex UrlScheme();

    // grammar.abnf, MediaType: a type and a subtype of RFC 6838, and any parameters of RFC 9110. The space after a semicolon
    // is matched only before a parameter, so that there is one way to match it: two take time without end on a long text.
    [GeneratedRegex("""^[A-Za-z0-9][A-Za-z0-9!#$&^_.+-]{0,126}/[A-Za-z0-9][A-Za-z0-9!#$&^_.+-]{0,126}([ \t]*;([ \t]*[A-Za-z0-9!#$%&'*+.^_`|~-]+=([A-Za-z0-9!#$%&'*+.^_`|~-]+|"([^"\\\r\n]|\\.)*"))?)*\z""")]
    private static partial Regex MediaTypeGrammar();

    [GeneratedRegex("^[A-Za-z]:")]
    private static partial Regex DriveLetter();
}
