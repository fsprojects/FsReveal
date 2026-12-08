namespace FsReveal

open System
open System.IO
open System.IO.Compression
open System.Net.Http

module RevealJs =
    let mutable Version = "5.2.1"

    let private archiveUrl () =
        sprintf "https://github.com/hakimel/reveal.js/archive/refs/tags/%s.zip" Version

    let LooksValid dir =
        not (String.IsNullOrWhiteSpace dir)
        && File.Exists(Path.Combine(dir, "dist", "reveal.js"))
        && Directory.Exists(Path.Combine(dir, "plugin"))

    /// Ensures a local reveal.js folder exists (dist + plugin). If missing, downloads the pinned reveal.js archive.
    let Ensure (targetDir: string) =
        if LooksValid targetDir then
            targetDir
        else
            let url = archiveUrl ()
            printfn "Reveal.js not found at %s. Downloading reveal.js %s..." targetDir Version
            let tempRoot = Path.Combine(Path.GetTempPath(), "fsreveal-revealjs-" + Guid.NewGuid().ToString("N"))
            Directory.CreateDirectory(tempRoot) |> ignore
            try
                let zipPath = Path.Combine(tempRoot, "reveal.js.zip")
                use client = new HttpClient()
                client.DefaultRequestHeaders.UserAgent.ParseAdd("FsReveal")
                let bytes = client.GetByteArrayAsync(url).GetAwaiter().GetResult()
                File.WriteAllBytes(zipPath, bytes)
                let extractDir = Path.Combine(tempRoot, "extract")
                ZipFile.ExtractToDirectory(zipPath, extractDir)
                let extractedRoot =
                    Directory.GetDirectories(extractDir)
                    |> Array.tryFind (fun d -> Path.GetFileName(d).StartsWith("reveal.js-", StringComparison.OrdinalIgnoreCase))
                    |> Option.defaultWith (fun () -> failwithf "Downloaded reveal.js archive did not contain an extracted reveal.js folder in %s" extractDir)
                if Directory.Exists(targetDir) then Directory.Delete(targetDir, true)
                Directory.CreateDirectory(targetDir) |> ignore
                let copyDir name =
                    let src = Path.Combine(extractedRoot, name)
                    if Directory.Exists(src) then
                        copyFiles (fun _ -> false) src (Path.Combine(targetDir, name))
                copyDir "dist"
                copyDir "plugin"
                let license = Path.Combine(extractedRoot, "LICENSE")
                if File.Exists(license) then File.Copy(license, Path.Combine(targetDir, "LICENSE"), true)
                if not (LooksValid targetDir) then
                    failwithf "Reveal.js download/extract completed, but %s does not look like a valid reveal.js folder." targetDir
                printfn "Reveal.js %s ready at %s" Version targetDir
                targetDir
            finally
                try if Directory.Exists(tempRoot) then Directory.Delete(tempRoot, true) with _ -> ()
