// <copyright file="Gedcom7Gap.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Marks a test for behaviour that FamilySearch GEDCOM 7.0.18 requires and the library doesn't have yet.
/// Such a test is skipped rather than deleted, so the list of skipped tests is the list of known gaps;
/// remove the skip when the gap is closed.
/// </summary>
public static class Gedcom7Gap
{
    /// <summary>
    /// Starts the skip reason of every known gap, so they can be found together in a test report.
    /// </summary>
    public const string Prefix = "GEDCOM 7.0.18 gap: ";
}
