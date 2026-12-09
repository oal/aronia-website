import type { AroniaClient } from "@aronia-cms/client";
import type { Locale, Schema } from "../aronia.gen";

/** Everything the layout needs besides the page, in one round trip: the settings and both menus, in the page's locale. */
export async function loadShell(client: AroniaClient<Schema>, locale: Locale) {
  return client.batch({
    settings: client.q.singleton("siteSettings", { locale }),
    main: client.q.singleton("menu", { key: "main", locale }),
    footer: client.q.singleton("menu", { key: "footer", locale }),
  });
}

export type Shell = Awaited<ReturnType<typeof loadShell>>;
