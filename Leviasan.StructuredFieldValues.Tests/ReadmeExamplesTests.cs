using System;
using System.Collections.Generic;
using Xunit;

namespace Leviasan.StructuredFieldValues.Tests
{
    public sealed class ReadmeExamplesTests
    {
        [Fact]
        public void Parsing_Dictionary()
        {
            SfDictionary dict = StructuredFieldParser.ParseDictionary("a=1, b;x=2, c=(1 2)");
            SfItem a = (SfItem)dict["a"];
            long value = ((SfBareInteger)a.Value).Value;

            Assert.Equal(1L, value);
            Assert.Equal(3, dict.Count);
            Assert.Equal(2L, ((SfBareInteger)dict["b"].Parameters["x"]).Value);
            Assert.Equal(2, ((SfInnerList)dict["c"]).Count);
        }

        [Fact]
        public void Parsing_List()
        {
            SfList list = StructuredFieldParser.ParseList("1, \"two\", three;p=?0");

            Assert.Equal(3, list.Count);
            Assert.Equal("1, \"two\", three;p=?0", StructuredFieldSerializer.SerializeList(list));
        }

        [Fact]
        public void Parsing_Item()
        {
            SfItem item = StructuredFieldParser.ParseItem("5;units=\"kg\"");
            SfBareItem units = item.Parameters["units"];

            Assert.Equal("kg", ((SfBareString)units).Value);
        }

        [Fact]
        public void Parsing_InvalidInput_ThrowsFormatException() => Assert.Throws<FormatException>(() => StructuredFieldParser.ParseList("1, 2,"));

        [Fact]
        public void Parsing_JoinedHeaderLines()
        {
            SfList list = StructuredFieldParser.ParseList(string.Join(", ", "a, b", "c"));

            Assert.Equal(3, list.Count);
        }

        [Fact]
        public void InspectingValues()
        {
            SfDictionary dict = StructuredFieldParser.ParseDictionary("a=1, b;x=2, c=(1 2)");
            var lines = new List<string>();

            foreach (var (key, member) in dict)
            {
                switch (member)
                {
                    case SfItem { Value: SfBareInteger number }:
                        lines.Add($"{key} = {number.Value}");
                        break;
                    case SfInnerList inner:
                        lines.Add($"{key} is an inner list of {inner.Count} items");
                        break;
                }
            }

            Assert.Equal(["a = 1", "c is an inner list of 2 items"], lines);
            Assert.True(((SfBareBoolean)((SfItem)dict["b"]).Value).Value);
        }

        [Fact]
        public void InnerList_OfIntegers()
        {
            SfInnerList inner = (SfInnerList)StructuredFieldParser.ParseDictionary("c=(1 2)")["c"];

            Assert.Equal(1L, ((SfBareInteger)inner[0].Value).Value);
            Assert.Equal(2L, ((SfBareInteger)inner[1].Value).Value);
        }

        [Fact]
        public void InnerList_OfBooleans_IsWrittenExplicitly()
        {
            SfInnerList inner = (SfInnerList)StructuredFieldParser.ParseDictionary("c=(?1 ?0)")["c"];
            SfDictionary built = new([new("c", new SfInnerList([new SfBareBoolean(true), new SfBareBoolean(false)]))]);

            Assert.True(((SfBareBoolean)inner[0].Value).Value);
            Assert.False(((SfBareBoolean)inner[1].Value).Value);
            Assert.Equal("c=(?1 ?0)", StructuredFieldSerializer.SerializeDictionary(built));
        }

        [Fact]
        public void BuildingAndSerializing_Dictionary()
        {
            SfDictionary dict = new(
            [
                new("max-age", new SfBareInteger(3600)),
                new("public", new SfBareBoolean(true)),
                new("tags", new SfInnerList([new SfBareToken("a"), new SfBareToken("b")])),
            ]);

            Assert.Equal("max-age=3600, public, tags=(a b)", StructuredFieldSerializer.SerializeDictionary(dict));
        }

        [Fact]
        public void BuildingAndSerializing_Item() => Assert.Equal("42", StructuredFieldSerializer.SerializeItem(new SfBareInteger(42)));

        [Fact]
        public void BuildingAndSerializing_ItemWithParameters()
        {
            var now = DateTimeOffset.UtcNow;
            string item = StructuredFieldSerializer.SerializeItem(
                new SfItem(new SfBareDate(now), new SfParameters([new("src", new SfBareString("sensor"))])));

            Assert.Equal($"@{now.ToUnixTimeSeconds()};src=\"sensor\"", item);
        }

