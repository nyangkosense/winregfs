## Domain model concept with F# and Win Registry

Tiny domain model to apply DDD concepts, using the registry of windows with a clean boundary between a messy .NET API and own typed model. 

### Recursively walk the Windows Registry

A sample Program that reads subkeys and walks them recursively. I made this small program to play a bit with .NET and functional programming using F#. Purely educational.

### Model

a) Hive - which is a closed set of choices

```
type Hive = HKLM | HKCU | HKCR | HKU | HKCC
```

The Win Registry has five hives, which is a named, closed and finite set of alternatives. 

b) RegistryPath - value object identifying a location 

```
type RegistryPath = {
    Hive: Hive
    Segments: string list
}
```

c)  RegistryValue - a discriminated union representing the possible shapes of data

```
type RegistryValue =
    | StringValue of string
    | ExpandStringValue of string
    | DWordValue of int32
    | QWordValue of int64
    | BinaryValue of byte[]
    | MultiStringValue of string list
    | MalformedValue of declaredKind: RegistryValueKind * raw: obj * reason: string
    | UnknownValue of obj
```

d) NamedValue - name paired with a value

```
type NamedValue = {
    Name: string
    Value: RegistryValue
}
```

e) RegistryKeyInfo - snapshot of what is at a given path
```
type RegistryKeyInfo = {
    Path: RegistryPath
    Values: NamedValue list
    SubKeyNanmes: string list
}
``` 

### Boundary

- hiveToBaseKey
- pathToString
- toRegistryValue
- readKey

a small set of functions that are the only place in the code that talks to Microsoft.Win32. Outside of these functions, the code lives in a world of Hive, RegistryPath and RegistryValue. The .NET types appear only at the edges.
