// <copyright file="Gedcom7RequiredStructures.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Gives a structure the substructures GEDCOM 7.0 requires of it ({1:1} in cardinalities.tsv) when the 5.5.1 data
/// has no value for them: a neutral placeholder, or, where no placeholder would be true, a NOTE holding what the
/// structure said in place of the structure.
/// </summary>
internal static class Gedcom7RequiredStructures
{
    private const string FactType = "Fact";
    private const string EventType = "Event";
    private const string IdentificationNumberType = "Identification number";
    private const string OtherRole = "OTHER";
    private const string RepositoryName = "Unknown";

    // What the 5.5.1 writer writes as the FORM of a file whose format isn't known (GedcomMultimediaRecord.Output),
    // which is taken in any case, as another program may write it.
    private const string MissingFormat = "Unknown";

    // The media type of arbitrary data (RFC 2046, section 4.5.1).
    private const string ArbitraryData = "application/octet-stream";

    private static readonly string[] Ordinances = ["BAPL", "CONL", "ENDL", "INIL", "SLGC", "SLGS"];

    /// <summary>
    /// Gives a record the substructures 7.0 requires of the record itself.
    /// </summary>
    /// <param name="record">A level 0 structure.</param>
    public static void AddToRecord(Gedcom7Node record)
    {
        // record-REPO NAME {1:1}. The writers already give a submitter with no name NAME Unknown.
        if (record.Tag == "REPO" && !Has(record, "NAME"))
        {
            record.Children.Insert(0, new Gedcom7Node("NAME", RepositoryName));
        }
    }

    /// <summary>
    /// Gives a structure's substructures what 7.0 requires of them. It runs before the substructures' own dates are
    /// migrated, so the dates it looks at are still as they were read.
    /// </summary>
    /// <param name="node">The structure, whose substructures are changed or replaced in place.</param>
    /// <param name="isReadFromGedcom7">Whether the structure is from a 7.0 file, whose dates are written as read.</param>
    public static void Add(Gedcom7Node node, bool isReadFromGedcom7)
    {
        if (node.Tag == "ASSO" && !Has(node, "ROLE"))
        {
            node.Children.Insert(0, new Gedcom7Node("ROLE", OtherRole));
        }

        if (node.Tag is "INDI" or "FAM")
        {
            AddTypes(node);
        }

        if (node.Tag == "FILE")
        {
            AddFormat(node);
            node.Children.FindAll(child => child.Tag == "TRAN").ForEach(AddFormat);
        }

        // NAME-TRAN and PLAC-TRAN LANG {1:1}. The language isn't known.
        if (node.Tag is "NAME" or "PLAC")
        {
            foreach (var translation in node.Children.Where(child => child.Tag == "TRAN" && !Has(child, "LANG")))
            {
                translation.Children.Insert(0, new Gedcom7Node("LANG", Gedcom7Language.Undetermined));
            }
        }

        if (node.Tag == "PLAC")
        {
            ReplaceMapsWithoutCoordinates(node);
        }

        if (Ordinances.Contains(node.Tag))
        {
            DateStatuses(node, isReadFromGedcom7);
        }
    }

    private static bool Has(Gedcom7Node node, string tag)
    {
        return node.Children.Exists(child => child.Tag == tag);
    }

    // INDI-FACT, FAM-FACT, IDNO, INDI-EVEN and FAM-EVEN: TYPE {1:1}.
    private static void AddTypes(Gedcom7Node node)
    {
        foreach (var child in node.Children.Where(child => !Has(child, "TYPE")))
        {
            var type = child.Tag switch
            {
                "FACT" => FactType,
                "EVEN" => EventType,
                "IDNO" => IdentificationNumberType,
                _ => null,
            };

            if (type != null)
            {
                child.Children.Insert(0, new Gedcom7Node("TYPE", type));
            }
        }
    }

