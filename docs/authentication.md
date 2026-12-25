# Authentication

How a person signs in and how the API keeps the session. For anyone who protects an endpoint, changes a session, or manages Beta testers.

The rules come from [accounts and access](https://github.com/fradelli/playbook/blob/main/projects/suna/business-rules/accounts-and-access.md). Google sign-in arrives in SU-E04-T04.

## Operations

| Operation | Needs | Limit for each address |
| --- | --- | --- |
| `POST /auth/magic-link/request` | An email | 5 in 15 minutes |
| `POST /auth/magic-link/consume` | The token of the link | 10 in 15 minutes |
| `POST /auth/refresh` | The refresh cookie | 30 in 15 minutes |
| `GET /auth/me` | The access token | The default limit |
| `POST /auth/sign-out` | The access token | The default limit |
| `POST /auth/sign-out-all` | The access token | The default limit |

## Protect an endpoint

Add `[Authorize]` to the action and read `HttpContext.GetCurrentSession()`. The check reads the session from the database on every request, so a session that ends stops at once.

## Parameters

| Item | Value |
| --- | --- |
| Magic link | One use, 15 minutes. A new link cancels the previous one |
| Session | Ends after 14 days without a renewal, or 30 days after the sign-in |
| Access token | JWT signed with HS256, 15 minutes, kept by the web app in memory. It holds the account ID and the session ID |
| Refresh token | 256 random bits. Each renewal replaces it |
| Refresh cookie | `suna_refresh_token`, `HttpOnly`, path `/auth/refresh`, `Secure` outside development, and `SameSite=Lax` |

The database keeps only the SHA-256 hash of the refresh tokens and of the magic link tokens.

`Auth__CrossSiteCookie=true` changes the cookie to `SameSite=None`. Use it only when the web app and the API have different sites, such as `vercel.app` and `onrender.com`. Some browsers block such a cookie, and then the session ends when the page reloads.

## Renewal

- The API replaces the refresh token and keeps the link between the old and the new one.
- For 30 seconds, the old token returns the token in use. Two open tabs renew at the same time and stay signed in, and a browser that lost the answer can ask again.
- After 30 seconds, the old token is a sign of theft. The API ends the session, and the person signs in again.
- Each new token is derived from the previous one and from the secret of the API. That is how two renewals receive one token while the database keeps only hashes. Two different tokens would split the session in two, and the theft check would not see the second half.

## Magic link request

The answer is `202` with `{"status":"accepted"}` for every well-formed email. The API answers before it looks for the invitation, so the time of the answer reveals nothing either.

A background worker then checks the invitation, creates the link, and sends the email. A failure appears only in the logs, by its type. The requests wait in memory: a clean stop sends them first, and a crash loses them.

## Errors

| Code | Status | Meaning |
| --- | --- | --- |
| `invalid_magic_link_token` | 401 | The link does not exist, or its email has no invitation |
| `magic_link_already_used` | 409 | The link has signed in |
| `magic_link_superseded` | 409 | A newer link or a revoked invitation cancelled it |
| `magic_link_expired` | 410 | The link is older than 15 minutes |
| `invalid_access_token` | 401 | The access token is missing, wrong, or expired |
| `auth_session_inactive` | 401 | The session of the access token ended |
| `invalid_refresh_token` | 401 | The refresh token is missing or unknown |
| `refresh_token_expired` | 401 | The session reached its time limit |
| `refresh_token_revoked` | 401 | The session ended before its time limit |
| `refresh_token_reused` | 401 | A token replaced more than 30 seconds ago came back, and the session ended |
| `account_auth_forbidden` | 403 | The account is blocked or disabled |

## Beta testers

During the closed Beta, only an invited email signs in. This command manages the invitations in the database of `Database__ConnectionString`, so confirm the environment first:

```shell
dotnet run --project src/Suna.Api -- beta-testers invite
```

| Action | Result |
| --- | --- |
| `invite` | The email can sign in. It also gives access back after a revocation |
| `revoke` | Ends the invitation, the unused links, and the sessions |
| `locate` | Shows how many rows each table has about the email |
| `delete-data` | Deletes the invitation, the links, the account, and the sessions for good, after a confirmation |

The command asks for the email and never prints it. Do not put a tester email in an argument, a ticket, or a pull request.

A new table with personal data must join `locate` and `delete-data`. A foreign key to `accounts` with cascade already deletes it.

## Differences from the NestJS API

| Topic | NestJS | Here |
| --- | --- | --- |
| Failed email delivery | 503, only for an invited email | The usual answer, and an error in the logs |
| Two renewals at the same time | The session ends | Both receive the same token |
| IP address and browser of a session | Stored | Not stored, because no rule needs them |
| Sign-out with an ended session | 204 | 401 with `auth_session_inactive` |
| Link of a revoked invitation | `magic_link_superseded` | `invalid_magic_link_token` |
| Cookie name | `sandicts_refresh_token` | `suna_refresh_token` |
| Email text | English | Brazilian Portuguese (SU-BR-072) |
| Email provider | Resend API or SMTP | SMTP only |
