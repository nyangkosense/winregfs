open System
open Microsoft.Win32

type Hive =
| HKLM
| HKCU
| HKU
| HKCC

type RegistryPath = {
    Hive: Hive
    Segments: string list // like: ["SOFTWARE"; "Microsoft"]
}

type RegistryValue = 
| StringValue of string
| DWordValue of int32
| QWordValue of int64
| BinaryValue of byte[]
| MultiStringValue of string list
| ExpandStringValue of string
| UnknownValue of obj
| MalformedValue of declaredKind: RegistryValueKind * raw: obj * reason: string

type NamedValue = {
    Name: string
    Value: RegistryValue
}

type RegistryKeyInfo = { 
    Path: RegistryPath
    Values: NamedValue list
    SubKeyNames: string list
}

let hiveToBaseKey = function
| HKLM -> Registry.LocalMachine
| HKCU -> Registry.CurrentUser
| HKCR -> Registry.ClassesRoot
| HKU  -> Registry.Users
| HKCC -> Registry.CurrentConfig

let hiveToString = function
| HKLM -> "HKLM"
| HKCU -> "HKCU"
| HKCR -> "HKCR"
| HKU  -> "HKU"
| KHCC -> "HKCC"

let pathToString (p: RegistryPath) =
    match p.Segments with
    | [] -> hiveToString p.Hive
    | xs -> hiveToString p.Hive + @"\" + String.concat @"\" xs

let toRegistryValue (raw: obj) (kind: RegistryValueKind) =
    match kind with
    | RegistryValueKind.String       -> StringValue (string raw)
    | RegistryValueKind.ExpandString -> ExpandStringValue (string raw)
    | RegistryValueKind.DWord        -> 
        try DWordValue (System.Convert.ToInt32 raw)
        with :? System.OverflowException ->
            MalformedValue (kind, raw, "Dword-tagged value did not fit in 32 bit sized Int")
    
    | RegistryValueKind.QWord        -> QWordValue (System.Convert.ToInt64 raw)
    | RegistryValueKind.Binary       -> BinaryValue (raw :?> byte[])
    | RegistryValueKind.MultiString  -> MultiStringValue (raw :?> string[] |> Array.toList)
    | _                              -> UnknownValue raw
//
// note: input is a RegistryPath and output is a RegistryKeyInfo option
// the .NET API is fully sealed off inside this function.
//
let readKey (path: RegistryPath) : RegistryKeyInfo option =
    let baseKey = hiveToBaseKey path.Hive
    let subPath = String.concat @"\" path.Segments
    let key = 
        if subPath = "" then baseKey
        else baseKey.OpenSubKey(subPath)

    if isNull key then None
    else 
        let values =
            key.GetValueNames()
            |> Array.map (fun name ->
                let raw = key.GetValue(name)
                let kind = key.GetValueKind(name)
                { Name = name; Value = toRegistryValue raw kind })
                |> Array.toList

        let subKeys = key.GetSubKeyNames() |> Array.toList

        Some {
            Path = path
            Values = values
            SubKeyNames = subKeys
        }

let rec walk (path: RegistryPath) (depth: int) (maxDepth: int) : seq<RegistryKeyInfo> =
    seq {
        match readKey path with
        | None -> ()
        | Some info ->
            yield info
            if depth < maxDepth then
                for name in info.SubKeyNames do
                    let childPath = { path with Segments = path.Segments @ [name] }
                    yield!
                        try walk childPath (depth + 1) maxDepth
                        with 
                        | :? System.Security.SecurityException  -> Seq.empty
                        | :? System.UnauthorizedAccessException -> Seq.empty
    }

[<EntryPoint>]
let main args =

    let hklmRoot = { Hive = HKCU; Segments = [] }

    // print paths
    walk hklmRoot 0 2
    |> Seq.iter (fun info -> printfn "%s" (pathToString info.Path))

    walk hklmRoot 0 3
    |> Seq.filter (fun info ->
        info.Path.Segments
        |> List.exists (fun s -> s.Contains("Microsoft")))
    |> Seq.iter (fun info -> printfn "%s" (pathToString info.Path))

    0

