# Contributing to klyroo-table

Thanks for helping build Klyroo. This guide takes you from a fresh clone to a merged pull request: what kind of help is most useful, how to get a working build, where the code lives, and what a reviewer looks for. Klyroo is a family of independent repositories, each with its own issues, tests, versions and releases, so a change usually belongs to exactly one of them. This one is **Klyroo.Table**, the data lists.

## Ways to contribute

You do not need to write C# to make a difference here, and none of these needs permission first:

| Contribution | Where to start | Good to know |
| :--- | :--- | :--- |
| Fix a small, well-scoped problem | Issues labelled [good first issue](https://github.com/Klyroo/klyroo-table/issues?q=is%3Aopen+label%3A%22good+first+issue%22) | Each one names the files involved and how to check the result. Comment on it to say you are taking it. |
| Review a translation | `src/Klyroo.Table.Core/Localization/Locales` | Only `en`, `fr` and `de` are listed in `KlyToolsLocales.ReviewedCodes`. A native speaker's review of one file, and adding its code to that list, is a complete pull request. |
| Improve the docs | `README.md` and `docs/` | Every page of [table.klyroo.xyz](https://table.klyroo.xyz/) links to its source with "Edit this page". A clearer sentence, a missing step or a fixed example all count. |
| Add a test | `tests/Klyroo.Table.Tests` (bUnit), `tests/Klyroo.Table.Maui.Tests` and `tests/js` | A test that pins down a behavior the docs promise but no test checks is always welcome. |
| Bring the native MAUI views closer to Blazor | `src/Klyroo.Table.Maui` | The native controls mirror the Blazor components; a missing parameter or a different behavior is a good issue to open, then fix. |
| Help someone else | [Discord](https://klyroo.xyz/discord/), [Discussions](https://github.com/Klyroo/klyroo-table/discussions) and open issues | Reproducing a reported bug, or answering a question you know the answer to, saves a maintainer time. |

For anything larger than a bug fix (a new component, a new parameter, a change of behavior), open an issue or a discussion first so the design is agreed before you write code. That conversation avoids a pull request that cannot be merged as written.

## Your first pull request

1. **Clone the repository next to its siblings.** Projects reference other Klyroo repositories by relative path (`../klyroo-query`, `../klyroo-ui`), and CI checks out every sibling the same way, so the simplest setup is the whole family in one folder:

   ```bash
   mkdir klyroo && cd klyroo
   for r in ui query db table form dashboard display spreadsheet guides agent hotkey stack; do
     git clone https://github.com/klyroo/klyroo-$r.git
   done
   cd klyroo-table
   ```

   Fork `klyroo-table` on GitHub first if you do not have write access, and clone your fork in its place.

2. **Install the .NET 11 SDK.** `global.json` pins 11.0.100 and rolls forward to a newer major. Install it from [dot.net](https://dot.net). Node.js 22 or later is only needed for the JavaScript tests.

3. **Build and run the tests** to confirm your setup before you change anything:

   ```bash
   dotnet build Klyroo.Table.slnx -c Release
   dotnet test Klyroo.Table.slnx -c Release --no-build
   ```

4. **Branch, change, test.** Name the branch after the change (`fix/filter-tag-focus`, `docs/cursor-paging-example`), make the change with a test, and run the tests again.

5. **Format and open the pull request.** Run `dotnet format Klyroo.Table.slnx --include src/ tests/` on the files you touched, push, and open a pull request against `main`. The template lists what the reviewer will check.

## How the code is organised

```mermaid
flowchart LR
    QC["Klyroo.Query.Core<br/>(klyroo-query)"] --> TC["Klyroo.Table.Core<br/>controller, tree, CSV, messages"]
    Q["Klyroo.Query<br/>(klyroo-query)"] --> T["Klyroo.Table<br/>Blazor components"]
    UI["Klyroo.UI<br/>(klyroo-ui)"] --> T
    TC --> T
    TC --> TM["Klyroo.Table.Maui<br/>native MAUI views"]
    UIM["Klyroo.UI.Maui<br/>(klyroo-ui)"] --> TM
```

`Klyroo.Table.Core` has no UI dependency and is checked by the NativeAOT and trimming analyzers in CI, so code there must not use reflection that the trimmer cannot see. `Klyroo.Table` holds the Blazor components and depends on Klyroo.UI for the controls and on Klyroo.Query for the request and filter model.

| Path | What lives there |
| :--- | :--- |
| `src/Klyroo.Table.Core/DataListTree.cs`, `DataListCsv.cs` | The UI-free tree model and the CSV writer (formula-injection protection, culture-aware delimiter). |
| `src/Klyroo.Table.Core/Localization` | `KlyToolsMessages` (every user-visible text, split by feature) and one message table per locale in `Locales/`. |
| `src/Klyroo.Table/Components/DataList/KlyDataList.razor` | The root component: it owns the state, loads rows and shares a `DataListContext` with the parts. |
| `src/Klyroo.Table/Components/DataList/DataListContext*.cs` | The state shared with every part, split by concern (filters, selection, columns, export). |
| `src/Klyroo.Table/Components/DataList/KlyDataList*.razor` | The parts you compose: table, grid, search, filter editor and tags, pagination, sort menu, selection bar, export. |
| `src/Klyroo.Table.Core/DataList` | The UI-free side of a list: `DataListController` (the state, the request built from it and the call to the query executor), `IDataListQueryExecutor`, date ranges and selection. |
| `src/Klyroo.Table/Theming/Themes.DataList.cs` | The Tailwind classes of every slot, which `KlyrooTableOptions` lets an app override. |
| `src/Klyroo.Table/wwwroot` | The browser module (see below), the storage and download helpers, and the stylesheets. |
| `build/build-css.sh` | Regenerates `klyroo-table.css` from the sources with the Tailwind CLI (see [The stylesheet](#the-stylesheet)). |
| `src/Klyroo.Table.Maui` | The native .NET MAUI views over `Klyroo.Table.Core` and `Klyroo.UI.Maui`. It needs the MAUI workload and is not in `Klyroo.Table.slnx`. |
| `tests/Klyroo.Table.Tests` | bUnit tests of the components and xUnit tests of the core. |
| `tests/Klyroo.Table.Maui.Tests` | Tests of the native MAUI views on the plain .NET target, without a device. |
| `tests/js` | `node --test` tests of the browser module. |
| `examples/HeadlessTableExample` | A console app that uses `Klyroo.Table.Core` alone. |
| `docs/` | The pages of [table.klyroo.xyz](https://table.klyroo.xyz/). `docs/api-reference.md` is generated: do not edit it by hand. |

[Concepts](docs/concepts.md) explains how a click becomes new rows, and is the best page to read before a change to the state or the loading.

## Build, test, format

```bash
dotnet build Klyroo.Table.slnx -c Release
dotnet test Klyroo.Table.slnx -c Release --no-build
dotnet format Klyroo.Table.slnx --include src/ tests/   # fix formatting of the files you touched
node --test tests/js/*.test.mjs                          # only after a change to wwwroot
```

The build treats warnings as errors and nullable reference types are enabled everywhere: fix a warning instead of suppressing it, and justify any `#pragma` or `[SuppressMessage]` in the code.

## The browser module

`src/Klyroo.Table/wwwroot/Klyroo.Table.lib.module.js` has no source in any repository: it is minified output whose original was lost, and it is now **maintained by hand**. Edit the file itself, keep the new code readable, keep the `export` list at the end, and run `node --test tests/js/*.test.mjs` (Node 22 or later, no dependencies) after a change. The other modules in `wwwroot` (`klyroo-table-storage.js`, `klyroo-table-download.js`) are plain readable source.

## The stylesheet

`src/Klyroo.Table/wwwroot/klyroo-table.css` is generated: the Tailwind CSS v4 theme variables and the utility classes that the sources of `src/Klyroo.Table` use, so an app needs no Tailwind build of its own. Do not edit it by hand. When your change adds or removes a utility class, run `build/build-css.sh` and commit the stylesheet with the change. The script compiles with the Tailwind CLI 4.3.5 that the Klyroo.UI build caches under `~/.klyroo/tailwind/` (building the documentation site fetches it), and its header explains how to point it at another binary. `klyroo-table.theme.css` is a different file, generated by `build/Klyroo.UI.ClassExtractor` of klyroo-ui for apps that compile Tailwind themselves.

## Documentation site

`README.md` and the pages of `docs/` are published as a site at https://table.klyroo.xyz/ by `.github/workflows/docs.yml`, on every push to `main` that touches them. The site reads the files as they are (the title of a page is its first heading), so edit the Markdown. What the Markdown cannot say is in `docs/site.yml`: the title and tagline of the home page, the install command, the NuGet packages linked from the header, the order and grouping of the pages and the accent color. The site itself is built from the klyroo-stack repository (`docs-site/`, whose README lists every setting).

A few rules keep the README and the site in agreement:

- The site does not render raw HTML, so write plain Markdown.
- The home page reads the `Features` list, the `Packages` table and the `Klyroo ecosystem` table of the README: keep their headings and their shape.
- A line made only of linked images (the badges, the screenshot, the contributors) is shown on GitHub and left out of the site, which has its own header and demonstration.
- Images use absolute `https://` addresses, and an image stored in the repository is linked through `https://raw.githubusercontent.com/...`: the site does not serve files from the repository.

Preview it from the folder that holds this repository, `klyroo-stack` and `klyroo-ui`:

```bash
dotnet run -c Release --project klyroo-stack/docs-site/Klyroo.Docs.Site -- --repo klyroo-table   # http://localhost:5000/
```

The build of the site stops on a link, an anchor or a file that leads nowhere, so a link to another page of `docs/` or to a file of the repository has to be right.

## Workflow

1. **Discuss first** for anything larger than a bug fix: open an issue (or comment on an existing one) so the design is agreed before you write code.
2. **Fork and branch** from `main`. Name the branch after the change: `feat/<short-topic>`, `fix/<short-topic>`, `docs/<short-topic>`, `refactor/...`, `test/...`, `ci/...` or `chore/...`.
3. **Commit** with [Conventional Commits](https://www.conventionalcommits.org/):

   ```text
   <type>(<optional scope>): <summary in the imperative, lower case, no period>

   <body: what and why, wrapped at 100 columns>

   BREAKING CHANGE: <what breaks and how to migrate>   # only when it applies
   ```

   Types: `feat`, `fix`, `docs`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`. A `!` after the type (`feat!:`) or a `BREAKING CHANGE:` footer marks a breaking change.
4. **Open a pull request** against `main` and fill in the template. A draft pull request is a good way to ask for early feedback on a direction.

## What a pull request needs

- **One concern per pull request.** Unrelated refactors or reformatting go in their own pull request.
- **Tests.** A bug fix comes with a test that fails without it; a feature comes with tests of its public behavior. Never delete or disable a test to make a build pass: fix the cause, or explain in the pull request why the test was wrong.
- **Public API.** Every public type and member has XML documentation. A change to a public API is called out in the pull request; a breaking one needs a `BREAKING CHANGE:` footer and an entry in `CHANGELOG.md`.
- **Documentation.** Update `README.md` and `docs/` when behavior or usage changes. Examples must compile against the real API: never document an API that does not exist.
- **Changelog.** Add a line under `## [Unreleased]` in `CHANGELOG.md` for any user-visible change.
- **CI is green**: restore, build, tests, NativeAOT/trimming analyzers where they apply, formatting (`dotnet format`), and packaging.

## Review

A maintainer reviews every pull request. Expect questions about the public API, render modes (Static SSR, Interactive Server, WebAssembly, MAUI Blazor Hybrid), accessibility and NativeAOT compatibility: they are the places where a change that works in one app can break another. At least one maintainer approval and a green CI are required; the pull request is squash-merged, so its title must be a valid Conventional Commit. If a review asks for changes, push new commits to the same branch rather than force-pushing, so the reviewer can see what changed since their last pass.

## Versioning and releases

Klyroo.Table follows [Semantic Versioning](https://semver.org/). While the version is `0.x`, minor versions may contain breaking changes, always listed in the changelog. [Versioning and migration](https://github.com/Klyroo/klyroo-stack/blob/main/docs/versioning.md) has the full policy: what the promise covers and how an API is removed. Packing compares the public API with the last release (`Directory.Build.targets`) and fails on a break: after a release, set `PackageValidationBaselineVersion` to it. The version lives in `build/Version.props` (`VersionPrefix` / `VersionSuffix`) and is the same in the twelve Klyroo repositories, which release together. Maintainers release by bumping it in each of them, moving the `Unreleased` changelog entries under the new version, and running `build/tag-release.sh` from klyroo-stack: it checks that every repository is clean, on an up-to-date `main`, at that version and with a changelog section for it, then `--tag` creates the `v<version>` tags without pushing them. Pushing the tags starts the release workflows. Each one waits for the same tag in the sibling repositories and builds them at that tag, checks that the tag matches the version, builds, tests, packs, and waits for approval before publishing to NuGet and creating the GitHub Release.

## Issues

- **Bug**: use the bug template, with the package version, the render mode or platform, and a minimal reproduction.
- **Feature**: use the feature template and describe the problem before the solution.
- **Security**: never in a public issue; follow [SECURITY.md](./SECURITY.md).
- **Question**: ask on [Discord](https://klyroo.xyz/discord/) for a quick answer, or in [GitHub Discussions](https://github.com/Klyroo/klyroo-table/discussions) when the answer should stay findable.

## Recognition

Once your first pull request is merged, your name appears in the [contributor graph](https://github.com/Klyroo/klyroo-table/graphs/contributors) of the repository, and in the contributors image of the README the next time contrib.rocks refreshes it.

By contributing you agree that your contribution is licensed under the [MIT License](./LICENSE) and that you follow the [Code of Conduct](./CODE_OF_CONDUCT.md).
