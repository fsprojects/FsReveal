# FsReveal [![Build status](https://ci.appveyor.com/api/projects/status/rpwg3epbvv5fwq1p/branch/master)](https://ci.appveyor.com/project/fsprojects/fsreveal/branch/master)

FsReveal parses Markdown or F# script files and generates [reveal.js](https://github.com/hakimel/reveal.js/) presentations.

Inspired by:

- [Reveal.js](https://revealjs.com/) by Hakim El Hattab
- [F# Formatting](https://github.com/fsprojects/FSharp.Formatting) by Tomas Petricek

It uses F# Formatting for Markdown/F# literate parsing and produces a self-contained HTML slide deck (reveal.js 5, CDN by default).

## Requirements

- .NET 10 SDK (see `global.json`)

## Quick start (source-first)

Generate a presentation:

```bash
dotnet run --project src/FsReveal.Cli/FsReveal.Cli.fsproj -c Release -- docs/slides/simple-slides.md output 8083
# open http://localhost:8083
```

Arguments:

```text
[input.md|.fsx] [outputDir] [port]
```

Defaults: `docs/slides/simple-slides.md`, `output`, `8083`.

The CLI starts a small web server (Giraffe), serves the generated `index.html`, watches the input file, and reloads the browser via WebSocket when the markdown changes.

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

- The default template uses reveal.js 5 from a CDN. For offline use, place a reveal.js distribution in a local `reveal.js` folder (or set `FsRevealHelper.RevealJsFolder`) and adjust the template as needed.
- NuGet packaging is optional/follow-up; the recommended workflow in this repo is source-first.
