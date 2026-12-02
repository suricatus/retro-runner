using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RetroRunner.Localization;
using RetroRunner.Progression;
using RetroRunner.UI;
using UnityEngine;

namespace RetroRunner.Tests
{
    public class LocalizationTests
    {
        static readonly Regex Placeholder = new Regex(@"\{\d+\}");

        static LocTable RealTable()
        {
            var asset = Resources.Load<TextAsset>(Loc.ResourcePath);
            Assert.IsNotNull(asset, "Resources/" + Loc.ResourcePath + ".csv");
            return new LocTable(asset.text);
        }

        [Test]
        public void CsvParserHandlesQuotesCommasAndLineBreaks()
        {
            const string csv = "﻿key,a,b\r\nx,\"1,2\",\"ele disse \"\"oi\"\"\"\r\ny,\"linha1\nlinha2\",\r\n\r\n";
            var rows = CsvTable.Parse(csv);

            Assert.AreEqual(3, rows.Count);
            CollectionAssert.AreEqual(new[] { "key", "a", "b" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "x", "1,2", "ele disse \"oi\"" }, rows[1]);
            CollectionAssert.AreEqual(new[] { "y", "linha1\nlinha2", "" }, rows[2]);
        }

        [Test]
        public void TableSkipsCommentsAndFindsTexts()
        {
            var table = new LocTable("key,pt-BR,en\n# comentário\n\na,A,\nb,B,Bee\n");
            Assert.AreEqual(2, table.Count);
            Assert.IsTrue(table.TryGet("b", "en", out var value));
            Assert.AreEqual("Bee", value);
            Assert.IsFalse(table.TryGet("a", "en", out _), "texto vazio conta como ausente");
            Assert.IsFalse(table.TryGet("a", "fr", out _));
        }

        [Test]
        public void RealTableHasBothLanguagesAndNoDuplicates()
        {
            var table = RealTable();
            CollectionAssert.AreEqual(new[] { Loc.Portuguese, Loc.English }, table.Languages);
            CollectionAssert.IsEmpty(table.DuplicateKeys);
        }

        [Test]
        public void EveryKeyHasTextInEveryLanguage()
        {
            var table = RealTable();
            foreach (var key in table.Keys)
            {
                foreach (var language in table.Languages)
                    Assert.IsTrue(table.TryGet(key, language, out _), $"{key} sem texto em {language}");
            }
        }

        [Test]
        public void PlaceholdersMatchAcrossLanguages()
        {
            var table = RealTable();
            foreach (var key in table.Keys)
            {
                table.TryGet(key, Loc.Portuguese, out var pt);
                table.TryGet(key, Loc.English, out var en);
                var ptMarks = Placeholder.Matches(pt).Cast<Match>().Select(m => m.Value).OrderBy(v => v);
                var enMarks = Placeholder.Matches(en).Cast<Match>().Select(m => m.Value).OrderBy(v => v);
                CollectionAssert.AreEqual(ptMarks.ToList(), enMarks.ToList(), key);
            }
        }

        [Test]
        public void KeysUsedByTheInterfaceExist()
        {
            var table = RealTable();
            var keys = typeof(UiText).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue())
                .ToList();

            Assert.Greater(keys.Count, 10);
            keys.Add(Loc.GroupSeparatorKey);
            foreach (var key in keys)
                Assert.IsTrue(table.HasKey(key), key);
        }

        [Test]
        public void KeysUsedByTheCatalogExist()
        {
            var table = RealTable();
            var keys = new List<string>();
            foreach (var car in CarCatalog.Cars)
                keys.AddRange(new[] { car.NameKey, car.ArchetypeKey, car.ArchetypeDescriptionKey });
            foreach (var paint in CarCatalog.Paints)
                keys.Add(paint.NameKey);
            foreach (var item in ItemCatalog.Items)
                keys.AddRange(new[] { item.NameKey, ItemCatalog.SlotNameKey(item.Slot) });
            foreach (var mode in TimeOfDayModes.All)
                keys.Add(TimeOfDayModes.NameKey(mode));

            foreach (var key in keys)
                Assert.IsTrue(table.HasKey(key), key);
        }

        [Test]
        public void NumbersUseTheLanguageThousandsSeparator()
        {
            Assert.AreEqual("1.234.567", Loc.FormatNumber(1234567.9, "."));
            Assert.AreEqual("1,000", Loc.FormatNumber(1000, ","));
            Assert.AreEqual("999", Loc.FormatNumber(999.99, "."));
            Assert.AreEqual("0", Loc.FormatNumber(double.NaN, "."));
            Assert.AreEqual("-1.234", Loc.FormatNumber(-1234, "."));

            var table = RealTable();
            Assert.IsTrue(table.TryGet(Loc.GroupSeparatorKey, Loc.Portuguese, out var pt));
            Assert.IsTrue(table.TryGet(Loc.GroupSeparatorKey, Loc.English, out var en));
            Assert.AreEqual(".", pt);
            Assert.AreEqual(",", en);
        }

        [Test]
        public void ResolvePicksTheRequestedOrTheSystemLanguage()
        {
            var table = RealTable();
            Assert.AreEqual(Loc.English, Loc.Resolve(Loc.English, SystemLanguage.Portuguese, table));
            Assert.AreEqual(Loc.Portuguese, Loc.Resolve("", SystemLanguage.Portuguese, table));
            Assert.AreEqual(Loc.English, Loc.Resolve("", SystemLanguage.German, table));
            Assert.AreEqual(Loc.English, Loc.Resolve("xx", SystemLanguage.English, table));
        }

        [Test]
        public void MissingTextFallsBackToPortugueseThenToAMarker()
        {
            try
            {
                Loc.Use(new LocTable("key,pt-BR,en\na,A-pt,\nb,B-pt,B-en\nf,{0} pts,{0} points\n"), Loc.English);
                Assert.AreEqual(Loc.English, Loc.Current);
                Assert.AreEqual("A-pt", Loc.Get("a"));
                Assert.AreEqual("B-en", Loc.Get("b"));
                Assert.AreEqual("#zz", Loc.Get("zz"));
                Assert.AreEqual("12 points", Loc.Format("f", 12));
            }
            finally
            {
                Loc.Use(RealTable());
            }
        }
    }
}
