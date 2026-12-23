# Cookieless analytics for Umbraco

Shorthand.UmbracoAnalytics gives you simple, cookieless web analytics that run inside your Umbraco
site. You get visitors, page views, sessions, bounce rate, time on page, top pages, sources, countries
and devices, all in the backoffice, without a third-party service and without storing anything that can
identify a visitor.

It is modelled on [Plausible's approach](https://plausible.io/data-policy). There are no cookies, nothing
is written to the visitor's browser storage for tracking, and no IP addresses or user agents are stored.
Everything ships in one package: collection, storage, reporting API and backoffice UI.

The package major version follows the Umbraco major it supports:

| Package | Umbraco CMS | .NET |
| ------- | ----------- | ---- |
| 19.x    | 19.x        | 11   |
| 18.x    | 18.1+       | 10   |
| 17.x    | 17.6+ (LTS) | 10   |

Earlier 17 and 18 versions aren't supported. They have a bug where background jobs that use the database
at the same time can stop the site, which Umbraco fixed in 17.6 and 18.1.

## What you get

- An **Analytics dashboard** in the Content section with:
  - a period picker (today, 7 days, 30 days, this month, 12 months or a custom range)
  - summary tiles compared with the previous period
  - visitors today, this week and this month
  - a chart of visitors and page views, with a table view
  - top pages, sources, countries, devices, browsers, operating systems and entry pages
  - status codes, and the pages that were served as an error (404, 500 and so on), which are kept out
    of the top pages
  - a live count of current visitors
- An **Analytics tab** on every document, with the same figures limited to that page.
- An **"Ignore my visits in this browser"** toggle on the dashboard, so editors don't count themselves.
- The UI in English and Swedish.

## How it works

```
Browser                         Umbraco site
───────                         ────────────
tracker script ── POST /_sua/e ──► event endpoint ──► in-memory queue ──► background writer ──► database
(s.js, ~1 kB)                      (checks + hash)                        (sessions, page views)
                                                                                                 │
Backoffice dashboard ◄──── Management API ◄──── query service ◄──────────────────────────────────┘
```

1. **Tracker.** The `<umbraco-analytics-script>` tag helper adds a small script, served by the package
   from `{EndpointBasePath}/s.js`, with a version from the script's content in the URL so browsers can
   cache it for good and still pick up a new script after an upgrade. On page load it sends a *page
   view* event with:
   - the path
   - the Umbraco content key
   - the HTTP status code the page was served with, so 404 and 500 pages are tracked at the requested path
   - the referrer
   - `utm_source` (or `ref`)

   It also measures how long the tab is **visible**. When the visitor hides the tab or leaves the
   page, it sends an *engagement* event with the time spent. It sends nothing for automated browsers
   (`navigator.webdriver`), for pages being prerendered, or when the visitor has turned on "ignore my
   visits".
2. **Event endpoint.** `POST {EndpointBasePath}/e` checks each request. It rejects:
   - requests when analytics is disabled
   - requests from other origins
   - known bots
   - bodies that are too large or invalid
   - more than 60 events a minute from one visitor

   It then calculates the visitor hash, together with the device, browser, operating system, country
   and referrer source. The event goes onto a bounded in-memory queue and the endpoint returns `202`
   immediately. The IP address and user agent are discarded at this point.
3. **Visitor hash.** The hash is calculated like this:

   ```
   hash = first 8 bytes of HMAC-SHA256(daily salt, host | client IP | user agent)
   ```

   The salt is 32 random bytes, created once per day in the configured time zone and stored in the
   database. The cleanup job deletes salts after two days. Once a salt is gone, nobody can recreate the
   hashes made with it or link them to a person, not even with database access.
4. **Background writer.** A hosted service writes queued events in batches:
   - **Page view, no active session** (a visit is active until 30 minutes pass without activity):
     a new session and its first page view are created.
   - **Page view, same path as the session's last page:** treated as a refresh. No page view is added.
   - **Page view, different path:** a page view is added, and the session's page count and exit page
     are updated.
   - **Engagement event:** the time is added to the latest page view for that path.

   Yesterday's hash is checked too, so a visit that crosses midnight stays one session.
5. **Reporting.** A Management API, with its own OpenAPI document `shorthand-umbraco-analytics`,
   calculates figures on demand from the stored sessions and page views. It needs access to the
   Content section.
6. **Cleanup.** An hourly job deletes expired salts, and data older than `RetentionDays` when that is
   set.

### What is stored

| Table | Contents |
|---|---|
| `shorthandAnalyticsSalt` | Today's and yesterday's salt |
| `shorthandAnalyticsSession` | Visitor hash, day, start and last-seen time, duration, entry and exit path, page view count, referrer source (host only), country code, device class, browser family, OS family |
| `shorthandAnalyticsPageview` | Session, visitor hash, day, timestamp, path, content key, status code, engaged time |

Nothing in these tables identifies a person, and nothing is stored in the visitor's browser apart from
the optional opt-out flag.

## Limitations

The privacy-first design means some figures are approximate or missing. That is a deliberate trade-off,
but it's worth knowing what the numbers do and don't mean.

### Counting visitors

- **Unique visitors over more than one day are the sum of daily uniques.** A visitor gets a new hash
  every day, so someone who visits on three days counts three times in a weekly or monthly figure.
  The backoffice labels these figures. For the same reason there is no "new vs. returning visitors".
- **Visitors are identified by IP address and user agent.** Several people behind the same network
  with identical browsers (an office, a school, a mobile carrier's shared IP) count as one visitor.
  Someone who switches networks during the day (Wi-Fi to mobile) counts as two visitors, and their
  visit splits into two sessions.
- **The hash includes the host name.** The same person on two domains served by the site counts as
  two visitors.
- **Visitors without JavaScript aren't counted.** That includes visitors whose ad or privacy blocker
  blocks the script. The neutral endpoint path makes blocking less likely, but not impossible.
- **Bot detection is a simple user-agent check.** Bots that pretend to be ordinary browsers and run
  JavaScript are counted.

### Page views and sessions

- **Refresh detection only compares with the previous page.** Going A → B → A counts three page views.
  Refreshing a page after 30 minutes without activity starts a new session.
- **Single-page apps aren't supported.** The tracker sends one page view per full page load. It doesn't
  follow `history.pushState` navigation.
- **Paths are stored without query strings or fragments.** `/search?q=umbraco` is recorded as
  `/search`.
- **Bounce rate is "sessions with one page view".** A visitor who reads one post for ten minutes and
  leaves still counts as a bounce.

### Time on page

- Time is counted only while the tab is visible, and only when an engagement event arrives. If the
  browser crashes, is killed, or blocks `sendBeacon` and `fetch` during unload, that time is lost.
- Each event is capped at `MaxEngagementPerEvent` (30 minutes by default) to stop runaway timers.
- Page views with no engaged time at all are left out of the average, so the average describes
  visitors who stayed long enough to send an engagement event.

### Sources and countries

- **The source is only the referrer's host name** (or `utm_source`/`ref`). Other UTM parameters, such
  as campaign and medium, aren't recorded. Many sites and apps send no referrer, and those visits show
  as "Direct / none".
- **Countries need a header from your host or CDN** (`CF-IPCountry` from Cloudflare by default). There
  is no GeoIP database, so without such a header there are no countries.

### Reliability and scale

- Events are queued in memory and written every couple of seconds. Events still in the queue when the
  site stops are lost. A batch that fails to write is logged and dropped. When the queue is full
  (10,000 events), the oldest events are dropped.
- The per-visitor rate limit is kept in memory, so with several web servers each one enforces it
  separately. Sessions and salts are in the database and work across servers.
- Reports are calculated live from raw rows, with no pre-aggregation. That's fine for a personal or
  small business site, but large sites with millions of page views will find the dashboard slow.
- Hourly figures are only available for ranges up to 7 days, and a range can be at most about 10 years.

### Platform

- **Only SQL Server gets automatic migrations.** On other databases (for example SQLite) the package
  logs a warning and doesn't create its tables.
- **Days follow the configured `TimeZone`.** The backoffice period picker uses the browser's date, so an
  editor in a different time zone may see "today" shifted by a day around midnight.
- **The Analytics tab is only on documents**, not on media or members.
- **This isn't legal advice.** Not storing personal data or using cookies goes a long way, but whether
  you need consent or a mention in your privacy policy depends on where you and your visitors are.

## Installation

The major version of the package has to match your Umbraco version:

```shell
# Umbraco 19
dotnet add package Shorthand.UmbracoAnalytics --version 19.0.2

# Umbraco 18
dotnet add package Shorthand.UmbracoAnalytics --version 18.0.0

# Umbraco 17
dotnet add package Shorthand.UmbracoAnalytics --version 17.0.0
```

1. A composer registers everything, including the database migrations, which run at startup.
2. Add the tag helper to `_ViewImports.cshtml` and the script tag to your layout:

   ```cshtml
   @addTagHelper *, Shorthand.UmbracoAnalytics
   ```

   ```cshtml
   <umbraco-analytics-script nonce="@Context.GetCspNonce()" />
   ```

   The tag renders nothing in preview mode or when analytics is disabled. The `nonce` attribute is
   optional. The script and endpoint are on your own origin, so a CSP that allows `'self'` needs no
   changes.

To get to the dashboard, open the Content section with no content selected (click "Content" again
while you're in it) and pick the **Analytics** dashboard tab. Or go straight to
`/umbraco/section/content/dashboard/analytics`.

## Configuration

All settings live in the `UmbracoAnalytics` section of `appsettings.json`. The package ships a JSON schema that
Umbraco adds to the site's `appsettings-schema.json` on build, so editors offer completion and validation for them.

| Setting | Default | Description |
|---|---|---|
| `Enabled` | `true` | Turns collection off. The tag helper renders nothing and the endpoint returns 404. |
| `EndpointBasePath` | `/_sua` | Base path for the tracker script (`/s.js`) and the event endpoint (`/e`). A neutral name keeps ad blockers from blocking it. |
| `ClientIpHeaders` | `["CF-Connecting-IP", "X-Forwarded-For"]` | Headers checked, in order, for the client IP. The first value of a comma-separated list is used. The connection's remote address is the last fallback. |
| `CountryHeader` | `CF-IPCountry` | Header with an ISO country code. Set it to an empty string to skip countries. |
| `TimeZone` | `UTC` | IANA time zone for day boundaries: salts, daily figures and report buckets. |
| `SessionTimeout` | `00:30:00` | Inactivity after which a new session starts. |
| `MaxEngagementPerEvent` | `00:30:00` | Cap on the engaged time a single event can add. |
| `RetentionDays` | `null` | When set, sessions and page views older than this many days are deleted. |

```json
"UmbracoAnalytics": {
  "TimeZone": "Europe/Stockholm",
  "RetentionDays": 730
}
```

Only trust the IP headers your hosting actually sets. A visitor who spoofs one only changes their own
hash, so the worst case is a skewed count, not a privacy leak.

## Development

The client is a Vite and Lit project in `src/Shorthand.UmbracoAnalytics/Client`. It builds two things,
neither of which is checked in:

- the backoffice bundle, into `wwwroot/App_Plugins/ShorthandUmbracoAnalytics`
- the tracker script, into `Resources/tracker.js`, which is embedded in the assembly

Build it before you build, test or pack the .NET project. One of the .NET tests checks the embedded
tracker, and packing fails if the client hasn't been built.

```shell
cd src/Shorthand.UmbracoAnalytics/Client
yarn
yarn test
yarn build   # or `yarn watch` to rebuild the backoffice bundle on change
```

`yarn build` type checks the client twice: against the newest supported backoffice, and against the oldest one
(17.6) with `typecheck-umbraco17.mjs`. The second check catches the use of anything that doesn't exist there.

Then build, test and pack the .NET solution:

```shell
dotnet restore Shorthand.UmbracoAnalytics.slnx
dotnet build Shorthand.UmbracoAnalytics.slnx --no-restore
dotnet test Shorthand.UmbracoAnalytics.slnx --no-build
dotnet pack src\Shorthand.UmbracoAnalytics\Shorthand.UmbracoAnalytics.csproj --no-restore
```

### Test sites

`src/Shorthand.UmbracoAnalytics.AppHost` is an Aspire host that starts SQL Server, Azure storage, the client build in
watch mode and a test site. It needs a container runtime such as Docker.

```shell
dotnet run --project src/Shorthand.UmbracoAnalytics.AppHost
```

There is one site per supported Umbraco major, each with its own database and media container. The Umbraco 19 site
starts right away. Start the others from the Aspire dashboard when you need them.

| Resource | Umbraco | Backoffice |
|---|---|---|
| `umbraco-analytics-site-19` | 19 | <https://localhost:44384/umbraco> |
| `umbraco-analytics-site-18` | 18 | <https://umbraco18.dev.localhost:44318/umbraco> |
| `umbraco-analytics-site-17` | 17 | <https://umbraco17.dev.localhost:44317/umbraco> |

Log in with `analytics@example.com` and `password123!`. The sites have separate host names so you can be logged in to all
of them at once. The **Seed analytics data** command on each site fills its database.

### Test data

`tools/Shorthand.UmbracoAnalytics.Seeder` fills a database with generated sessions and page views. Use it
to see how the database and the dashboard cope with realistic volumes. The data has weekday, hourly and
growth patterns, occasional traffic spikes, a long tail of pages, a few 404 and 500 responses and a
plausible mix of sources, countries and devices. Only point it at a development database.

```shell
dotnet run --project tools/Shorthand.UmbracoAnalytics.Seeder -- --connection-string "<connection string>" --days 90 --pageviews 40000 --time-zone Europe/Stockholm
```

| Option | Default | Description |
|---|---|---|
| `--connection-string` | `ConnectionStrings:umbracoDbDSN` | The SQL Server database to seed. Without it the Umbraco connection string from user secrets or the environment is used. |
| `--days` | `90` | Number of days to generate, ending today. Today only gets the part of the day that has passed. |
| `--pageviews` | `30000` | Total number of page views over all days. |
| `--time-zone` | `UTC` | Should match the site's `UmbracoAnalytics:TimeZone`, since it decides which day each row belongs to. |
| `--seed` | random | Makes the generated data repeatable. |
| `--clear` | `false` | Pass `--clear true` to delete all existing sessions and page views first. |
| `--umbraco-content` | `true` | Uses the published documents in the database as pages, so the Analytics tab on documents shows data too. Paths follow Umbraco's default routing below the first root. A site with fewer than 20 documents also gets the pages of a made-up blog, so the overview looks realistic. With `--umbraco-content false` only the made-up blog is used. |

The seeder applies the analytics migrations itself, so it also works on an empty database. On LocalDB it
seeds 40,000 page views in about five seconds, so millions of rows are feasible too.

To add a migration:

```shell
$env:UmbracoMajorVersion = 17
dotnet restore src/Shorthand.UmbracoAnalytics
dotnet ef migrations add <Name> --project src/Shorthand.UmbracoAnalytics --context AnalyticsDbContext --output-dir Data/Migrations/SqlServer
Remove-Item Env:UmbracoMajorVersion
```

Always generate migrations with the oldest supported Umbraco major. All variants share the same migrations, and
the files a newer EF Core version generates don't compile with an older one.

The backoffice uses a small hand-written API client in `Client/src/api`. A client generated with
hey-api from `/umbraco/openapi/shorthand-umbraco-analytics.json` (Umbraco 18 and later) could replace it once the API grows.

The build is set up for one package variant per Umbraco major through the `UmbracoMajorVersion`
MSBuild property, which can be 17, 18 or 19 (the default). Pass it to restore, build, test and pack, for example
`-p:UmbracoMajorVersion=17`. The minimum Umbraco versions are in `Directory.Packages.props`. The backoffice
client is the same for all variants.

## Releasing

Maintain the `Version` value for each Umbraco major in `Directory.Build.props`, and update the install commands in
`README.md` and `umbraco-marketplace-readme.md` to match. Each major is released with its
own tag. After the release commit reaches `main`,
create and push the matching version tag, for example `19.0.0`. The tag must match the configured
version and point to a commit on `main`. CI runs the tests, builds the client, packs and publishes the
package, then creates the GitHub release. Protect release tags and configure NuGet trusted publishing
for the tag-triggered workflow. Package versions cannot be reused.
