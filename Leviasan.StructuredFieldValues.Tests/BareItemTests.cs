using System;
using System.Collections;
using Xunit;

namespace Leviasan.StructuredFieldValues.Tests
{
    public sealed class BareItemTests
    {
        [Theory]
        [InlineData(999_999_999_999_999L)]
        [InlineData(-999_999_999_999_999L)]
        [InlineData(0L)]
        public void Integer_InRange_Succeeds(long value) => Assert.Equal(value, new SfBareInteger(value).Value);

        [Theory]
        [InlineData(1_000_000_000_000_000L)]
        [InlineData(-1_000_000_000_000_000L)]
        public void Integer_OutOfRange_Throws(long value) => Assert.Throws<ArgumentOutOfRangeException>(() => new SfBareInteger(value));

        [Theory]
        [InlineData("1.0005", "1.0")]
        [InlineData("1.0015", "1.002")]
        [InlineData("1.0025", "1.002")]
        [InlineData("1.5", "1.5")]
        [InlineData("-1.5", "-1.5")]
        [InlineData("-0.0", "0.0")]
        [InlineData("-0.000", "0.0")]
        [InlineData("-0.0001", "0.0")]
        [InlineData("-0.0005", "0.0")]
        [InlineData("-0.0015", "-0.002")]
        public void Decimal_RoundsHalfToEven(string input, string expected)
            => Assert.Equal(expected, new SfBareDecimal(decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture)).ToString());

        [Theory]
        [InlineData("\\uD800")]
        [InlineData("\\uDC00")]
        [InlineData("a\\uD83D")]
        [InlineData("\\uD83Da")]
        [InlineData("\\uDE00\\uD83D")]
        [InlineData("\\uD83D\\uD83D\\uDE00")]
        public void DisplayString_UnpairedSurrogate_Throws(string escaped)
        {
            // The value is passed escaped, because a string with an unpaired surrogate cannot be an attribute argument
            string value = System.Text.RegularExpressions.Regex.Unescape(escaped);
            ArgumentException error = Assert.Throws<ArgumentException>(() => new SfBareDisplayString(value));
            Assert.Equal("value", error.ParamName);
            _ = Assert.Throws<ArgumentException>(() => (SfBareDisplayString)value);
        }

        [Fact]
        public void DisplayString_SurrogatePair_IsEncodedAsOneScalarValue()
        {
            Assert.Equal("%\"%f0%9f%98%80\"", new SfBareDisplayString("\uD83D\uDE00").ToString());
            Assert.Equal("%\"a%f0%9f%98%80b%f0%9f%98%80\"", new SfBareDisplayString("a\uD83D\uDE00b\uD83D\uDE00").ToString());
            Assert.Equal("%\"%ef%bf%bd\"", new SfBareDisplayString("\uFFFD").ToString());
            Assert.Equal("\uD83D\uDE00", ((SfBareDisplayString)StructuredFieldParser.ParseItem("%\"%f0%9f%98%80\"").Value).Value);
        }

        [Fact]
        public void Date_FromDateTimeOffset_RoundsDown()
        {
            DateTimeOffset epoch = DateTimeOffset.UnixEpoch;
            Assert.Equal(1L, new SfBareDate(epoch.AddSeconds(1.9)).Value);
            Assert.Equal(0L, new SfBareDate(epoch.AddSeconds(0.5)).Value);
            Assert.Equal(-1L, new SfBareDate(epoch.AddSeconds(-0.5)).Value);
            Assert.Equal(-2L, new SfBareDate(epoch.AddSeconds(-1.5)).Value);
            Assert.Equal(-1L, ((SfBareDate)epoch.AddSeconds(-0.5)).Value);
        }

        [Fact]
        public void Decimal_IntegerComponentTooLarge_Throws() => Assert.Throws<ArgumentOutOfRangeException>(() => new SfBareDecimal(1_000_000_000_000M));

