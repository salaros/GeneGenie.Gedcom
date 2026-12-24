// <copyright file="UnreadableBytesFallback.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Notes that a file has bytes its character set doesn't define, which a character in the text can't tell, as the file may
/// have U+FFFD of its own. In a UTF-8 file it reads them as Windows-1252, which some programs write while the header says
/// UTF-8 or ASCII, or names a character set the library doesn't know. .NET would replace each, and its letter would be lost.
/// </summary>
/// <param name="encoding">The file's character set.</param>
internal sealed class UnreadableBytesFallback(Encoding encoding) : DecoderFallback
{
    /// <inheritdoc/>
    public override int MaxCharCount => 4;

    /// <summary>
    /// Gets a value indicating whether there were such bytes.
    /// </summary>
    public bool IsUsed { get; private set; }

    /// <summary>
    /// Creates the file's character set with this fallback.
    /// </summary>
    /// <returns>The encoding.</returns>
    public Encoding CreateEncoding()
    {
        return Encoding.GetEncoding(encoding.CodePage, EncoderFallback.ReplacementFallback, this);
    }

    /// <inheritdoc/>
    public override DecoderFallbackBuffer CreateFallbackBuffer()
    {
        return new Buffer(this, encoding.CodePage == Encoding.UTF8.CodePage);
    }

    private sealed class Buffer(UnreadableBytesFallback fallback, bool isUtf8) : DecoderFallbackBuffer
    {
        private string text = string.Empty;
        private int position;

        public override int Remaining => text.Length - position;

        public override bool Fallback(byte[] bytesUnknown, int index)
        {
            fallback.IsUsed = true;
            text = isUtf8 ? Encoding.GetEncoding(1252).GetString(bytesUnknown) : "\uFFFD";
            position = 0;
            return text.Length > 0;
        }

        public override char GetNextChar()
        {
            return position < text.Length ? text[position++] : '\0';
        }

        public override bool MovePrevious()
        {
            if (position == 0)
            {
                return false;
            }

            position--;
            return true;
        }

        public override void Reset()
        {
            text = string.Empty;
            position = 0;
        }
    }
}
