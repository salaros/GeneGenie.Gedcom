// <copyright file="GedcomLineChange.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// A way to change one line of a file, as <see cref="GedcomLineChanger"/> does.
/// </summary>
public enum GedcomLineChange
{
    /// <summary>
    /// The line comes again, with another value and nothing under it.
    /// </summary>
    Repeated,

    /// <summary>
    /// The line comes again, with another value and the lines under it.
    /// </summary>
    RepeatedWithLines,

    /// <summary>
    /// The line has text where it had a pointer or no value.
    /// </summary>
    GivenText,

    /// <summary>
    /// The line has a pointer where it had text or no value.
    /// </summary>
    GivenPointer,

    /// <summary>
    /// The line has no value.
    /// </summary>
    Emptied,

    /// <summary>
    /// The line has a CONT under it.
    /// </summary>
    Continued,

    /// <summary>
    /// The line has one with a tag GEDCOM doesn't have under it.
    /// </summary>
    GivenUnknownLine,

    /// <summary>
    /// The line has one with a custom tag under it, which has a line of its own.
    /// </summary>
    GivenCustomLine,

    /// <summary>
    /// The line has no value, and one with a custom tag under it.
    /// </summary>
    EmptiedAndGivenCustomLine,

    /// <summary>
    /// The line has a NOTE under it.
    /// </summary>
    GivenNote,
}