        [Fact]
        public void Decimal_RoundingModeEqualityHash()
        {
            Assert.Equal(1.003m, new SfBareDecimal(1.0025m, MidpointRounding.AwayFromZero).Value);
            Assert.Equal(1.002m, new SfBareDecimal(1.0025m).Value);
            Assert.Equal(new SfBareDecimal(1.5m), new SfBareDecimal(1.50m));
            Assert.NotEqual(new SfBareDecimal(1.5m), new SfBareDecimal(1.6m));
            Assert.Equal(new SfBareDecimal(1.5m).GetHashCode(), new SfBareDecimal(1.5m).GetHashCode());
            Assert.False(new SfBareDecimal(1m).Equals(null));
            _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SfBareDecimal(-1_000_000_000_000m));
        }

        [Fact]
        public void String_NonPrintable_Throws()
        {
            _ = Assert.Throws<ArgumentException>(() => new SfBareString("a\tb"));
            _ = Assert.Throws<ArgumentException>(() => new SfBareString("é"));
        }

        [Fact]
        public void String_ToString_EscapesQuoteAndBackslash() => Assert.Equal("\"a\\\"b\\\\c\"", new SfBareString("a\"b\\c").ToString());

        [Theory]
        [InlineData("foo123/456", true)]
        [InlineData("*foo", true)]
        [InlineData("a:b", true)]
        [InlineData("", false)]
        [InlineData("1abc", false)]
        [InlineData("a b", false)]
        [InlineData("a\"b", false)]
        public void Token_Validation(string value, bool valid)
        {
            Assert.Equal(valid, StructuredFieldSyntax.IsValidToken(value));
            if (!valid)
            {
                _ = Assert.Throws<ArgumentException>(() => new SfBareToken(value));
            }
        }

        [Fact]
        public void ByteSequence_ToString_IsBase64InColons() => Assert.Equal(":aGVsbG8=:", new SfBareByteSequence("hello"u8.ToArray()).ToString());

        [Fact]
        public void ByteSequence_Equality_ByContent()
        {
            Assert.Equal(new SfBareByteSequence([1, 2, 3]), new SfBareByteSequence([1, 2, 3]));
            Assert.NotEqual(new SfBareByteSequence([1, 2, 3]), new SfBareByteSequence([1, 2]));
        }

        [Fact]
        public void ByteSequence_HashAndNull()
        {
            Assert.Equal(new SfBareByteSequence([1, 2]).GetHashCode(), new SfBareByteSequence([1, 2]).GetHashCode());
            _ = Assert.Throws<ArgumentNullException>(() => new SfBareByteSequence(null!));
            Assert.False(new SfBareByteSequence([1]).Equals(null));
            Assert.False(new SfBareByteSequence([1]).Equals(new SfBareBoolean(true)));
        }

        [Fact]
        public void Boolean_ToString()
        {
            Assert.Equal("?1", new SfBareBoolean(true).ToString());
            Assert.Equal("?0", new SfBareBoolean(false).ToString());
        }

        [Fact]
        public void Date_EqualityAndHash()
        {
            Assert.Equal(new SfBareDate(5), new SfBareDate(5));
            Assert.NotEqual(new SfBareDate(5), new SfBareDate(6));
            Assert.Equal(new SfBareDate(5).GetHashCode(), new SfBareDate(5).GetHashCode());
            Assert.False(new SfBareDate(5).Equals(null));
        }

        [Fact]
        public void Date_Range()
        {
            Assert.Equal(SfBareInteger.MaxInteger, new SfBareDate(SfBareInteger.MaxInteger).Value);
            _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SfBareDate(SfBareInteger.MaxInteger + 1));
            _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SfBareDate(SfBareInteger.MinInteger - 1));
            _ = Assert.Throws<InvalidOperationException>(() => new SfBareDate(SfBareInteger.MaxInteger).ToDateTimeOffset());
            _ = Assert.Throws<InvalidOperationException>(() => new SfBareDate(SfBareInteger.MinInteger).ToDateTimeOffset());
        }

        [Fact]
        public void Date_RoundTripsDateTimeOffset()
        {
            SfBareDate date = new(DateTimeOffset.FromUnixTimeSeconds(1659578233));
            Assert.Equal(1659578233, date.Value);
            Assert.Equal("@1659578233", date.ToString());
            Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1659578233), date.ToDateTimeOffset());
        }

        [Fact]
        public void DisplayString_ToString_PercentEncodes()
        {
            Assert.Equal("%\"f%c3%bc%c3%bc\"", new SfBareDisplayString("füü").ToString());
            Assert.Equal("%\"a%25b%22c\"", new SfBareDisplayString("a%b\"c").ToString());
        }

        [Fact]
        public void DifferentKinds_AreNotEqual()
        {
            Assert.NotEqual<SfBareItem>(new SfBareString("a"), new SfBareToken("a"));
            Assert.NotEqual<SfBareItem>(new SfBareInteger(1), new SfBareDate(1));
            Assert.True(new SfBareInteger(1) == new SfBareInteger(1));
            Assert.True(new SfBareInteger(1) != new SfBareInteger(2));
            Assert.Equal(new SfBareString("x").GetHashCode(), new SfBareString("x").GetHashCode());
        }

        [Fact]
        public void EqualityOperators_WithNullOperands()
        {
            SfBareItem? none = null;
            SfBareItem item = new SfBareInteger(1);
            Assert.True(none == null);
            Assert.False(none != null);
            Assert.False(none == item);
            Assert.True(none != item);
            Assert.False(item == none);
            Assert.True(item != none);
        }

        [Fact]
        public void Kind_IsReported()
        {
            Assert.Equal(SfBareItemKind.Integer, new SfBareInteger(1).Kind);
            Assert.Equal(SfBareItemKind.Decimal, new SfBareDecimal(1.5m).Kind);
            Assert.Equal(SfBareItemKind.String, new SfBareString("a").Kind);
            Assert.Equal(SfBareItemKind.Token, new SfBareToken("a").Kind);
            Assert.Equal(SfBareItemKind.ByteSequence, new SfBareByteSequence([]).Kind);
            Assert.Equal(SfBareItemKind.Boolean, new SfBareBoolean(true).Kind);
            Assert.Equal(SfBareItemKind.Date, new SfBareDate(0).Kind);
            Assert.Equal(SfBareItemKind.DisplayString, new SfBareDisplayString("a").Kind);
        }

        [Fact]
        public void EqualityAcrossTypes_AndNull()
        {
            SfBareItem[] items =
            [
                new SfBareInteger(1), new SfBareDecimal(1m), new SfBareString("a"), new SfBareToken("a"),
                new SfBareByteSequence([1]), new SfBareBoolean(true), new SfBareDate(1), new SfBareDisplayString("a"),
            ];
            foreach (SfBareItem a in items)
            {
                Assert.NotNull(a);
                Assert.False(a.Equals((object?)null));
                Assert.False(a.Equals("text"));
                Assert.True(a.Equals((object)a));
                foreach (SfBareItem b in items)
                {
                    if (!ReferenceEquals(a, b))
                    {
                        Assert.NotEqual(a, b);
                    }
                }
            }
        }

        [Fact]
        public void Equality_SameKindDifferentValue()
        {
            Assert.NotEqual<SfBareItem>(new SfBareString("a"), new SfBareString("b"));
            Assert.NotEqual<SfBareItem>(new SfBareToken("a"), new SfBareToken("b"));
            Assert.NotEqual<SfBareItem>(new SfBareBoolean(true), new SfBareBoolean(false));
            Assert.NotEqual<SfBareItem>(new SfBareDisplayString("a"), new SfBareDisplayString("b"));
            Assert.Equal<SfBareItem>(new SfBareToken("a"), new SfBareToken("a"));
            Assert.Equal<SfBareItem>(new SfBareDisplayString("a"), new SfBareDisplayString("a"));
            Assert.Equal(new SfBareBoolean(true).GetHashCode(), new SfBareBoolean(true).GetHashCode());
            Assert.Equal(new SfBareToken("a").GetHashCode(), new SfBareToken("a").GetHashCode());
            Assert.Equal(new SfBareDisplayString("a").GetHashCode(), new SfBareDisplayString("a").GetHashCode());
            Assert.Equal(new SfBareInteger(3).GetHashCode(), new SfBareInteger(3).GetHashCode());
        }

        [Fact]
        public void NullArguments_Throw()
        {
            _ = Assert.Throws<ArgumentNullException>(() => new SfBareString(null!));
            _ = Assert.Throws<ArgumentNullException>(() => new SfBareToken(null!));
            _ = Assert.Throws<ArgumentNullException>(() => new SfBareDisplayString(null!));
            _ = Assert.Throws<ArgumentNullException>(() => new SfList(null!));
            _ = Assert.Throws<ArgumentNullException>(() => new SfInnerList(null!));
            _ = Assert.Throws<ArgumentNullException>(() => new SfDictionary(null!));
            _ = Assert.Throws<ArgumentNullException>(() => new SfParameters(null!));
        }

        [Fact]
        public void NullElements_Throw()
        {
            Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => new SfItem(null!)).ParamName);
            Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => new SfItem(null!, new SfParameters())).ParamName);
            Assert.Equal("members", Assert.Throws<ArgumentException>(() => new SfList([new SfItem(new SfBareInteger(1)), null!])).ParamName);
            Assert.Equal("items", Assert.Throws<ArgumentException>(() => new SfInnerList([null!, new SfItem(new SfBareInteger(1))])).ParamName);
        }

        [Fact]
        public void ListAndInnerList_NonGenericEnumeration_AndIndexErrors()
        {
            SfList list = new([new SfItem(new SfBareInteger(1))]);
            SfInnerList inner = new([new SfItem(new SfBareInteger(1))]);
            foreach (object _ in (IEnumerable)list) { }
            foreach (object _ in (IEnumerable)inner) { }
            _ = Assert.Throws<ArgumentOutOfRangeException>(() => list[1]);
            _ = Assert.Throws<ArgumentOutOfRangeException>(() => inner[1]);
            Assert.Empty(SfList.Empty);
        }
    }
}