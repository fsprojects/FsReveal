module FsReveal.Formatting

open FSharp.Formatting.Literate
open FsReveal
open System
open System.Text

let (|SpeakerNote|OtherLine|) (line : string) =
    if line.StartsWith("' ") then SpeakerNote (line.Substring(2) + "<br/>")
    else OtherLine line

let replaceSpeakerNotes text =
    let rec loop inNotes = function
        | (SpeakerNote note) :: lines -> 
            if inNotes then note::(loop true lines)
            else "<aside class=\"notes\">"::note::(loop true lines)
        | (OtherLine line) :: lines -> 
            if inNotes then "</aside>"::line::(loop false lines)
            else line::(loop false lines)
        | [] -> if inNotes then [ "</aside>" ] else []
    text |> Array.toList |> loop false

let preprocessing (text : string []) = 
    text 
    |> replaceSpeakerNotes
    |> fun s -> String.Join(Environment.NewLine,s)
    
/// Generates a HTML page from a presentation
let GenerateHTML (template:string) (presentation:Presentation) =
    let html = Literate.ToHtml(presentation.Document)
    let tooltips = presentation.Document.FormattedTips
    let output = StringBuilder(template)
    // replace properties
    presentation.Properties |> Map.iter (fun k v -> output.Replace(sprintf "{%s}" k, v) |> ignore)
    output.Replace("{slides}", html).Replace("{tooltips}", tooltips) |> ignore
    output.ToString()