    // FILE FORM {1:1}, a media type.
    private static void AddFormat(Gedcom7Node file)
    {
        var format = file.Children.Find(child => child.Tag == "FORM");

        if (format == null)
        {
            file.Children.Insert(0, new Gedcom7Node("FORM", ArbitraryData));
        }
        else if (format.Payload.Trim().Length == 0 || format.Payload.Trim().Equals(MissingFormat, StringComparison.OrdinalIgnoreCase))
        {
            format.Payload = ArbitraryData;
        }
    }

    // MAP LATI {1:1} and LONG {1:1}. A coordinate can't be made up, so a map without both is replaced by a NOTE under the
    // place that gives what it has. Gedcom7Grammar makes one with neither an extension structure.
    private static void ReplaceMapsWithoutCoordinates(Gedcom7Node place)
    {
        for (var i = 0; i < place.Children.Count; i++)
        {
            var map = place.Children[i];
            var latitude = map.Children.Find(child => child.Tag == "LATI");
            var longitude = map.Children.Find(child => child.Tag == "LONG");

            if (map.Tag != "MAP" || (latitude == null && longitude == null))
            {
                continue;
            }

            if (Gedcom7Coordinates.TryConvertLatitude(latitude?.Payload, out var gedcom7Latitude)
                && Gedcom7Coordinates.TryConvertLongitude(longitude?.Payload, out var gedcom7Longitude))
            {
                latitude.Payload = gedcom7Latitude;
                longitude.Payload = gedcom7Longitude;
                continue;
            }

            var text = (latitude, longitude) switch
            {
                (_, null) => $"Latitude: {latitude.Payload}",
                (null, _) => $"Longitude: {longitude.Payload}",
                _ => $"Latitude: {latitude.Payload}, longitude: {longitude.Payload}",
            };

            place.Children[i] = map.ToNote(text, "LATI", "LONG");
        }
    }

    // ord-STAT DATE-exact {1:1}. A status with no date gets the ordinance's date when that is an exact date, and is
    // otherwise replaced by a NOTE that gives it, as is one with a date of its own that isn't exact.
    private static void DateStatuses(Gedcom7Node ordinance, bool isReadFromGedcom7)
    {
        var date = ordinance.Children.Find(child => child.Tag == "DATE");
        var exactDate = Gedcom7Migration.ExactDate(ordinance, isReadFromGedcom7);

        for (var i = 0; i < ordinance.Children.Count; i++)
        {
            var status = ordinance.Children[i];

            if (status.Tag != "STAT")
            {
                continue;
            }

            var ownDate = status.Children.Find(child => child.Tag == "DATE");

            if (ownDate != null)
            {
                if (Gedcom7Migration.ExactDate(status, isReadFromGedcom7) == null)
                {
                    ordinance.Children[i] = StatusNote(status, ownDate);
                }
            }
            else if (exactDate != null)
            {
                var statusDate = new Gedcom7Node("DATE", exactDate);
                statusDate.Children.AddRange(date.Children.Where(child => child.Tag == "TIME").Select(time => new Gedcom7Node("TIME", time.Payload)));
                status.Children.Add(statusDate);
            }
            else
            {
                ordinance.Children[i] = status.ToNote($"Status: {status.Payload}");
            }
        }
    }

    // The NOTE for a status and its date, such as "Status: COMPLETED, summer 10:00 (as told)", with the other structures
    // under both.
    private static Gedcom7Node StatusNote(Gedcom7Node status, Gedcom7Node date)
    {
        var time = date.Children.Find(child => child.Tag == "TIME");
        var phrase = date.Children.Find(child => child.Tag == "PHRASE");
        var said = string.Join(' ', new[] { date.Payload, time?.Payload }.Where(text => !string.IsNullOrEmpty(text)));

        if (!string.IsNullOrWhiteSpace(phrase?.Payload))
        {
            said = said.Length == 0 ? phrase.Payload : $"{said} ({phrase.Payload})";
        }

        return status.ToNote(said.Length == 0 ? $"Status: {status.Payload}" : $"Status: {status.Payload}, {said}", "DATE", "PHRASE", "TIME");
    }
}
