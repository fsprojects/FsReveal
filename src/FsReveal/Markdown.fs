[<AutoOpen>]
module internal FsReveal.Markdown

open System
open System.IO
open System.Collections.Generic
open System.Text
open FSharp.Formatting.Literate
open FSharp.Formatting.Markdown
open FSharp.Formatting.Templating

let getPresentation (doc : LiterateDocument) =
    /// get properties, a list of (key,value) from
    /// [[Span[Literal "key : value"]]]
    let getProperties (spans : list<list<_>>) = 
        let extractProperty paragraphs = 
            match paragraphs with
            | [ Span(l, range) ] -> 
                match l with
                | [ Literal(v, range) ] when v.Contains(":") -> 
                    let colonPos = v.IndexOf(':')
                    let key = v.Substring(0, colonPos).Trim()
                    let value = v.Substring(colonPos + 1).Trim()
                    (key, value)
                | _ -> failwithf "Invalid Presentation property: %A" l
            | _ -> failwithf "Invalid Presentation property: %A" paragraphs
        spans |> List.map extractProperty
    
    // main section is separated by ***
    let sections = splitParagraphs '*' doc.Paragraphs
    
    let head = sections.Head
    let hhead = [head] 
    let properties,slideData =
        let map,slideData =
            match sections.Head with
            | [ ListBlock(_, spans, _) ] -> getProperties spans |> Map.ofList,sections.Tail
            | x -> Map.empty,sections

        let add key v map =
            match Map.tryFind key map with
            | None -> Map.add key v map
            | _ -> map

        let normalize key f (m:Map<string,string>) =
            match Map.tryFind key m with
            | Some v -> Map.add key (f v) m
            | None -> m

        let properties = 
            map
            |> add "title" "Presentation"
            |> add "description" ""
            |> add "author" "unkown"
            |> add "theme" "night"
            |> add "transition" "slide"
            |> normalize "theme" (fun (v:string) -> v.ToLowerInvariant())
            |> normalize "transition" (fun (v:string) -> let v = v.ToLowerInvariant() in if v = "default" then "slide" else v)
        properties,slideData
    
    let wrappedInSection (properties:Map<_,_>) paragraphs = 
        let attributes = properties |> Seq.map (fun kv -> sprintf "%s=\"%s\"" kv.Key kv.Value)
        InlineHtmlBlock(sprintf "<section %s>" (String.Join(" ", attributes)), None, MarkdownRange.zero) :: paragraphs @ [ InlineHtmlBlock("</section>", None, MarkdownRange.zero) ]
    
    let getParagraphsFromSlide slide = 
        match slide with
        | Simple(slideData)
        | Nested([slideData]) -> wrappedInSection slideData.Properties slideData.Paragraphs
        | Nested(nestedSlides) -> 
            nestedSlides
            |> List.collect (fun slideData -> wrappedInSection slideData.Properties slideData.Paragraphs)
            |> wrappedInSection Map.empty
            
    let extractSlide paragraphs = 
        let extractSlideData paragraphs = 
            let properties, data =
                match paragraphs with
                | ListBlock(_, spans, _) :: data -> 
                    try 
                        getProperties spans, data
                    with _ -> [], paragraphs
                | _ -> [], paragraphs

            { Properties = properties |> Map.ofList
              Paragraphs = data }

        // sub-section is separated by ---
        let nestedSlides =
            paragraphs
            |> splitParagraphs '-'
            |> List.map extractSlideData

        match nestedSlides with
        | [ slideData ] -> Simple slideData
        | _ -> Nested nestedSlides
    
    let slides = List.map extractSlide slideData
    let paragraphs = List.collect getParagraphsFromSlide slides
    { Properties = properties
      Slides = slides
      Document = doc.With(paragraphs = paragraphs) }
