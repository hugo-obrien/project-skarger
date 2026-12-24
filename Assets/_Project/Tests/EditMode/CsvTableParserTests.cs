using System.Collections.Generic;
using NUnit.Framework;
using _Project.Scripts.Config;

namespace ProjectSkarger.Tests.EditMode
{
    public class CsvTableParserTests
    {
        [Test]
        public void Parse_ValidTable_ParsesQuotedValuesAndLineNumbers()
        {
            const string csv = "id,displayName,weight,stackable,maxStack,itemType,iconKey\n" +
                               "special_sword,\"Меч, \"\"Особый\"\"\",3.5,false,1,Weapon,item.special_sword.icon\n";
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(csv, "items.csv", errors);

            Assert.AreEqual(0, errors.Count);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(2, rows[0].Line);
            Assert.AreEqual("special_sword", rows[0].Value.id);
            Assert.AreEqual("Меч, \"Особый\"", rows[0].Value.displayName);
            Assert.AreEqual(3.5f, rows[0].Value.weight);
            Assert.IsFalse(rows[0].Value.stackable);
            Assert.AreEqual(1, rows[0].Value.maxStack);
            Assert.AreEqual("Weapon", rows[0].Value.itemType);
            Assert.AreEqual("item.special_sword.icon", rows[0].Value.iconKey);
        }

        [Test]
        public void Parse_InvalidNumber_ReportsLineAndField()
        {
            const string csv = "id,displayName,weight,stackable,maxStack,itemType\n" +
                               "potion,Potion,heavy,true,10,Consumable\n";
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(csv, "items.csv", errors);

            Assert.AreEqual(0, rows.Count);
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(2, errors[0].Line);
            Assert.AreEqual("weight", errors[0].Field);
            StringAssert.Contains("heavy", errors[0].Message);
        }

        [Test]
        public void Parse_UnknownColumn_ReportsHeaderError()
        {
            const string csv = "id,displayName,unknownColumn\n" +
                               "potion,Potion,value\n";
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(csv, "items.csv", errors);

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(1, errors[0].Line);
            Assert.AreEqual("unknownColumn", errors[0].Field);
            Assert.AreEqual(1, rows.Count);
        }

        [Test]
        public void Parse_WrongColumnCount_ReportsRowError()
        {
            const string csv = "id,displayName,weight\n" +
                               "potion,Potion\n";
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(csv, "items.csv", errors);

            Assert.AreEqual(0, rows.Count);
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(2, errors[0].Line);
            StringAssert.Contains("Expected", errors[0].Message);
        }

        [Test]
        public void Parse_UnterminatedQuote_ReportsError()
        {
            const string csv = "id,displayName\n" +
                               "potion,\"Broken\n";
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(csv, "items.csv", errors);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("Unterminated", errors[0].Message);
            Assert.AreEqual(0, rows.Count);
        }

        [Test]
        public void Parse_EmptyRowsCrlfAndTrimmedHeaders_AreHandled()
        {
            const string csv = "id , displayName \r\n" +
                               "\r\n" +
                               "potion,\" Пит \"\r\n" +
                               "\r\n";
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(csv, "items.csv", errors);

            Assert.AreEqual(0, errors.Count);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(3, rows[0].Line);
            Assert.AreEqual("potion", rows[0].Value.id);
            Assert.AreEqual(" Пит ", rows[0].Value.displayName);
        }

        [Test]
        public void Parse_DuplicateHeader_ReportsError()
        {
            const string csv = "id,id,displayName\n" +
                               "potion,potion,Potion\n";
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(csv, "items.csv", errors);

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(1, errors[0].Line);
            Assert.AreEqual("id", errors[0].Field);
            StringAssert.Contains("Duplicate", errors[0].Message);
            Assert.AreEqual(1, rows.Count);
        }

        [Test]
        public void Parse_NaNValue_IsRejected()
        {
            const string csv = "id,displayName,weight,stackable,maxStack,itemType\n" +
                               "potion,Potion,NaN,true,10,Consumable\n";
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(csv, "items.csv", errors);

            Assert.AreEqual(0, rows.Count);
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual("weight", errors[0].Field);
            StringAssert.Contains("finite", errors[0].Message);
        }

        [Test]
        public void Parse_EmptyText_ReturnsEmptyWithoutErrors()
        {
            var errors = new List<ConfigValidationError>();

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>("", "items.csv", errors);

            Assert.AreEqual(0, rows.Count);
            Assert.AreEqual(0, errors.Count);
        }
    }
}
