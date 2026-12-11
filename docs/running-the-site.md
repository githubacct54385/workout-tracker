# Running the site

Everyday jobs for whoever runs a copy of the site: password resets, the admin account and invite codes. Setting up the production site itself is in [production-setup.md](production-setup.md). The examples use the staging app, `workout-tracker-staging`; for production, use its app name instead.

## Reset a forgotten password

**By email.** The "Forgot your password?" link appears on the log-in page once a mail server is set up. Any provider with SMTP works. Set these environment variables; on Fly.io use `fly secrets set`, never a committed file:

| Variable | Value |
| --- | --- |
| `Email__Host` | The provider's SMTP server |
| `Email__Port` | `587` (default) or `465` |
| `Email__Username` | SMTP user name |
| `Email__Password` | SMTP password or API key |
| `Email__From` | The sender address the provider allows |
| `Email__PublicUrl` | The site's address, for example `https://workout-tracker-staging.fly.dev/` |

The link works once, for one hour.

**On the server**, without email:

Whoever runs the server can set a new password for an account. The command asks for it twice and doesn't show what you type. It also lifts a lockout and signs out every device.

On the Fly.io staging site, open the site first so the machine is running, then:

```bash
fly ssh console --app workout-tracker-staging --user app --pty -C "dotnet /app/WorkoutTracker.Api.dll reset-password you@example.com"
```

Anywhere else, run `dotnet WorkoutTracker.Api.dll reset-password you@example.com` with the same `ConnectionStrings__Default` the app uses.

## The admin account and reset links

When a friend forgets their password and no mail server is set up, an admin creates a one-time reset link on the **Admin** page and sends it to them. The admin is a separate account, not your workout account, and signing in to it needs a code from an authenticator app.

Create it on the server (on the Fly.io staging site, open the site first so the machine is running):

```bash
fly ssh console --app workout-tracker-staging --user app --pty -C "dotnet /app/WorkoutTracker.Api.dll create-admin admin@example.com"
```

It asks for a password, shows a key to add to your authenticator app, checks one code and then shows recovery codes. Save the password and recovery codes somewhere safe, such as Apple Passwords. Run the same command again if you lose the password or the phone.

To use it, log in with the admin email, enter a code, and the Admin page opens. A reset link works once and expires after 24 hours.

## Inviting a friend

While sign-ups are closed (`Registration__Open = "false"`, as on staging), a friend needs an invite code. Create one on the **Admin** page and send it to them; they type it on the **Sign up** page. A code works once and expires after 7 days. It is shown only when you create it, so if it gets lost, delete it and create another.
