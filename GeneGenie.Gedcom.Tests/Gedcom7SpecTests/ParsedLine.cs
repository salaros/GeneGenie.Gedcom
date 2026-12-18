// <copyright file="ParsedLine.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// One line as <see cref="GedcomParser"/> reported it.
/// </summary>
/// <param name="Level">The level number at the start of the line.</param>
/// <param name="Xref">The cross-reference identifier the line defines, without its at signs, or an empty string.</param>
/// <param name="Tag">The tag.</param>
/// <param name="Value">The line value.</param>
/// <param name="ValueType">Whether the value is a pointer, text, or absent.</param>
public sealed record ParsedLine(int Level, string Xref, string Tag, string Value, GedcomLineValueType ValueType);
