**People** lists everyone who can sign in to the site, with their roles and how they sign in.

:::adminShot{shot=people pins="invite roles actions"}
1. **Invite:** by email (works for 7 days by default), or by copying a single-use invitation link handed to you (shown once, works once, valid for 24 hours by default); the link is also the way when email can't go out. An invitation stops working once the person has signed in.
2. **Roles:** each user's roles, with configuration and identity-provider grants marked as such; what each role can do is shown in the Roles dialog.
3. **Actions:** change roles, resend or revoke a pending invitation, generate a recovery link by email or as a link, or disable, enable, or remove the account. Which actions are available depends on the user's state (recovery, for example, only for active users). Disabling an account also ends its unused links.
:::

Inviting, recovering, changing roles, enabling, and deleting may ask you to verify your identity first. You then come back to the form as you left it, and nothing is sent until you finish it. What you typed is kept for you only, and signing out forgets it.

Each user manages their own passkeys in **Settings**. For how sign-in, passkeys, and roles work, see [Security](aronia:$security).
