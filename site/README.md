# site

The documentation website, served by GitHub Pages at <https://jakemurraydev.github.io/Iodine.Validation/>.

`Iodine.Validation.Site` is a standalone Blazor WebAssembly app. Its chrome and demos are
[Iodine.Headless.Blazor](https://jakemurraydev.github.io/Iodine.Headless.Blazor/) components (tabs, accordion, dialog,
switch, collapsible, form and field), styled with the family stylesheet shared with Headless's site. The playground validates
with a generated Iodine validator, compiled to WebAssembly.

## Content

- `content/guides/*.md`: the guides. The side navigation is `Iodine.Validation.Site/Content/Navigation.cs`.
- `docs/adr/*.md`, `docs/diagnostics/*.md`, `docs/CONTEXT.md`, `docs/DEFERRED.md` and `docs/benchmarks.md` are published as they
  are. The build copies all of them under `wwwroot/content/` (ignored by git); the app fetches them and renders them with
  Markdig. A link to another Markdown file becomes a site route; a link to any other repository file goes to GitHub.
- In a guide, a link that starts with `/` is a site route (`/guides/rules`, `/adr/0001-rules-are-a-compile-time-spec`,
  `/diagnostics/IODINE0001`, `/playground`).

## Run and publish

```bash
dotnet run --project site/Iodine.Validation.Site
```

```bash
dotnet publish site/Iodine.Validation.Site -c Release -o artifacts/site -p:SiteBasePath=/Iodine.Validation/
```

The publish writes `artifacts/site/wwwroot` with the base path in `index.html`, a copy of it as `404.html` (GitHub Pages
serves it for a deep link, and the app's router shows the page), and `.nojekyll`. `.github/workflows/pages.yml` runs the
same publish on a change to `master` and deploys it.
