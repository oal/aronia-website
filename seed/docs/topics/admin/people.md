**People** lists everyone who can sign in to the CMS, with their roles and how they sign in. It is at the panel's foot, for those with the permission `users.manage` or `tokens.manage`.

:::adminShot{shot=people pins="invite roles actions"}
1. **Invite…:** by email, or with a link you share yourself.
2. **Roles:** each person's roles. A role from configuration or an identity provider says so.
3. **A person's name:** opens their page, where you change their roles or their access.
:::

Search by name, email, or id, and filter by state, in the panel.

## Invite someone

1. Choose **Invite…** in the bar and enter their email.
2. Choose how they get the invitation. An email has a link that works for seven days by default. **Get a link to share** shows a link once. It works once, for 24 hours by default, and needs no email.
3. Choose the language of the email and their roles. Giving roles needs `roles.manage`.

:::callout{tone=warning title="Whoever opens a shared link signs in as that person"}
Send it only over a channel you trust.
:::

An invitation stops working once the person has signed in.

## A person's page

The page shows how the person signs in, their roles, and their access. What you can do depends on their state:

- **Set roles…** changes the roles given here. Roles from configuration or an identity provider can only change there. A **limited grant** gives a role for a part of the content: a site, a page and everything under it, some types, some languages, or only the person's own entries.
- **Recovery link…** helps an active person who can't sign in, by email or as a link to share.
- **Send the invitation again…** and **Revoke the invitation…** are for someone who hasn't signed in yet.
- **Disable…** signs the person out everywhere until someone chooses **Enable…**. It also ends their unused links.
- **Delete…** removes the person for good. The history keeps an anonymous ID.

Inviting, recovering, changing roles, enabling, and deleting may ask you to verify your identity first. You then come back to the form as you left it, and nothing is sent until you finish it. What you typed is kept for you only, and signing out forgets it.

## Connected apps

**Connected apps** lists the apps that act for people here, such as MCP hosts and the CLI, and whom each one acts for. **Revoke** stops an app within seconds. The tab needs `tokens.manage`.

Each person manages their own passkeys and connections in **Settings**, from their picture at the panel's foot. For how sign-in, passkeys, and roles work, see [Security](aronia:$security).
