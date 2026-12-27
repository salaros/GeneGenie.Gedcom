// <copyright file="Repository.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.DataHelperExtensions;

/// <summary>
/// Finds the source the tests were built from, for a test that checks the repository's own files.
/// </summary>
public static class Repository
{
    private const string SolutionFileName = "GeneGenie.Gedcom.sln";

    private static readonly Lazy<string> RootFolder = new(FindRoot);

    /// <summary>
    /// Gets the repository's root: the first folder above the tests' own that holds the solution.
    /// </summary>
    public static string Root => RootFolder.Value;

    private static string FindRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
            {
                return folder.FullName;
            }
        }

        throw new DirectoryNotFoundException($"No folder above {AppContext.BaseDirectory} holds {SolutionFileName}.");
    }
}
