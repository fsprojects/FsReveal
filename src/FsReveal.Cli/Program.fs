open System
open System.IO
open System.Net.WebSockets
open System.Text
open System.Threading
open System.Threading.Tasks
open FsReveal
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.FileProviders
open Microsoft.AspNetCore.Hosting
open Giraffe

let clients = Collections.Generic.List<WebSocket>()
let clientsLock = obj()

let addClient ws = lock clientsLock (fun () -> clients.Add(ws))
let removeClient ws = lock clientsLock (fun () -> clients.Remove(ws) |> ignore)

let broadcast (msg: string) =
    task {
        let bytes = Encoding.UTF8.GetBytes(msg)
        let data = ReadOnlyMemory<byte>(bytes)
        let snapshot = lock clientsLock (fun () -> clients.ToArray())
        for ws in snapshot do
            if ws.State = WebSocketState.Open then
                try
                    do! ws.SendAsync(data, WebSocketMessageType.Text, true, CancellationToken.None)
                with _ -> ()
    }

let websocketHandler : HttpHandler =
    fun next ctx ->
        task {
            if ctx.WebSockets.IsWebSocketRequest then
                let! ws = ctx.WebSockets.AcceptWebSocketAsync()
                addClient ws
                let buffer = Array.zeroCreate<byte> 1024
                try
                    let mutable running = true
                    while running && ws.State = WebSocketState.Open do
                        let! result = ws.ReceiveAsync(ArraySegment<byte>(buffer), CancellationToken.None)
                        if result.MessageType = WebSocketMessageType.Close then
                            running <- false
                with _ -> ()
                removeClient ws
                try
                    if ws.State = WebSocketState.Open then
                        do! ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "closing", CancellationToken.None)
                with _ -> ()
                return Some ctx
            else
                ctx.Response.StatusCode <- 400
                return Some ctx
        }

let generate (input: string) (outputDir: string) =
    FsReveal.GenerateFromFile(input, outputDir, "index.html")

let startWatcher (input: string) (outputDir: string) =
    let dir = Path.GetDirectoryName(input)
    let file = Path.GetFileName(input)
    let watcher = new FileSystemWatcher(dir, file)
    watcher.NotifyFilter <- NotifyFilters.LastWrite ||| NotifyFilters.FileName ||| NotifyFilters.Size ||| NotifyFilters.CreationTime
    watcher.IncludeSubdirectories <- false
    let sync = obj()
    let mutable last = DateTime.MinValue
    let handler (_: FileSystemEventArgs) =
        let shouldRun =
            lock sync (fun () ->
                let now = DateTime.UtcNow
                if (now - last).TotalMilliseconds > 300. then
                    last <- now
                    true
                else false)
        if shouldRun then
            Thread.Sleep(150) // let editors finish writing
            try
                printfn "[%s] Change detected, regenerating..." (DateTime.Now.ToString("HH:mm:ss"))
                generate input outputDir
                broadcast "reload" |> ignore
                printfn "[%s] Reload signaled." (DateTime.Now.ToString("HH:mm:ss"))
            with ex ->
                eprintfn "[%s] Regeneration failed: %s" (DateTime.Now.ToString("HH:mm:ss")) ex.Message
    let renamedHandler (_: RenamedEventArgs) = handler null
    watcher.Changed.Add(handler)
    watcher.Created.Add(handler)
    watcher.Renamed.Add(renamedHandler)
    watcher.EnableRaisingEvents <- true
    watcher

[<EntryPoint>]
let main argv =
    let input =
        if argv.Length > 0 then argv.[0]
        else Path.Combine(__SOURCE_DIRECTORY__, "..", "..", "docs", "slides", "simple-slides.md")
    let outputDir =
        if argv.Length > 1 then argv.[1]
        else Path.Combine(__SOURCE_DIRECTORY__, "..", "..", "output")
    let port =
        if argv.Length > 2 then argv.[2]
        else "8083"

    let input = Path.GetFullPath(input)
    let outputDir = Path.GetFullPath(outputDir)

    if not (File.Exists input) then
        eprintfn "Input file not found: %s" input
        1
    else
        // Assets live next to the executable (copied by FsReveal.Cli.fsproj).
        // RevealJs.Ensure downloads reveal.js once into this folder if the bundled
        // copy is missing or incomplete; afterwards it is reused on every run.
        let assetsDir = AppContext.BaseDirectory
        FsRevealHelper.TemplateFile <- Path.Combine(assetsDir, "template.html")
        FsRevealHelper.StyleFile <- Path.Combine(assetsDir, "fsreveal.css")
        FsRevealHelper.RevealJsFolder <- RevealJs.Ensure (Path.Combine(assetsDir, "reveal.js"))

        Directory.CreateDirectory(outputDir) |> ignore
        printfn "Generating slides from %s" input
        generate input outputDir
        printfn "Generated %s" (Path.Combine(outputDir, "index.html"))

        use _watcher = startWatcher input outputDir

        let webApp =
            choose [
                route "/websocket" >=> websocketHandler
            ]

        let builder = WebApplication.CreateBuilder([||])
        builder.WebHost.UseUrls(sprintf "http://0.0.0.0:%s" port) |> ignore
        builder.Services.AddGiraffe() |> ignore
        let app = builder.Build()

        let fileProvider = new PhysicalFileProvider(outputDir)
        let defaultFilesOptions = DefaultFilesOptions()
        defaultFilesOptions.FileProvider <- fileProvider
        let staticFileOptions = StaticFileOptions()
        staticFileOptions.FileProvider <- fileProvider
        staticFileOptions.RequestPath <- PathString.Empty

        app.UseWebSockets() |> ignore
        app.UseDefaultFiles(defaultFilesOptions) |> ignore
        app.UseStaticFiles(staticFileOptions) |> ignore
        app.UseGiraffe(webApp)

        printfn "Serving at http://localhost:%s" port
        printfn "Watching %s for changes (auto-reload enabled)." input
        printfn "Press Ctrl+C to stop."
        app.Run()
        0
