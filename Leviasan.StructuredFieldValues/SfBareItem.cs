using System;
using System.Globalization;
using System.Text;

namespace Leviasan.StructuredFieldValues
{
    /// <summary>
    /// Represents an RFC 9651 <c>bare-item</c>: a single value of one of the supported types.
    /// </summary>
    /// <remarks>
    /// The concrete type reflects the kind of the value: <see cref="SfBareInteger"/>, <see cref="SfBareDecimal"/>, <see cref="SfBareString"/>,
    /// <see cref="SfBareToken"/>, <see cref="SfBareByteSequence"/>, <see cref="SfBareBoolean"/>, <see cref="SfBareDate"/> and <see cref="SfBareDisplayString"/>.
    /// </remarks>
    public abstract class SfBareItem : IEquatable<SfBareItem>
    {
        /// <summary>
        /// Gets the kind of the bare item, indicating which type of value it holds.
        /// </summary>
        public abstract SfBareItemKind Kind { get; }

        /// <inheritdoc/>
        public abstract bool Equals(SfBareItem? other);
        /// <inheritdoc/>
        public sealed override bool Equals(object? obj) => Equals(obj as SfBareItem);
        /// <inheritdoc/>
        public abstract override int GetHashCode();
        /// <summary>
        /// Returns the RFC 9651 serialization of this bare item.
        /// </summary>
        public abstract override string ToString();

