// <copyright file="UnwritableIndividual.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.DataHelperExtensions;

/// <summary>
/// An individual that can't be written, so a test can see what a save that fails halfway leaves behind.
/// </summary>
/// <param name="database">The database to add the individual to.</param>
public sealed class UnwritableIndividual(GedcomDatabase database) : GedcomIndividualRecord(database)
{
    /// <inheritdoc/>
    public override void Output(TextWriter sw)
    {
        throw new InvalidOperationException("This record can't be written.");
    }
}
