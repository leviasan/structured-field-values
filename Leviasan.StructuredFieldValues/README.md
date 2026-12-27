# Leviasan.StructuredFieldValues

[![NuGet](https://img.shields.io/nuget/v/Leviasan.StructuredFieldValues.svg)](https://www.nuget.org/packages/Leviasan.StructuredFieldValues)
[![Downloads](https://img.shields.io/nuget/dt/Leviasan.StructuredFieldValues.svg)](https://www.nuget.org/packages/Leviasan.StructuredFieldValues)
[![RFC 9651](https://img.shields.io/badge/RFC-9651-blue.svg)](https://www.rfc-editor.org/rfc/rfc9651.html)

Parser and serializer for **HTTP Structured Field Values** — a typed, unambiguous format for HTTP header and trailer values.

## Implemented specifications

| RFC | Title | Status |
|---|---|---|
| [RFC 9651](https://www.rfc-editor.org/rfc/rfc9651.html) | Structured Field Values for HTTP | Implemented in full: parsing (section 4.2) and serialization (section 4.1) |
| [RFC 8941](https://www.rfc-editor.org/rfc/rfc8941.html) | Structured Field Values for HTTP | Obsoleted by RFC 9651. Its syntax is a subset of RFC 9651, so such values are parsed as well |

RFC 9651 adds two types to RFC 8941: **Date** and **Display String**. Both are supported.

## Installation

```powershell
dotnet add package Leviasan.StructuredFieldValues --version 1.2.0
```

## Data model

| Type | Description |
|---|---|
| `SfBareItem` | The base class of bare items |
| `SfItem` | A top-level bare item with parameters |
| `SfInnerList` | An inner list (`IReadOnlyList<SfItem>`) |
| `SfList` | A top-level list (`IReadOnlyList<SfMember>`) |
| `SfDictionary` | A top-level dictionary with preserved order and unique keys |
| `SfParameters` | Ordered parameters `;key=value` |

`SfMember` is the base class of `SfItem` and `SfInnerList`. It exposes `SfParameters`.

### Bare item types

| Class | `SfBareItemKind` | Example | Notes |
|---|---|---|---|
| `SfBareInteger` | `Integer` | `42` | `long`, range ±(10^15 − 1) |
| `SfBareDecimal` | `Decimal` | `4.5` | `decimal`, up to 12 integer and 3 fractional digits, rounded half-to-even |
| `SfBareString` | `String` | `"hello"` | Printable ASCII only |
| `SfBareToken` | `Token` | `foo/bar` | Validated by `StructuredFieldSyntax.IsValidToken` |
| `SfBareByteSequence` | `ByteSequence` | `:aGVsbG8=:` | `byte[]`, Base64 |
| `SfBareBoolean` | `Boolean` | `?1` | |
| `SfBareDate` | `Date` | `@1659578233` | Unix time in seconds, `ToDateTimeOffset()` |
| `SfBareDisplayString` | `DisplayString` | `%"f%c3%bc"` | A Unicode string, UTF-8 with percent-encoding |

## Usage

### Parsing

```csharp
using Leviasan.StructuredFieldValues;

// Dictionary: a=1, b;x=2, c=(1 2)
SfDictionary dict = StructuredFieldParser.ParseDictionary("a=1, b;x=2, c=(1 2)");
SfItem a = (SfItem)dict["a"];
long value = ((SfBareInteger)a.Value).Value; // 1

// List: 1, "two", three;p=?0
SfList list = StructuredFieldParser.ParseList("1, \"two\", three;p=?0");

// Item: 5;units="kg"
SfItem item = StructuredFieldParser.ParseItem("5;units=\"kg\"");
SfBareItem units = item.Parameters["units"];
```

Invalid input throws `FormatException`.

If a List or Dictionary field arrives as several header lines, pass all the lines. They are joined with `", "` before parsing, as RFC 9651 section 4.2 requires:

```csharp
// Example-List: 1, 2
// Example-List: 3
SfList combined = StructuredFieldParser.ParseList(["1, 2", "3"]); // 1, 2, 3
SfDictionary merged = StructuredFieldParser.ParseDictionary(["a=1", "b=2"]); // a=1, b=2
```

The joined value is parsed as a whole, so an empty line among several makes it invalid. An Item cannot be split across lines, so `ParseItem` accepts a single string only.

### Inspecting values

```csharp
SfDictionary dict = StructuredFieldParser.ParseDictionary("a=1, b;x=2, c=(1 2)");

foreach (var (key, member) in dict)
{
    switch (member)
    {
        case SfItem { Value: SfBareInteger number }:
            Console.WriteLine($"{key} = {number.Value}");
            break;
        case SfInnerList inner:
            Console.WriteLine($"{key} is an inner list of {inner.Count} items");
            break;
    }
}
```

### Building and serializing

Bare items convert implicitly to an `SfItem` without parameters, so the `new SfItem(...)` wrapper can be omitted.
This works for every concrete bare item: `SfBareInteger`, `SfBareDecimal`, `SfBareString`, `SfBareToken`, `SfBareByteSequence`, `SfBareBoolean`, `SfBareDate` and `SfBareDisplayString`.
Bare items also convert to their underlying values implicitly (`long value = new SfBareInteger(1);`), except `SfBareDate` to `DateTimeOffset`, which is explicit because it can throw. The opposite direction is explicit because the value is validated (`var number = (SfBareInteger)42L;`), except `bool` to `SfBareBoolean`, which is implicit.

```csharp
SfDictionary dict = new(
[
	new("max-age", new SfBareInteger(3600)),
	new("public", new SfBareBoolean(true)),
	new("tags", new SfInnerList([new SfBareToken("a"), new SfBareToken("b")])),
]);

string? header = StructuredFieldSerializer.SerializeDictionary(dict);
// max-age=3600, public, tags=(a b)

string number = StructuredFieldSerializer.SerializeItem(new SfBareInteger(42));
// 42
```

To add parameters, create the `SfItem` explicitly:

```csharp
string item = StructuredFieldSerializer.SerializeItem(
	new SfItem(new SfBareDate(DateTimeOffset.UtcNow), new SfParameters([new("src", new SfBareString("sensor"))])));
```

`SfDictionary` and `SfParameters` also have parameterless constructors that create an empty instance:

```csharp
SfDictionary empty = new();
string? none = StructuredFieldSerializer.SerializeDictionary(empty);
// null
```

`SerializeList` and `SerializeDictionary` return `null` for an empty value. In that case the header must not be sent, as RFC 9651 section 4.1 requires.

## Behavior defined by the RFC

- Dictionary and parameter keys must match `lcalpha / "*"` followed by `lcalpha / DIGIT / "_" / "-" / "." / "*"`. Violations throw `ArgumentException`.
- A duplicate key overwrites the earlier value but keeps its original position.
- A `?1` value for a dictionary key or parameter is serialized without `=?1`.
- Decimals are always serialized with at least one fractional digit (`1.0`).
- A Decimal that rounds to zero is serialized as `0.0`, never `-0.0`.
- A Display String must be a valid sequence of Unicode scalar values. A string with an unpaired surrogate throws `ArgumentException`, because it cannot be encoded as UTF-8 (section 4.1.11).
- An `SfItem` requires a bare item, and an `SfList` or `SfInnerList` must not contain `null` members. Violations throw `ArgumentNullException` or `ArgumentException` when the model is built, not during serialization.
- Base64 is parsed with or without padding and is always serialized with padding.
- Parsing is strict: a trailing comma, stray characters, and an unterminated string, inner list or Display String are all errors.

## Limitations

- Parsing accepts field values as strings: a single value, or the values of several lines of one List or Dictionary field. The library does not read HTTP headers.
- Serialization produces the canonical form, so insignificant whitespace in the source is not preserved.