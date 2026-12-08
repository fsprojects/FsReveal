# FsReveal [![Build status](https://ci.appveyor.com/api/projects/status/rpwg3epbvv5fwq1p/branch/master)](https://ci.appveyor.com/project/fsprojects/fsreveal/branch/master)

FsReveal parses Markdown or F# script files and generates [reveal.js](https://github.com/hakimel/reveal.js/) presentations.

Inspired by:

- [Reveal.js](https://revealjs.com/) by Hakim El Hattab
- [F# Formatting](https://github.com/fsprojects/FSharp.Formatting) by Tomas Petricek

It uses F# Formatting for Markdown/F# literate parsing and produces a self-contained HTML slide deck (reveal.js 5, CDN by default).

## Requirements

- .NET 10 SDK (see `global.json`)

## Quick start (source-first)

Run the canonical self-presentation (this repo's own slides, F# script evaluation + tooltips):

```bash
dotnet run --project src/FsReveal.Cli/FsReveal.Cli.fsproj -c Release -- src/presentations/FsReveal.fsx output 8083
# open http://localhost:8083
```

Quick smoke example (simple Markdown slides):

```bash
dotnet run --project src/FsReveal.Cli/FsReveal.Cli.fsproj -c Release -- docs/slides/simple-slides.md output 8083
```

Arguments:

```text
[input.md|.fsx] [outputDir] [port]
```

Defaults: `docs/slides/simple-slides.md`, `output`, `8083`.

The CLI generates the deck, starts a small web server (Giraffe), serves `index.html`, watches the input file, and reloads the browser via WebSocket when the input changes.

## Library usage

The core API is in `src/FsReveal/FsReveal.fsproj`:

```fsharp
open FsReveal

FsReveal.GenerateFromFile("slides.md", "output")
```

You can also control template/style/reveal.js locations via `FsRevealHelper` (`TemplateFile`, `StyleFile`, `RevealJsFolder`).

## Slides format

- `***` separates horizontal slides
- `---` separates vertical slides
- A leading list block can define presentation/slide properties (`- title : ...`, `- theme : ...`, etc.)
- Speaker notes use lines starting with `' `

See the examples in `docs/slides/`.

## Build & test

```bash
dotnet build FsReveal.sln -c Release
dotnet test src/FsReveal.Tests/FsReveal.Tests.fsproj -c Release
```

## Notes

- The default template (`src/FsReveal/template.html`) uses local reveal.js 5 assets (`dist/` + `plugin/`). If `src/FsReveal/reveal.js/` is missing, FsReveal downloads the pinned reveal.js release (v5.2.1) on demand and caches it there (gitignored). A CDN-based template is also available as `src/FsReveal/template.cdn.html`.
- For fully offline use, run once with internet (to cache reveal.js) or place a reveal.js distribution in `src/FsReveal/reveal.js/` (or set `FsRevealHelper.RevealJsFolder`).
- NuGet packaging is optional/follow-up; the recommended workflow in this repo is source-first.
