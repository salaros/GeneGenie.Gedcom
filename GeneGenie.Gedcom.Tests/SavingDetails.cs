// <copyright file="SavingDetails.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// The part of a header that says when and by which program its file was saved. A file read and saved again has its own,
/// so a test that compares the rest of the two headers makes these the same first.
/// </summary>
internal static class SavingDetails
{
    /// <summary>
    /// Copies the details from the header of the file that was read to the header of the file written from it.
    /// </summary>
    /// <param name="original">The header of the file that was read.</param>
    /// <param name="rewritten">The header of the file written from it.</param>
    public static void Copy(GedcomHeader original, GedcomHeader rewritten)
    {
        rewritten.TransmissionDate = original.TransmissionDate;
        rewritten.ApplicationSystemId = original.ApplicationSystemId;
        rewritten.ApplicationName = original.ApplicationName;
        rewritten.ApplicationVersion = original.ApplicationVersion;
        rewritten.Corporation = original.Corporation;
        rewritten.CorporationAddress = original.CorporationAddress;
    }
}