        [Fact]
        public void ValueConversions()
        {
            long value = new SfBareInteger(1);
            var number = (SfBareInteger)42L;
            SfBareBoolean flag = true;

            Assert.Equal(1L, value);
            Assert.Equal(42L, number.Value);
            Assert.True(flag.Value);
        }

        [Fact]
        public void EmptyDictionary_SerializesToNull()
        {
            SfDictionary empty = new();

            Assert.Null(StructuredFieldSerializer.SerializeDictionary(empty));
        }

        [Fact]
        public void EmptyList_SerializesToNull() => Assert.Null(StructuredFieldSerializer.SerializeList(new SfList([])));

        [Theory]
        [InlineData("42", SfBareItemKind.Integer)]
        [InlineData("4.5", SfBareItemKind.Decimal)]
        [InlineData("\"hello\"", SfBareItemKind.String)]
        [InlineData("foo/bar", SfBareItemKind.Token)]
        [InlineData(":aGVsbG8=:", SfBareItemKind.ByteSequence)]
        [InlineData("?1", SfBareItemKind.Boolean)]
        [InlineData("@1659578233", SfBareItemKind.Date)]
        [InlineData("%\"f%c3%bc\"", SfBareItemKind.DisplayString)]
        public void BareItemTypesTable_ExamplesRoundTrip(string input, SfBareItemKind kind)
        {
            SfItem item = StructuredFieldParser.ParseItem(input);

            Assert.Equal(kind, item.Value.Kind);
            Assert.Equal(input, StructuredFieldSerializer.SerializeItem(item));
        }

        [Fact]
        public void DisplayStringExample_DecodesToUnicode() => Assert.Equal("f\u00fc", ((SfBareDisplayString)StructuredFieldParser.ParseItem("%\"f%c3%bc\"").Value).Value);

        [Fact]
        public void Integer_Range()
        {
            Assert.Equal(999_999_999_999_999L, new SfBareInteger(999_999_999_999_999L).Value);
            Assert.ThrowsAny<ArgumentException>(() => new SfBareInteger(1_000_000_000_000_000L));
        }

        [Fact]
        public void Decimal_RoundsHalfToEven()
        {
            Assert.Equal(0.002m, new SfBareDecimal(0.0025m).Value);
            Assert.Equal(0.004m, new SfBareDecimal(0.0035m).Value);
            Assert.ThrowsAny<ArgumentException>(() => new SfBareDecimal(1_000_000_000_000m));
        }

        [Fact]
        public void Date_ToDateTimeOffset() => Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1659578233), new SfBareDate(1659578233).ToDateTimeOffset());

        [Fact]
        public void Token_ValidatedBySyntax()
        {
            Assert.True(StructuredFieldSyntax.IsValidToken("foo/bar"));
            Assert.False(StructuredFieldSyntax.IsValidToken("1foo"));
        }

        [Fact]
        public void Rule_InvalidKey_ThrowsArgumentException() => Assert.ThrowsAny<ArgumentException>(() => new SfDictionary([new("Bad", new SfBareInteger(1))]));

        [Fact]
        public void Rule_DuplicateKey_OverwritesInPlace() => Assert.Equal("a=3, b=2", StructuredFieldSerializer.SerializeDictionary(StructuredFieldParser.ParseDictionary("a=1, b=2, a=3")));

        [Fact]
        public void Rule_TrueOmitted() => Assert.Equal("a, b;p", StructuredFieldSerializer.SerializeDictionary(StructuredFieldParser.ParseDictionary("a=?1, b;p=?1")));

        [Fact]
        public void Rule_DecimalHasFractionalDigit() => Assert.Equal("1.0", StructuredFieldSerializer.SerializeItem(new SfBareDecimal(1m)));

        [Fact]
        public void Rule_Base64PaddingOptionalOnParse() => Assert.Equal(":aGVsbG8=:", StructuredFieldSerializer.SerializeItem(StructuredFieldParser.ParseItem(":aGVsbG8:")));

        [Theory]
        [InlineData("1,")]
        [InlineData("1 x")]
        [InlineData("\"abc")]
        [InlineData("(1 2")]
        [InlineData("%\"abc")]
        public void Rule_StrictParsing(string input) => Assert.Throws<FormatException>(() => StructuredFieldParser.ParseList(input));

        [Fact]
        public void Limitation_WhitespaceNotPreserved() => Assert.Equal("1, 2", StructuredFieldSerializer.SerializeList(StructuredFieldParser.ParseList("1 ,   2")));
    }
}