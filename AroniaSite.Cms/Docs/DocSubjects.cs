using AroniaSite.Model;

namespace AroniaSite.Cms.Docs;

/// <summary>
/// The subjects the docs are grouped by, in the order <see cref="DocSubject"/> lists them: in the navigation, in the lists of a
/// kind's pages and on the docs' front page.
/// </summary>
public static class DocSubjects
{
    /// <summary>A subject's name, as the admin shows it too.</summary>
    public static string NameOf(DocSubject subject) => subject switch
    {
        DocSubject.ContentModel => "Content model",
        DocSubject.ChangesetsAndPlans => "Changesets and plans",
        DocSubject.FrontEnds => "Front ends",
        DocSubject.SiteFeatures => "Site features",
        DocSubject.Apis => "APIs",
        DocSubject.ToolsAndAgents => "Tools and agents",
        DocSubject.EventsAndJobs => "Events and jobs",
        DocSubject.AccessAndSecurity => "Access and security",
        DocSubject.DevelopAndTest => "Develop and test",
        DocSubject.DeployAndOperate => "Deploy and operate",
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, null),
    };

    /// <summary>Pages by subject, in the subjects' order, each subject's pages in the order given; pages without one come first, under no name.</summary>
    public static IReadOnlyList<DocsGroup> Group(IEnumerable<DocsNode> pages) =>
        [.. pages.GroupBy(page => page.Subject).OrderBy(group => group.Key is { } subject ? (int)subject : -1)
            .Select(group => new DocsGroup(group.Key is { } subject ? NameOf(subject) : null, [.. group]))];
}

/// <summary>Docs pages listed together under a name, or under none.</summary>
public sealed record DocsGroup(string? Title, IReadOnlyList<DocsNode> Pages);
