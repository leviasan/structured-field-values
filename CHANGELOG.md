# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.2.0] - YYYY-MM-DD

### Added
- `StructuredFieldParser.ParseList(IEnumerable<string>)` and `StructuredFieldParser.ParseDictionary(IEnumerable<string>)` parse a field that arrived as several field lines. The lines are joined with `", "` as RFC 9651 section 4.2 requires. A `null` literal passed to `ParseList` or `ParseDictionary` now needs a cast, because both overloads accept it.

### Changed
- `SfItem` throws `ArgumentNullException` for a `null` bare item, and `SfList` and `SfInnerList` throw `ArgumentException` for a `null` member. Previously such a model failed later with `NullReferenceException`.
- `SfBareDecimal` stores a value that rounds to zero as a positive zero, so it is always serialized as `0.0`.

### Fixed
- `SfBareDisplayString` throws `ArgumentException` for a string with an unpaired surrogate. Previously the surrogate was silently replaced with U+FFFD (`%ef%bf%bd`) during serialization, although RFC 9651 section 4.1.11 requires the serialization to fail.
- The conformance test for `must_fail` serialization cases accepts only an `ArgumentException` from the library, not any exception.
- Documentation: the `FormatException` description of `ParseItem` and `ParseList`, the duplicate key behavior of `SfOrderedMap`, the RFC link of `SfBareDecimal`, and the rounding of `SfBareDate(DateTimeOffset)` (rounds down, not toward zero).
- The `SfBareDecimal(decimal, MidpointRounding)` constructor now states that only `MidpointRounding.ToEven` conforms to RFC 9651 section 4.1.5. The one is private now.

## [1.1.0] - 2026-11-25

### Added
- Parameterless constructors for `SfDictionary` and `SfParameters` that create an empty instance.
- Implicit conversions from every concrete bare item (`SfBareInteger`, `SfBareDecimal`, `SfBareString`, `SfBareToken`, `SfBareByteSequence`, `SfBareBoolean`, `SfBareDate`, `SfBareDisplayString`) to `SfItem` without parameters. The `new SfItem(...)` wrapper can now be omitted when building dictionaries, lists and inner lists.
- Conversion operators between concrete bare items and their underlying values. Wrapper-to-value conversions are implicit (`SfBareDate` to `DateTimeOffset` is explicit because it can throw); value-to-wrapper conversions are explicit because they validate input (`bool` to `SfBareBoolean` is implicit).

### Changed
- CI uploads code coverage and test results to Codecov.
- The test project is migrated from xunit 2.9.3 to xunit.v3 and runs on Microsoft.Testing.Platform (enabled through a new `global.json`).

## [1.0.0] - 2026-10-29

### Added
- Parser and serializer for HTTP Structured Field Values as defined in RFC 9651 (obsoletes RFC 8941).
- Support for Lists, Dictionaries and Items, including Inner Lists and Parameters.
- Support for bare item types: Integer, Decimal, String, Token, Byte Sequence, Boolean, Date and Display String.
- XML documentation shipped with the package.
- Source Link and symbol package (`.snupkg`) for debugging.
- Conformance tests based on the [httpwg/structured-field-tests](https://github.com/httpwg/structured-field-tests) suite (included as a git submodule).

[1.2.0]: https://github.com/leviasan/structured-field-values/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/leviasan/structured-field-values/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/leviasan/structured-field-values/releases/tag/v1.0.0