        /// <summary>
        /// Determines whether two bare items are equal.
        /// </summary>
        public static bool operator ==(SfBareItem? left, SfBareItem? right) => left is null ? right is null : left.Equals(right);
        /// <summary>
        /// Determines whether two bare items are not equal.
        /// </summary>
        public static bool operator !=(SfBareItem? left, SfBareItem? right) => !(left == right);
    }
    /// <summary>
    /// Represents a sf-integer.
    /// </summary>
    public sealed class SfBareInteger : SfBareItem
    {
        /// <summary>
        /// The minimum value of an <see cref="SfBareItemKind.Integer"/>: -(10^15 - 1).
        /// </summary>
        public const long MinInteger = -999_999_999_999_999L;
        /// <summary>
        /// The maximum value of an <see cref="SfBareItemKind.Integer"/>: 10^15 - 1.
        /// </summary>
        public const long MaxInteger = 999_999_999_999_999L;
        /// <summary>
        /// Maximum number of digits allowed in the integer portion of a numeric value.
        /// </summary>
        public const int MaxIntegerDigits = 15;

        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareInteger"/> class with the specified integer value.
        /// </summary>
        /// <param name="value">The integer value.</param>
        /// <exception cref="ArgumentOutOfRangeException">The <paramref name="value"/> is outside [<see cref="MinInteger"/>, <see cref="MaxInteger"/>].</exception>
        public SfBareInteger(long value)
        {
            if (value is < MinInteger or > MaxInteger)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"sf-integer must be within [{MinInteger}, {MaxInteger}]");
            }
            Value = value;
        }

        /// <summary>
        /// Gets the integer value.
        /// </summary>
        public long Value { get; }
        /// <inheritdoc/>
        public override SfBareItemKind Kind => SfBareItemKind.Integer;

        /// <inheritdoc/>
        public override bool Equals(SfBareItem? other) => other is SfBareInteger item && item.Value == Value;
        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, Value);
        /// <summary>
        /// Returns the serialization of this bare item per RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.4">section 4.1.4</see>.
        /// </summary>
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// Implicitly converts an <see cref="SfBareInteger"/> to an <see cref="SfItem"/>.
        /// </summary>
        /// <param name="value">The bare integer to convert.</param>
        /// <returns>An <see cref="SfItem"/> with the specified bare integer value and no parameters.</returns>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator SfItem(SfBareInteger value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new(value, null);
        }
        /// <summary>
        /// Explicitly converts a <see cref="long"/> to an <see cref="SfBareInteger"/>.
        /// </summary>
        /// <param name="value">The integer value.</param>
        /// <exception cref="ArgumentOutOfRangeException">The <paramref name="value"/> is outside [<see cref="MinInteger"/>, <see cref="MaxInteger"/>].</exception>
        public static explicit operator SfBareInteger(long value) => new(value);
        /// <summary>
        /// Implicitly converts an <see cref="SfBareInteger"/> to its <see cref="long"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator long(SfBareInteger value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Value;
        }
    }
    /// <summary>
    /// Represents a sf-decimal.
    /// </summary>
    public sealed class SfBareDecimal : SfBareItem
    {
        /// <summary>
        /// The maximum magnitude of an <see cref="SfBareItemKind.Decimal"/>'s integer component: 10^12 - 1.
        /// </summary>
        public const long MaxDecimalIntegerComponent = 999_999_999_999L;
        /// <summary>
        /// Maximum number of digits allowed in the integer portion of a decimal value.
        /// </summary>
        public const int MaxDecimalIntegerDigits = 12;
        /// <summary>
        /// Maximum number of fractional digits allowed for decimal values.
        /// </summary>
        public const int MaxDecimalFractionalDigits = 3;

        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareDecimal"/> class with the specified decimal value. The value is rounded to at most 3 fractional digits
        /// using round-half-to-even, per <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.5">section 4.1.5</see>.
        /// </summary>
        /// <param name="value">The decimal value.</param>
        /// <exception cref="ArgumentOutOfRangeException">The integer component's magnitude exceeds <see cref="MaxDecimalIntegerComponent"/>.</exception>
        public SfBareDecimal(decimal value) : this(value, MidpointRounding.ToEven) { }
        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareDecimal"/> class with the specified decimal value and rounding mode.
        /// The value is rounded to at most 3 fractional digits using the specified rounding mode.
        /// </summary>
        /// <remarks>
        /// RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.5">section 4.1.5</see> defines only one rounding rule
        /// for serialization: round to three fractional digits, rounding the final digit to the nearest value, or to the even value if it is equidistant
        /// (<see cref="MidpointRounding.ToEven"/>). Any other <paramref name="mode"/> is an intentional deviation from the RFC: the stored value,
        /// and therefore the serialized text, can differ from what a conforming serializer produces for the same input.
        /// Use <see cref="SfBareDecimal(decimal)"/> when RFC-conformant rounding is required.
        /// </remarks>
        /// <param name="value">The decimal value.</param>
        /// <param name="mode">The rounding mode to use. Only <see cref="MidpointRounding.ToEven"/> conforms to RFC 9651.</param>
        /// <exception cref="ArgumentException">The <paramref name="mode"/> is not a valid value of <see cref="MidpointRounding"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The integer component's magnitude exceeds <see cref="MaxDecimalIntegerComponent"/>.</exception>
        private SfBareDecimal(decimal value, MidpointRounding mode)
        {
            decimal rounded = Math.Round(value, 3, mode);
            if (Math.Abs(Math.Truncate(rounded)) > MaxDecimalIntegerComponent)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"sf-decimal's integer component must have a magnitude of at most {MaxDecimalIntegerComponent}");
            }
            // A value that rounds to zero is stored as a positive zero, so a negative zero never reaches the serializer:
            // RFC 9651 section 4.1.5 writes "-" only for a value that is less than (but not equal to) zero.
            Value = rounded == decimal.Zero ? decimal.Zero : rounded;
        }

        /// <summary>
        /// Gets the decimal value.
        /// </summary>
        public decimal Value { get; }
        /// <inheritdoc/>
        public override SfBareItemKind Kind => SfBareItemKind.Decimal;

        /// <inheritdoc/>
        public override bool Equals(SfBareItem? other) => other is SfBareDecimal item && item.Value == Value;
        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, Value);
        /// <summary>
        /// Returns the serialization of this bare item per RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.5">section 4.1.5</see>.
        /// </summary>
        public override string ToString() => Value.ToString("0.0##", CultureInfo.InvariantCulture);

        /// <summary>
        /// Implicitly converts an <see cref="SfBareDecimal"/> to an <see cref="SfItem"/>.
        /// </summary>
        /// <param name="value">The bare decimal to convert.</param>
        /// <returns>An <see cref="SfItem"/> with the specified bare decimal value and no parameters.</returns>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator SfItem(SfBareDecimal value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new(value, null);
        }
        /// <summary>
        /// Explicitly converts a <see cref="decimal"/> to an <see cref="SfBareDecimal"/>.
        /// </summary>
        /// <param name="value">The decimal value, rounded to at most 3 fractional digits using round-half-to-even.</param>
        /// <exception cref="ArgumentOutOfRangeException">The integer component's magnitude exceeds <see cref="MaxDecimalIntegerComponent"/>.</exception>
        public static explicit operator SfBareDecimal(decimal value) => new(value);
        /// <summary>
        /// Implicitly converts an <see cref="SfBareDecimal"/> to its <see cref="decimal"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator decimal(SfBareDecimal value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Value;
        }
    }
    /// <summary>
    /// Represents a sf-string.
    /// </summary>
    public sealed class SfBareString : SfBareItem
    {
        /// <summary>
        /// Determines whether the specified character is allowed in a sf-string (printable ASCII, 0x20-0x7E).
        /// </summary>
        /// <param name="c">The character to check.</param>
        /// <returns><see langword="true"/> if the character is allowed; otherwise, <see langword="false"/>.</returns>
        public static bool IsValidChar(char c) => c is >= (char)0x20 and <= (char)0x7E;

        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareString"/> class with the specified string value.
        /// </summary>
        /// <param name="value">The string value.</param>
        /// <exception cref="ArgumentException"><paramref name="value"/> contains a character outside the printable ASCII range (0x20-0x7E).</exception>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
        public SfBareString(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            foreach (char c in value)
            {
                if (!IsValidChar(c))
                {
                    throw new ArgumentException("sf-string may only contain printable ASCII characters (0x20-0x7E)", nameof(value));
                }
            }
            Value = value;
        }

        /// <summary
        /// >Gets the string value.
        /// </summary>
        public string Value { get; }
        /// <inheritdoc/>
        public override SfBareItemKind Kind => SfBareItemKind.String;

        /// <inheritdoc/>
        public override bool Equals(SfBareItem? other) => other is SfBareString item && string.Equals(item.Value, Value, StringComparison.Ordinal);
        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, Value);
        /// <summary>
        /// Returns the serialization of this bare item per RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.6">section 4.1.6</see>.
        /// </summary>
        public override string ToString()
        {
            StringBuilder builder = new(Value.Length + 2);
            _ = builder.Append('"');
            foreach (char c in Value)
            {
                if (c is '"' or '\\')
                {
                    _ = builder.Append('\\');
                }
                _ = builder.Append(c);
            }
            return builder.Append('"').ToString();
        }

        /// <summary>
        /// Implicitly converts an <see cref="SfBareString"/> to an <see cref="SfItem"/>.
        /// </summary>
        /// <param name="value">The bare string value to convert.</param>
        /// <returns>An <see cref="SfItem"/> with the specified bare string value and no parameters.</returns>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator SfItem(SfBareString value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new(value, null);
        }
        /// <summary>
        /// Explicitly converts a <see cref="string"/> to an <see cref="SfBareString"/>.
        /// </summary>
        /// <param name="value">The string value.</param>
        /// <exception cref="ArgumentException">The <paramref name="value"/> contains characters other than printable ASCII.</exception>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static explicit operator SfBareString(string value) => new(value);
        /// <summary>
        /// Implicitly converts an <see cref="SfBareString"/> to its <see cref="string"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator string(SfBareString value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Value;
        }
    }
    /// <summary>
    /// Represents a sf-token.
    /// </summary>
    public sealed class SfBareToken : SfBareItem
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareToken"/> class with the specified token value.
        /// </summary>
        /// <param name="value">The token value.</param>
        /// <exception cref="ArgumentException"><paramref name="value"/> is not a valid <c>sf-token</c> per <see cref="StructuredFieldSyntax.IsValidToken(ReadOnlySpan{char})"/>.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
        public SfBareToken(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!StructuredFieldSyntax.IsValidToken(value))
            {
                throw new ArgumentException("Value must be a valid sf-token", nameof(value));
            }
            Value = value;
        }

        /// <summary>
        /// Gets the token value.
        /// </summary>
        public string Value { get; }
        /// <inheritdoc/>
        public override SfBareItemKind Kind => SfBareItemKind.Token;

        /// <inheritdoc/>
        public override bool Equals(SfBareItem? other) => other is SfBareToken item && string.Equals(item.Value, Value, StringComparison.Ordinal);
        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, Value);
        /// <summary>
        /// Returns the serialization of this bare item per RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.7">section 4.1.7</see>.
        /// </summary>
        public override string ToString() => Value;

        /// <summary>
        /// Implicitly converts an <see cref="SfBareToken"/> to an <see cref="SfItem"/>.
        /// </summary>
        /// <param name="value">The bare token value to convert.</param>
        /// <returns>An <see cref="SfItem"/> with the specified bare token value and no parameters.</returns>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator SfItem(SfBareToken value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new(value, null);
        }
        /// <summary>
        /// Explicitly converts a <see cref="string"/> to an <see cref="SfBareToken"/>.
        /// </summary>
        /// <param name="value">The token value.</param>
        /// <exception cref="ArgumentException">The <paramref name="value"/> is not a valid <c>sf-token</c>.</exception>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static explicit operator SfBareToken(string value) => new(value);
        /// <summary>
        /// Implicitly converts an <see cref="SfBareToken"/> to its <see cref="string"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator string(SfBareToken value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Value;
        }
    }
    /// <summary>
    /// Represents a sf-binary.
    /// </summary>
    public sealed class SfBareByteSequence : SfBareItem
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareByteSequence"/> class with the specified byte sequence value.
        /// </summary>
        /// <param name="value">The byte sequence value.</param>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
        public SfBareByteSequence(byte[] value)
        {
            ArgumentNullException.ThrowIfNull(value);
            Value = value;
        }

        /// <summary>
        /// Gets the byte sequence value.
        /// </summary>
        public byte[] Value { get; }
        /// <inheritdoc/>
        public override SfBareItemKind Kind => SfBareItemKind.ByteSequence;

        /// <inheritdoc/>
        public override bool Equals(SfBareItem? other) => other is SfBareByteSequence item && Value.AsSpan().SequenceEqual(item.Value);
        /// <inheritdoc/>
        public override int GetHashCode()
        {
            HashCode hash = new();
            hash.Add(Kind);
            hash.AddBytes(Value);
            return hash.ToHashCode();
        }
        /// <summary>
        /// Returns the serialization of this bare item per RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.8">section 4.1.8</see>.
        /// </summary>
        public override string ToString() => $":{Convert.ToBase64String(Value)}:";

        /// <summary>
        /// Implicitly converts an <see cref="SfBareByteSequence"/> to an <see cref="SfItem"/>.
        /// </summary>
        /// <param name="value">The bare byte sequence value to convert.</param>
        /// <returns>An <see cref="SfItem"/> with the specified bare byte sequence value and no parameters.</returns>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator SfItem(SfBareByteSequence value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new(value, null);
        }
        /// <summary>
        /// Explicitly converts a <see cref="T:System.Byte[]"/> to an <see cref="SfBareByteSequence"/>.
        /// </summary>
        /// <param name="value">The byte sequence value; the array is not copied.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static explicit operator SfBareByteSequence(byte[] value) => new(value);
        /// <summary>
        /// Implicitly converts an <see cref="SfBareByteSequence"/> to its <see cref="T:System.Byte[]"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator byte[](SfBareByteSequence value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Value;
        }
    }
    /// <summary>
    /// Represents a sf-boolean.
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the <see cref="SfBareBoolean"/> class with the specified boolean value.
    /// </remarks>
    /// <param name="value">The boolean value.</param>
    public sealed class SfBareBoolean(bool value) : SfBareItem
    {
        /// <summary>
        /// Gets the boolean value.
        /// </summary>
        public bool Value { get; } = value;
        /// <inheritdoc/>
        public override SfBareItemKind Kind => SfBareItemKind.Boolean;

        /// <inheritdoc/>
        public override bool Equals(SfBareItem? other) => other is SfBareBoolean item && item.Value == Value;
        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, Value);
        /// <summary>
        /// Returns the serialization of this bare item per RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.9">section 4.1.9</see>.
        /// </summary>
        public override string ToString() => Value ? "?1" : "?0";

        /// <summary>
        /// Implicitly converts an <see cref="SfBareBoolean"/> to an <see cref="SfItem"/>.
        /// </summary>
        /// <param name="value">The bare boolean value to convert.</param>
        /// <returns>An <see cref="SfItem"/> with the specified bare boolean value and no parameters.</returns>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator SfItem(SfBareBoolean value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new(value, null);
        }
        /// <summary>
        /// Implicitly converts a <see cref="bool"/> to an <see cref="SfBareBoolean"/>.
        /// </summary>
        /// <param name="value">The boolean value.</param>
        public static implicit operator SfBareBoolean(bool value) => new(value);
        /// <summary>
        /// Implicitly converts an <see cref="SfBareBoolean"/> to its <see cref="bool"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator bool(SfBareBoolean value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Value;
        }
    }
    /// <summary>
    /// Represents a sf-date.
    /// </summary>
    public sealed class SfBareDate : SfBareItem
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareDate"/> class representing <paramref name="value"/> seconds relative to the
        /// Unix epoch 1970-01-01T00:00:00Z, which may be negative to represent dates before the epoch.
        /// </summary>
        /// <param name="value">The number of seconds since the Unix epoch.</param>
        /// <exception cref="ArgumentOutOfRangeException">The <paramref name="value"/> is outside [<see cref="SfBareInteger.MinInteger"/>, <see cref="SfBareInteger.MaxInteger"/>].</exception>
        public SfBareDate(long value)
        {
            if (value is < SfBareInteger.MinInteger or > SfBareInteger.MaxInteger)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"sf-date must be within [{SfBareInteger.MinInteger}, {SfBareInteger.MaxInteger}]");
            }
            Value = value;
        }
        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareDate"/> class from <paramref name="value"/> rounding down to whole seconds.
        /// </summary>
        /// <remarks>
        /// Fractional seconds are rounded toward negative infinity, not toward zero, as <see cref="DateTimeOffset.ToUnixTimeSeconds"/> does:
        /// half a second before the Unix epoch (1969-12-31T23:59:59.5Z) becomes <c>-1</c>, not <c>0</c>.
        /// </remarks>
        /// <param name="value">The date and time value.</param>
        public SfBareDate(DateTimeOffset value) : this(value.ToUnixTimeSeconds()) { }

        /// <summary>
        /// Gets the date as seconds since the Unix epoch.
        /// </summary>
        public long Value { get; }
        /// <inheritdoc/>
        public override SfBareItemKind Kind => SfBareItemKind.Date;

        /// <inheritdoc/>
        public override bool Equals(SfBareItem? other) => other is SfBareDate item && item.Value == Value;
        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, Value);
        /// <summary>
        /// Gets the date as a <see cref="DateTimeOffset"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">The <see cref="Value"/> is less than -62,135,596,800. -or- seconds is greater than 253,402,300,799.</exception>
        public DateTimeOffset ToDateTimeOffset()
        {
            try
            {
                return DateTimeOffset.FromUnixTimeSeconds(Value);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                throw new InvalidOperationException($"The {nameof(Value)} is less than -62,135,596,800 or greater than 253,402,300,799", ex);
            }
        }
        /// <summary>
        /// Returns the serialization of this bare item per RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.10">section 4.1.10</see>.
        /// </summary>
        public override string ToString() => $"@{Value.ToString(CultureInfo.InvariantCulture)}";

        /// <summary>
        /// Implicitly converts an <see cref="SfBareDate"/> to an <see cref="SfItem"/>.
        /// </summary>
        /// <param name="value">The bare date value to convert.</param>
        /// <returns>An <see cref="SfItem"/> with the specified bare date value and no parameters.</returns>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator SfItem(SfBareDate value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new(value, null);
        }
        /// <summary>
        /// Explicitly converts a <see cref="long"/> to an <see cref="SfBareDate"/>.
        /// </summary>
        /// <param name="value">The number of seconds relative to the Unix epoch.</param>
        /// <exception cref="ArgumentOutOfRangeException">The <paramref name="value"/> is outside the range of an sf-date.</exception>
        public static explicit operator SfBareDate(long value) => new(value);
        /// <summary>
        /// Explicitly converts a <see cref="DateTimeOffset"/> to an <see cref="SfBareDate"/>.
        /// </summary>
        /// <param name="value">The date and time; fractional seconds are rounded down (toward negative infinity).</param>
        public static explicit operator SfBareDate(DateTimeOffset value) => new(value);
        /// <summary>
        /// Implicitly converts an <see cref="SfBareDate"/> to its <see cref="long"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator long(SfBareDate value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Value;
        }
        /// <summary>
        /// Explicitly converts an <see cref="SfBareDate"/> to its <see cref="DateTimeOffset"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">The value is outside the range of <see cref="DateTimeOffset"/>.</exception>
        public static explicit operator DateTimeOffset(SfBareDate value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.ToDateTimeOffset();
        }
    }
    /// <summary>
    /// Represents a sf-displaystring.
    /// </summary>
    public sealed class SfBareDisplayString : SfBareItem
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SfBareDisplayString"/> class with the specified display string value.
        /// </summary>
        /// <remarks>
        /// A Display String is a sequence of Unicode scalar values, so a UTF-16 string with an unpaired surrogate is rejected here:
        /// RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.11">section 4.1.11</see> requires serialization of such a value to fail.
        /// </remarks>
        /// <param name="value">The display string value.</param>
        /// <exception cref="ArgumentException">The <paramref name="value"/> contains an unpaired UTF-16 surrogate and cannot be encoded as UTF-8.</exception>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public SfBareDisplayString(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            for (int index = 0; index < value.Length; index++)
            {
                char c = value[index];
                if (char.IsHighSurrogate(c) && index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
                {
                    index++; // A well-formed surrogate pair: skip its low surrogate
                }
                else if (char.IsSurrogate(c))
                {
                    throw new ArgumentException($"sf-displaystring contains an unpaired surrogate at index {index}", nameof(value));
                }
            }
            Value = value;
        }

        /// <summary>
        /// Gets the display string value.
        /// </summary>
        public string Value { get; }
        /// <inheritdoc/>
        public override SfBareItemKind Kind => SfBareItemKind.DisplayString;

        /// <inheritdoc/>
        public override bool Equals(SfBareItem? other) => other is SfBareDisplayString item && string.Equals(item.Value, Value, StringComparison.Ordinal);
        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, Value);
        /// <summary>
        /// Returns the serialization of this bare item per RFC 9651 <see href="https://www.rfc-editor.org/rfc/rfc9651.html#section-4.1.11">section 4.1.11</see>.
        /// </summary>
        public override string ToString()
        {
            StringBuilder builder = new();
            _ = builder.Append("%\"");
            foreach (byte b in Encoding.UTF8.GetBytes(Value))
            {
                _ = b is ((byte)'%') or ((byte)'"') or < 0x20 or >= 0x7F
                    ? builder.Append('%').Append(b.ToString("x2", CultureInfo.InvariantCulture))
                    : builder.Append((char)b);
            }
            return builder.Append('"').ToString();
        }

        /// <summary>
        /// Implicitly converts an <see cref="SfBareDisplayString"/> to an <see cref="SfItem"/>.
        /// </summary>
        /// <param name="value">The bare display string value to convert.</param>
        /// <returns>An <see cref="SfItem"/> with the specified bare display string value and no parameters.</returns>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator SfItem(SfBareDisplayString value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new(value, null);
        }
        /// <summary>
        /// Explicitly converts a <see cref="string"/> to an <see cref="SfBareDisplayString"/>.
        /// </summary>
        /// <param name="value">The string value.</param>
        /// <exception cref="ArgumentException">The <paramref name="value"/> contains an unpaired UTF-16 surrogate.</exception>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static explicit operator SfBareDisplayString(string value) => new(value);
        /// <summary>
        /// Implicitly converts an <see cref="SfBareDisplayString"/> to its <see cref="string"/> value.
        /// </summary>
        /// <param name="value">The bare item to convert.</param>
        /// <exception cref="ArgumentNullException">The <paramref name="value"/> is <see langword="null"/>.</exception>
        public static implicit operator string(SfBareDisplayString value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.Value;
        }
    }
}