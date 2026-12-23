# Cookieless analytics for Umbraco

Simple web analytics that run inside your Umbraco site and show up in the backoffice. There is no
third-party service, no cookies, and no IP addresses or user agents are stored.

## What you get

- An **Analytics dashboard** in the Content section with visitors, page views, visits, bounce rate, visit
  duration and time on page, compared with the previous period.
- Top pages, sources, countries, devices, browsers, operating systems and entry pages.
- Status codes and error pages, so you can find the 404s your visitors run into.
- A live count of current visitors.
- An **Analytics tab** on every document, with the same figures for that page.
- A toggle that lets editors leave out their own visits.
- The UI in English and Swedish.

## Getting started

Install the package. Its major version has to match your Umbraco version:

```shell
# Umbraco 19
dotnet add package Shorthand.UmbracoAnalytics --version 19.0.2

# Umbraco 18
dotnet add package Shorthand.UmbracoAnalytics --version 18.0.0

# Umbraco 17
dotnet add package Shorthand.UmbracoAnalytics --version 17.0.0
```

Add the tag helper to `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, Shorthand.UmbracoAnalytics
```

Then add the script to your layout:

```cshtml
<umbraco-analytics-script />
```

The database tables are created at startup. Open the Content section and pick the **Analytics** tab to see
the figures.

## Configuration

The defaults work for most sites. Settings go in the `UmbracoAnalytics` section of `appsettings.json`:

```json
"UmbracoAnalytics": {
  "TimeZone": "Europe/Stockholm",
  "RetentionDays": 730
}
```

| Setting | Default | Description |
|---|---|---|
| `TimeZone` | `UTC` | IANA time zone that decides when a day starts. |
| `RetentionDays` | `null` | When set, data older than this many days is deleted. |
| `ClientIpHeaders` | `["CF-Connecting-IP", "X-Forwarded-For"]` | Headers checked, in order, for the visitor's IP address. |
| `CountryHeader` | `CF-IPCountry` | Header with the visitor's country code. |

## Good to know

- **Requires SQL Server and Umbraco 17.6, 18.1 or 19.0, or later.** The tables aren't created on other databases, such as SQLite.
- **Visitors are counted per day.** The identifier changes daily to protect privacy, so someone who visits on
  three days counts as three visitors in a weekly or monthly figure.
- **Countries need a header from your host or CDN**, such as `CF-IPCountry` from Cloudflare.
- **Best suited to small and medium-sized sites.** Reports are calculated live, so the dashboard gets slow with
  millions of page views.
- **Single-page apps aren't supported.** Only full page loads are tracked.

The [full documentation](https://github.com/karl-sjogren/Shorthand.UmbracoAnalytics#readme) covers all settings,
what is stored, how visitors are counted and all the limitations.
