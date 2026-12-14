namespace DLSSGManager;

/// <summary>Which payload a download should produce.</summary>
public enum PayloadPackage
{
    /// <summary>Default to the full release archive.</summary>
    Any,

    /// <summary>The release archive, including the INT8 super-resolution kernels.</summary>
    Full,

    /// <summary>Install only frame generation and XeSS from the release archive.</summary>
    Base,
}

/// <summary>
/// A download endpoint.
///
/// <paramref name="Id"/> is a language-independent identifier used for selection and filtering; the
/// display name is resolved from the string table on demand, so it follows the interface language.
/// <paramref name="Official"/> marks GitHub-operated endpoints. It only affects ordering and wording:
/// content from every source must match the release manifest.
/// </summary>
internal sealed record DownloadSource(string Id, string NameKey, bool Official, string UrlTemplate)
{
    public string Name => Loc.T(NameKey);

    public Uri UrlFor(string repo, string reference) => new(UrlTemplate
        .Replace("{repo}", repo, StringComparison.Ordinal)
        .Replace("{ref}", reference, StringComparison.Ordinal));
}

/// <summary>The endpoints a release can be fetched from, and how a request picks among them.</summary>
internal static class DownloadSources
{
    public const string RepoPath = "sdli1995/dlssg_for_sm86";

    /// <summary>Id meaning "try every source in turn"; see <see cref="ModFetcher.DownloadIntoAsync"/>.</summary>
    public const string AutoSourceId = "auto";

    /// <summary>
    /// Environment variable naming a single source to use, for diagnosing one endpoint in isolation.
    /// An unknown value falls back to trying every source, so a typo cannot silently disable downloading.
    /// </summary>
    public const string SourceFilterVariable = "DLSSGMANAGER_SOURCE";

    public static readonly DownloadSource[] All =
    {
        // The bugfix tags still contain old binaries in the repository tree.
        new("release", "Fetch.SourceRelease", true,
            "https://github.com/{repo}/releases/download/{ref}/dlssg-release-{ref}-x64.zip"),
        new("release-proxy", "Fetch.SourceReleaseProxy", false,
            "https://ghfast.top/https://github.com/{repo}/releases/download/{ref}/dlssg-release-{ref}-x64.zip"),
        // SourceForge's automatic mirror of the repository's releases (project "dlssg-for-sm86.mirror").
        new("sourceforge", "Fetch.SourceSourceForge", false,
            "https://downloads.sourceforge.net/project/dlssg-for-sm86.mirror/{ref}/dlssg-release-{ref}-x64.zip"),
    };

    public static bool IsExplicitChoice(string? sourceId) =>
        !string.IsNullOrWhiteSpace(sourceId) &&
        !string.Equals(sourceId, AutoSourceId, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Sources to attempt, in order. An explicit <paramref name="sourceId"/> limits the attempt to that
    /// source — a deliberate choice should not silently fall back to somewhere the user did not pick.
    /// Otherwise <see cref="SourceFilterVariable"/> may narrow it for diagnostics, and failing that every
    /// source able to deliver the package is tried.
    /// </summary>
    public static IReadOnlyList<DownloadSource> Active(string? sourceId)
    {
        if (IsExplicitChoice(sourceId))
        {
            return All.Where(s => string.Equals(s.Id, sourceId, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        var candidates = All;
        var filter = Environment.GetEnvironmentVariable(SourceFilterVariable);
        if (string.IsNullOrWhiteSpace(filter)) return candidates;

        var matched = candidates.Where(s => s.Id.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (matched.Count > 0) return matched;

        AppPaths.Log(Loc.T("Fetch.UnknownFilter", filter, string.Join(" | ", candidates.Select(s => s.Id))));
        return candidates;
    }

    /// <summary>
    /// Orders source ids for automatic mode: sources that answered their speed test, fastest first, then
    /// the rest in their usual order. A failed probe does not drop a source — the probe is one short
    /// sample, and the full download may well get through where it did not.
    /// </summary>
    public static IReadOnlyList<string> RankIds(IReadOnlyList<string> usualOrder, IReadOnlyList<ModFetcher.SourceProbe> probes)
    {
        var byId = new Dictionary<string, ModFetcher.SourceProbe>(StringComparer.OrdinalIgnoreCase);
        foreach (var probe in probes) byId.TryAdd(probe.SourceId, probe);

        return usualOrder
            .Select((id, index) => (Id: id, Index: index, Probe: byId.GetValueOrDefault(id)))
            .OrderBy(x => x.Probe is { Reachable: true } ? 0 : 1)
            .ThenByDescending(x => x.Probe is { Reachable: true } p ? p.BytesPerSecond : 0)
            .ThenBy(x => x.Index)
            .Select(x => x.Id)
            .ToArray();
    }

    public static IReadOnlyList<DownloadSource> Rank(IReadOnlyList<DownloadSource> sources, IReadOnlyList<ModFetcher.SourceProbe> probes) =>
        RankIds(sources.Select(s => s.Id).ToArray(), probes).Select(id => sources.First(s => s.Id == id)).ToArray();
}
