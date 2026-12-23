// <copyright file="Windows1252Fallback.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Reads the bytes in a UTF-8 file that aren't UTF-8 as Windows-1252, which some programs write while the header says
/// UTF-8 or ASCII, or names a character set the library doesn't know. .NET would replace each with a question mark, and its letter would be lost.
/// </summary>
internal sealed class Windows1252Fallback : DecoderFallback
{
    /// <inheritdoc/>
    public override int MaxCharCount => 4;

    /// <summary>
    /// Gets a value indicating whether there were such bytes.
    /// </summary>
    public bool IsUsed { get; private set; }

    /// <summary>
    /// Creates an encoding that reads UTF-8 with this fallback.
    /// </summary>
    /// <returns>The encoding.</returns>
    public Encoding CreateEncoding()
    {
        return Encoding.GetEncoding(Encoding.UTF8.CodePage, EncoderFallback.ReplacementFallback, this);
    }

    /// <inheritdoc/>
    public override DecoderFallbackBuffer CreateFallbackBuffer()
    {
        return new Buffer(this);
    }

    private sealed class Buffer(Windows1252Fallback fallback) : DecoderFallbackBuffer
    {
        private string text = string.Empty;
        private int position;

        public override int Remaining => text.Length - position;

        public override bool Fallback(byte[] bytesUnknown, int index)
        {
            fallback.IsUsed = true;
            text = Encoding.GetEncoding(1252).GetString(bytesUnknown);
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
