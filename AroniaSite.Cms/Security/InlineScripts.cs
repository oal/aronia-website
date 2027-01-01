using AroniaSite.Cms.Docs;

namespace AroniaSite.Cms.Security;

/// <summary>
/// The page's inline scripts, before the first paint or beside the markup they help draw: their text is hashed into the
/// Content Security Policy (<see cref="SiteSecurityHeaders"/>), so a change here is allowed without widening the policy.
/// </summary>
public static class InlineScripts
{
    /// <summary>Every inline script body the site renders, for the policy's hashes. A new one belongs here too.</summary>
    public static IReadOnlyList<string> All =>
        [Speculation, Fold, Glance, Topics, .. FrontEnds.All.Select(frontEnd => FirstPaint(frontEnd.Key))];

    /// <summary>Prerender a page when the pointer rests on a link to it: the site's own pages, not the CMS's or search.</summary>
    public const string Speculation =
        """{"prerender":[{"where":{"and":[{"href_matches":"/*"},{"not":{"href_matches":["/admin*","/api/*","/auth/*","/oauth/*","/mcp*","/__aronia/*","/search*"]}}]},"eagerness":"moderate"}]}""";

    /// <summary>Folds the docs navigation away on a narrow screen, until it is asked for.</summary>
    public const string Fold = """
        // The navigation starts open (so it works without JavaScript); on a narrow screen it folds away until asked for.
        (function () {
          var nav = document.querySelector(".docs-nav");
          if (nav && window.matchMedia("(max-width: 860px)").matches) nav.removeAttribute("open");
        })();
        """;

    /// <summary>
    /// Keeps "At a glance" closed for a reader who has closed it, on every docs page and before it paints, until they open it
    /// again. A page shown again from the back/forward cache, a prerendered one and one open in another tab catch up.
    /// </summary>
    public const string Glance = """
        (function () {
          var glance = document.querySelector('.glance'), key = 'aronia-glance';
          function follow() {
            try { glance.open = localStorage.getItem(key) !== 'closed'; } catch (e) {}
          }
          follow();
          // The click comes before the box opens or closes. (The toggle event also fires when the page is parsed.)
          glance.querySelector('summary').addEventListener('click', function () {
            try { if (glance.open) localStorage.setItem(key, 'closed'); else localStorage.removeItem(key); } catch (e) {}
          });
          addEventListener('pageshow', function (event) { if (event.persisted) follow(); });
          document.addEventListener('prerenderingchange', follow);
          addEventListener('storage', function (event) { if (event.key === key) follow(); });
        })();
        """;

    /// <summary>
    /// Opens the docs' topic that is pressed, and the one the address names (/docs#front-ends), before the page paints. The browser
    /// scrolls to it: in the accordion to its heading, beside the list to the top (scroll-margin-top in docs.css).
    /// </summary>
    public const string Topics = """
        (function () {
          var buttons = Array.from(document.querySelectorAll('.topics > h2 button'));
          function open(button) {
            buttons.forEach(function (other) {
              other.setAttribute('aria-expanded', String(other === button));
              document.getElementById(other.getAttribute('aria-controls')).toggleAttribute('data-on', other === button);
            });
          }
          function named() {
            return buttons.find(function (button) { return '#' + button.parentElement.id === location.hash; });
          }
          buttons.forEach(function (button) {
            button.addEventListener('click', function () {
              // In the accordion, the topic closing above moves the button: keep it under the finger.
              var top = button.getBoundingClientRect().top;
              open(button);
              scrollBy({ top: button.getBoundingClientRect().top - top, behavior: 'instant' });
              // In the address, so Back from a guide returns to its topic, and a topic can be linked to.
              history.replaceState(history.state, '', '#' + button.parentElement.id);
            });
          });
          addEventListener('hashchange', function () {
            var button = named() || (location.hash ? null : buttons[0]);
            if (button) open(button);
          });
          open(named() || buttons[0]);
        })();
        """;

    /// <summary>
    /// Before the page paints: marks it as scripted, so the hero demo can hide what it animates in without a flash, and names
    /// the reader's front end (?frontend=, else the one they picked before, else the page's default), so the docs show only its
    /// variants (VariantView) without a flash either.
    /// </summary>
    public static string FirstPaint(string frontEnd) => $$"""
        (function () {
          var d = document.documentElement, known = /^({{string.Join('|', FrontEnds.All.Select(frontEnd => frontEnd.Key))}})$/, f = null;
          d.classList.add('js');
          try {
            f = (new URLSearchParams(location.search).get('frontend') || '').trim().toLowerCase();
            if (!known.test(f)) f = localStorage.getItem('aronia-frontend');
          } catch (e) {}
          d.dataset.frontend = known.test(f) ? f : '{{frontEnd}}';
        })()
        """;

    public static string FoldScript => $"<script>{Fold}</script>";

    public static string GlanceScript => $"<script>{Glance}</script>";

    public static string TopicsScript => $"<script>{Topics}</script>";

    public static string FirstPaintScript(string frontEnd) => $"<script>{FirstPaint(frontEnd)}</script>";

    public static string SpeculationScript => $"""<script type="speculationrules">{Speculation}</script>""";
}
