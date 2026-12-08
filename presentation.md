- title : FsReveal
- description : Generate reveal.js slides from Markdown or F# scripts
- author : FsReveal contributors
- theme : night
- transition : default

***

### FsReveal

Generate [reveal.js](https://revealjs.com/) presentations from **Markdown** or **F# script** files.

- Markdown parsing and formatting via [FSharp.Formatting](https://github.com/fsprojects/FSharp.Formatting)
- Syntax highlighting and (for `.fsx`) F# evaluation/tooltips
- Source-first workflow on .NET 10

' Welcome slide. Use the arrow keys to navigate.

***

### What you need

- .NET 10 SDK (see `global.json`)

Build and test:

    [lang=bash]
    dotnet build FsReveal.sln -c Release
    dotnet test src/FsReveal.Tests/FsReveal.Tests.fsproj -c Release

***

### Run a presentation

Use the CLI to generate slides, serve them, and auto-reload on changes:

    [lang=bash]
    dotnet run --project src/FsReveal.Cli/FsReveal.Cli.fsproj -c Release -- presentation.md output 8083
    # open http://localhost:8083

Arguments:

    [input.md|.fsx] [outputDir] [port]

Defaults: `presentation.md`, `output`, `8083`

---

### Canonical self-presentation

The repo's own FsReveal presentation is an F# script (exercises evaluation/tooltips):

    [lang=bash]
    dotnet run --project src/FsReveal.Cli/FsReveal.Cli.fsproj -c Release -- src/presentations/FsReveal.fsx output 8083

***

### Write slides

Separate slides with markers:

- `***` = horizontal slide
- `---` = vertical slide

Example:

    [lang=markdown]
    ***

    ### First slide

    - point A
    - point B

    ---

    ### Vertical slide

    More details

***

### Speaker notes

Prefix speaker notes with `' `:

    [lang=markdown]
    ***

    ### Slide title

    Visible content

    ' This note is for the presenter.

Press `s` in reveal.js to open speaker view.

***

### Slide properties

A leading list block can define presentation/slide properties:

    [lang=markdown]
    - title : My presentation
    - theme : sky

    ***

    # First slide

Common properties include `title`, `theme`, `transition`, and reveal.js options.

***

### F# script slides (.fsx)

`.fsx` slides can evaluate F# snippets and show tooltips/output.

    let answer = 42
    let double x = x * 2
    double answer

(When using `.fsx` input, FsReveal evaluates snippets with FSharp.Formatting.)

***

### Library usage

Generate from code:

    [lang=fsharp]
    open FsReveal

    FsReveal.GenerateFromFile("presentation.md", "output")

You can customize assets via `FsRevealHelper` (`TemplateFile`, `StyleFile`, `RevealJsFolder`).

***

### Notes

- Default template uses local reveal.js 5 assets.
- If reveal.js is missing, FsReveal downloads/caches pinned v5.2.1 on demand.
- A CDN template is available: `src/FsReveal/template.cdn.html`.
- Sample slides: `docs/slides/`

***

### Start editing

Edit `presentation.md`, save, and FsReveal reloads the browser.

**Have fun building slides!**
