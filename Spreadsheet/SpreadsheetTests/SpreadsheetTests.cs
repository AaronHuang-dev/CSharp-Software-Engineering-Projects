// <copyright file="SpreadsheetTests.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang </authors>
// <date> 2026-10-05 </date>

namespace SpreadsheetTests;

using System.Diagnostics;
using System.Text.Json;
using Spreadsheets;
using Formula;

/// <summary>
///   Unit tests for the <see cref="Spreadsheet"/> class.
///   <para>
///     Tests run in parallel (see MSTestSettings.cs), so every test that touches
///     the file system uses its own file name in the current directory.
///   </para>
/// </summary>
[TestClass]
public class SpreadsheetTests
{
    // ---------------------------------------------------------------
    // Constructors
    // ---------------------------------------------------------------

    [TestMethod]
    public void Constructor_Default_IsEmptyAndUnchanged()
    {
        Spreadsheet sheet = new();

        Assert.IsEmpty(sheet.GetNamesOfAllNonemptyCells());
        Assert.IsFalse(sheet.Changed);
    }

    // ---------------------------------------------------------------
    // GetNamesOfAllNonemptyCells
    // ---------------------------------------------------------------

    [TestMethod]
    public void GetNamesOfAllNonemptyCells_AfterSettingCells_ContainsAllOfThem()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "5");
        sheet.SetContentsOfCell("B1", "hello");
        sheet.SetContentsOfCell("c1", "=A1+1");

        ISet<string> names = sheet.GetNamesOfAllNonemptyCells();

        CollectionAssert.AreEquivalent(new[] { "A1", "B1", "C1" }, names.ToList());
    }

    [TestMethod]
    public void GetNamesOfAllNonemptyCells_ReturnedSetIsIndependentCopy()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");

        ISet<string> names = sheet.GetNamesOfAllNonemptyCells();
        names.Add("Z9");

        // Mutating the returned set must not affect the spreadsheet's own state.
        CollectionAssert.DoesNotContain(sheet.GetNamesOfAllNonemptyCells().ToList(), "Z9");
    }

    [TestMethod]
    public void GetNamesOfAllNonemptyCells_SettingBackToEmpty_RemovesCell()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "not empty");
        sheet.SetContentsOfCell("A1", string.Empty);

        Assert.IsEmpty(sheet.GetNamesOfAllNonemptyCells());
    }

    // ---------------------------------------------------------------
    // GetCellContents
    // ---------------------------------------------------------------

    [TestMethod]
    public void GetCellContents_EmptyCell_ReturnsEmptyString()
    {
        Spreadsheet sheet = new();

        Assert.AreEqual(string.Empty, sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void GetCellContents_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.GetCellContents("1A"));
    }

    [TestMethod]
    public void GetCellContents_NameIsCaseInsensitive()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("a1", "9");

        Assert.AreEqual(9.0, sheet.GetCellContents("A1"));
    }

    // ---------------------------------------------------------------
    // SetContentsOfCell: deciding what kind of contents a string is
    // ---------------------------------------------------------------

    [TestMethod]
    public void SetContentsOfCell_NumberString_StoresDouble()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "17.5");

        Assert.AreEqual(17.5, sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void SetContentsOfCell_ScientificNotation_StoresDouble()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "2e3");

        Assert.AreEqual(2000.0, sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void SetContentsOfCell_PlainText_StoresString()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "hello world");

        Assert.AreEqual("hello world", sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void SetContentsOfCell_TextWithEqualsInMiddle_StoresString()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "x=1");

        Assert.AreEqual("x=1", sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void SetContentsOfCell_LeadingEquals_StoresFormula()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "=b1 + 2");

        Assert.AreEqual(new Formula("B1+2"), sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void SetContentsOfCell_InvalidFormula_ThrowsAndLeavesCellUnchanged()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "5");

        Assert.ThrowsExactly<FormulaFormatException>(() => sheet.SetContentsOfCell("A1", "=1+"));
        Assert.AreEqual(5.0, sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void SetContentsOfCell_NullContent_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<ArgumentNullException>(() => sheet.SetContentsOfCell("A1", null!));
    }

    // ---------------------------------------------------------------
    // SetContentsOfCell: invalid names
    // ---------------------------------------------------------------

    [TestMethod]
    public void SetContentsOfCell_Number_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.SetContentsOfCell("5A", "1"));
    }

    [TestMethod]
    public void SetContentsOfCell_Text_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.SetContentsOfCell("!!", "text"));
    }

    [TestMethod]
    public void SetContentsOfCell_Formula_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.SetContentsOfCell(string.Empty, "=1+1"));
    }

    [TestMethod]
    public void SetContentsOfCell_NullName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.SetContentsOfCell(null!, "1"));
    }

    // ---------------------------------------------------------------
    // SetContentsOfCell: recalculation-order return value
    // ---------------------------------------------------------------

    [TestMethod]
    public void SetContentsOfCell_NoDependents_ReturnsOnlyItself()
    {
        Spreadsheet sheet = new();

        IList<string> result = sheet.SetContentsOfCell("a1", "5");

        CollectionAssert.AreEqual(new[] { "A1" }, result.ToList());
    }

    [TestMethod]
    public void SetContentsOfCell_ChainedFormulas_ReturnsValidRecalculationOrder()
    {
        // A1 = 5, B1 = A1 + 2, C1 = A1 + B1, D1 = A1 * 7
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "5");
        sheet.SetContentsOfCell("B1", "=A1+2");
        sheet.SetContentsOfCell("C1", "=A1+B1");
        sheet.SetContentsOfCell("D1", "=A1*7");

        IList<string> result = sheet.SetContentsOfCell("A1", "6");

        Assert.HasCount(4, result);
        Assert.AreEqual("A1", result[0]);
        Assert.IsLessThan(result.IndexOf("C1"), result.IndexOf("B1"));
        CollectionAssert.AreEquivalent(new[] { "A1", "B1", "C1", "D1" }, result.ToList());
    }

    [TestMethod]
    public void SetContentsOfCell_OverwritingFormulaWithNumber_RemovesOldDependency()
    {
        // B1 depends on A1; after B1 is overwritten with a plain number, changing
        // A1 should no longer trigger a recalculation of B1.
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("B1", "100");

        IList<string> result = sheet.SetContentsOfCell("A1", "2");

        CollectionAssert.AreEqual(new[] { "A1" }, result.ToList());
    }

    [TestMethod]
    public void SetContentsOfCell_OverwritingFormulaWithText_RemovesOldDependency()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        sheet.SetContentsOfCell("B1", "words");

        IList<string> result = sheet.SetContentsOfCell("A1", "2");

        CollectionAssert.AreEqual(new[] { "A1" }, result.ToList());
    }

    // ---------------------------------------------------------------
    // Circular dependencies
    // ---------------------------------------------------------------

    [TestMethod]
    public void SetContentsOfCell_DirectSelfReference_ThrowsCircularException()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<CircularException>(() => sheet.SetContentsOfCell("A1", "=A1+1"));
    }

    [TestMethod]
    public void SetContentsOfCell_IndirectCircularReference_ThrowsCircularException()
    {
        // A1 -> B1 -> C1 -> A1
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "=B1+1");
        sheet.SetContentsOfCell("B1", "=C1+1");

        Assert.ThrowsExactly<CircularException>(() => sheet.SetContentsOfCell("C1", "=A1+1"));
    }

    [TestMethod]
    public void SetContentsOfCell_CircularReference_LeavesSpreadsheetUnchanged()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "5");
        sheet.SetContentsOfCell("B1", "=A1+1");

        // This would create A1 -> B1 -> A1; must be rejected.
        Assert.ThrowsExactly<CircularException>(() => sheet.SetContentsOfCell("A1", "=B1+1"));

        // A1 must still hold its original number and value, not the rejected formula.
        Assert.AreEqual(5.0, sheet.GetCellContents("A1"));
        Assert.AreEqual(5.0, sheet.GetCellValue("A1"));
        Assert.AreEqual(6.0, sheet.GetCellValue("B1"));

        // The dependency graph must still be intact: changing A1 (as a number)
        // must still cause B1 to be recalculated.
        IList<string> result = sheet.SetContentsOfCell("A1", "6");
        CollectionAssert.AreEquivalent(new[] { "A1", "B1" }, result.ToList());
        Assert.AreEqual(7.0, sheet.GetCellValue("B1"));
    }

    // ---------------------------------------------------------------
    // GetCellValue and the indexer
    // ---------------------------------------------------------------

    [TestMethod]
    public void GetCellValue_EmptyCell_ReturnsEmptyString()
    {
        Spreadsheet sheet = new();

        Assert.AreEqual(string.Empty, sheet.GetCellValue("A1"));
    }

    [TestMethod]
    public void GetCellValue_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.GetCellValue("A"));
    }

    [TestMethod]
    public void GetCellValue_Number_ReturnsDouble()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "3.5");

        Assert.AreEqual(3.5, sheet.GetCellValue("A1"));
    }

    [TestMethod]
    public void GetCellValue_Text_ReturnsString()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "hi");

        Assert.AreEqual("hi", sheet.GetCellValue("a1"));
    }

    [TestMethod]
    public void GetCellValue_Formula_ReturnsEvaluatedDouble()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "5");
        sheet.SetContentsOfCell("B1", "=A1*2+1");

        Assert.AreEqual(11.0, sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void GetCellValue_FormulaDefinedBeforeItsVariable_UpdatesWhenVariableIsSet()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");
        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));

        sheet.SetContentsOfCell("A1", "1");

        Assert.AreEqual(2.0, sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void GetCellValue_FormulaReferencingEmptyCell_ReturnsFormulaError()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("B1", "=A1+1");

        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void GetCellValue_FormulaReferencingText_ReturnsFormulaError()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "text");
        sheet.SetContentsOfCell("B1", "=A1+1");

        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void GetCellValue_FormulaReferencingFormulaError_ReturnsFormulaError()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "=1/0");
        sheet.SetContentsOfCell("B1", "=A1+1");

        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("A1"));
        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void GetCellValue_ChangingDependee_RecalculatesWholeChain()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");
        sheet.SetContentsOfCell("B1", "=A1*2");
        sheet.SetContentsOfCell("C1", "=B1+A1");

        sheet.SetContentsOfCell("A1", "10");

        Assert.AreEqual(20.0, sheet.GetCellValue("B1"));
        Assert.AreEqual(30.0, sheet.GetCellValue("C1"));
    }

    [TestMethod]
    public void GetCellValue_DependeeBecomesEmpty_DependentBecomesFormulaError()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");
        sheet.SetContentsOfCell("B1", "=A1*2");

        sheet.SetContentsOfCell("A1", string.Empty);

        Assert.AreEqual(string.Empty, sheet.GetCellValue("A1"));
        Assert.IsInstanceOfType<FormulaError>(sheet.GetCellValue("B1"));
    }

    [TestMethod]
    public void Indexer_ReturnsSameAsGetCellValue()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "4");
        sheet.SetContentsOfCell("B1", "=A1*A1");

        Assert.AreEqual(16.0, sheet["B1"]);
        Assert.AreEqual(string.Empty, sheet["Z99"]);
    }

    [TestMethod]
    public void Indexer_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet["1"]);
    }

    // ---------------------------------------------------------------
    // Changed
    // ---------------------------------------------------------------

    [TestMethod]
    public void Changed_AfterSuccessfulSet_IsTrue()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");

        Assert.IsTrue(sheet.Changed);
    }

    [TestMethod]
    public void Changed_AfterFailedSets_StaysFalse()
    {
        Spreadsheet sheet = new();

        Assert.ThrowsExactly<InvalidNameException>(() => sheet.SetContentsOfCell("1A", "1"));
        Assert.ThrowsExactly<FormulaFormatException>(() => sheet.SetContentsOfCell("A1", "=+"));
        Assert.ThrowsExactly<CircularException>(() => sheet.SetContentsOfCell("A1", "=A1"));

        Assert.IsFalse(sheet.Changed);
    }

    [TestMethod]
    public void Changed_AfterSave_IsFalseUntilNextChange()
    {
        string file = $"{nameof(Changed_AfterSave_IsFalseUntilNextChange)}.json";
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");

        sheet.Save(file);
        Assert.IsFalse(sheet.Changed);

        sheet.SetContentsOfCell("A2", "2");
        Assert.IsTrue(sheet.Changed);
    }

    [TestMethod]
    public void Changed_AfterFailedSave_StaysTrue()
    {
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => sheet.Save("/some/nonsense/path.txt"));
        Assert.IsTrue(sheet.Changed);
    }

    // ---------------------------------------------------------------
    // Save
    // ---------------------------------------------------------------

    [TestMethod]
    public void Save_WritesSpecifiedJsonFormat()
    {
        string file = $"{nameof(Save_WritesSpecifiedJsonFormat)}.json";
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "5.0");
        sheet.SetContentsOfCell("B3", "=a1 + 2");
        sheet.SetContentsOfCell("C4", "hello");

        sheet.Save(file);

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file));
        JsonElement root = doc.RootElement;

        // The only top-level property is "Cells".
        Assert.HasCount(1, root.EnumerateObject().ToList());
        JsonElement saved = root.GetProperty("Cells");
        Assert.HasCount(3, saved.EnumerateObject().ToList());
        Assert.AreEqual("5", saved.GetProperty("A1").GetProperty("StringForm").GetString());
        Assert.AreEqual("=A1+2", saved.GetProperty("B3").GetProperty("StringForm").GetString());
        Assert.AreEqual("hello", saved.GetProperty("C4").GetProperty("StringForm").GetString());
    }

    [TestMethod]
    public void Save_EmptySpreadsheet_WritesEmptyCellsObject()
    {
        string file = $"{nameof(Save_EmptySpreadsheet_WritesEmptyCellsObject)}.json";
        Spreadsheet sheet = new();

        sheet.Save(file);

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file));
        Assert.IsEmpty(doc.RootElement.GetProperty("Cells").EnumerateObject().ToList());
    }

    [TestMethod]
    public void Save_ExistingFile_IsOverwritten()
    {
        string file = $"{nameof(Save_ExistingFile_IsOverwritten)}.json";
        File.WriteAllText(file, "old junk that is not json");
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");

        sheet.Save(file);

        Spreadsheet loaded = new(file);
        Assert.AreEqual(1.0, loaded.GetCellContents("A1"));
    }

    [TestMethod]
    public void Save_InvalidPath_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => sheet.Save("/some/nonsense/path.txt"));
    }

    // ---------------------------------------------------------------
    // Load (file constructor)
    // ---------------------------------------------------------------

    [TestMethod]
    public void Load_RoundTrip_RestoresContentsAndValues()
    {
        string file = $"{nameof(Load_RoundTrip_RestoresContentsAndValues)}.json";
        Spreadsheet original = new();
        original.SetContentsOfCell("A1", "5");
        original.SetContentsOfCell("B3", "=A1+2");
        original.SetContentsOfCell("C4", "hello");
        original.Save(file);

        Spreadsheet loaded = new(file);

        CollectionAssert.AreEquivalent(new[] { "A1", "B3", "C4" }, loaded.GetNamesOfAllNonemptyCells().ToList());
        Assert.AreEqual(5.0, loaded.GetCellContents("A1"));
        Assert.AreEqual(new Formula("A1+2"), loaded.GetCellContents("B3"));
        Assert.AreEqual("hello", loaded.GetCellContents("C4"));
        Assert.AreEqual(7.0, loaded.GetCellValue("B3"));
        Assert.IsFalse(loaded.Changed);
    }

    [TestMethod]
    public void Load_HandWrittenJson_FormulaBeforeItsVariable_ComputesValues()
    {
        string file = $"{nameof(Load_HandWrittenJson_FormulaBeforeItsVariable_ComputesValues)}.json";
        string json = """
            {
              "Cells": {
                "C1": { "StringForm": "=B1*2" },
                "B1": { "StringForm": "=A1+1" },
                "A1": { "StringForm": "4" }
              }
            }
            """;
        File.WriteAllText(file, json);

        Spreadsheet loaded = new(file);

        Assert.AreEqual(5.0, loaded.GetCellValue("B1"));
        Assert.AreEqual(10.0, loaded.GetCellValue("C1"));
    }

    [TestMethod]
    public void Load_EmptyCellsObject_GivesEmptySpreadsheet()
    {
        string file = $"{nameof(Load_EmptyCellsObject_GivesEmptySpreadsheet)}.json";
        File.WriteAllText(file, """{ "Cells" : {} }""");

        Spreadsheet loaded = new(file);

        Assert.IsEmpty(loaded.GetNamesOfAllNonemptyCells());
        Assert.IsFalse(loaded.Changed);
    }

    [TestMethod]
    public void Load_MissingFile_Throws()
    {
        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet("/some/nonsense/missing.json"));
    }

    [TestMethod]
    public void Load_MalformedJson_Throws()
    {
        string file = $"{nameof(Load_MalformedJson_Throws)}.json";
        File.WriteAllText(file, "{ this is not json");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    [TestMethod]
    public void Load_JsonNull_Throws()
    {
        string file = $"{nameof(Load_JsonNull_Throws)}.json";
        File.WriteAllText(file, "null");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    [TestMethod]
    public void Load_MissingCellsProperty_Throws()
    {
        string file = $"{nameof(Load_MissingCellsProperty_Throws)}.json";
        File.WriteAllText(file, "{}");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    [TestMethod]
    public void Load_NullCell_Throws()
    {
        string file = $"{nameof(Load_NullCell_Throws)}.json";
        File.WriteAllText(file, """{ "Cells": { "A1": null } }""");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    [TestMethod]
    public void Load_CellWithoutStringForm_Throws()
    {
        string file = $"{nameof(Load_CellWithoutStringForm_Throws)}.json";
        File.WriteAllText(file, """{ "Cells": { "A1": { } } }""");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    [TestMethod]
    public void Load_InvalidCellName_Throws()
    {
        string file = $"{nameof(Load_InvalidCellName_Throws)}.json";
        File.WriteAllText(file, """{ "Cells": { "1A": { "StringForm": "5" } } }""");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    [TestMethod]
    public void Load_InvalidFormula_Throws()
    {
        string file = $"{nameof(Load_InvalidFormula_Throws)}.json";
        File.WriteAllText(file, """{ "Cells": { "A1": { "StringForm": "=1++" } } }""");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    [TestMethod]
    public void Load_CircularDependency_Throws()
    {
        string file = $"{nameof(Load_CircularDependency_Throws)}.json";
        File.WriteAllText(file, """{ "Cells": { "A1": { "StringForm": "=B1" }, "B1": { "StringForm": "=A1" } } }""");

        Assert.ThrowsExactly<SpreadsheetReadWriteException>(() => new Spreadsheet(file));
    }

    // ---------------------------------------------------------------
    // Stress tests
    // ---------------------------------------------------------------

    [TestMethod]
    public void Stress_LongDependencyChain_RecalculatesQuickly()
    {
        // A1 = 1, A2 = A1 + 1, ..., A1000 = A999 + 1
        const int size = 1000;
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "1");
        for (int i = 2; i <= size; i++)
        {
            sheet.SetContentsOfCell($"A{i}", $"=A{i - 1}+1");
        }

        Stopwatch timer = Stopwatch.StartNew();
        IList<string> result = sheet.SetContentsOfCell("A1", "100");
        timer.Stop();

        Assert.HasCount(size, result);
        Assert.AreEqual(100.0 + size - 1, sheet.GetCellValue($"A{size}"));
        Assert.IsLessThan(2000, timer.ElapsedMilliseconds);
    }

    [TestMethod]
    public void Stress_DeepChain_RecalculatesAndDetectsCycle()
    {
        // A 3000-cell chain: every recalculation and the cycle check walk the whole chain.
        // GetCellsToRecalculate is recursive, so the length stays well below what a
        // 1 MB thread stack (the Windows default for test threads) can handle.
        const int size = 3000;
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "0");
        for (int i = 2; i <= size; i++)
        {
            sheet.SetContentsOfCell($"A{i}", $"=A{i - 1}+1");
        }

        sheet.SetContentsOfCell("A1", "1");

        Assert.AreEqual((double)size, sheet.GetCellValue($"A{size}"));
        Assert.ThrowsExactly<CircularException>(() => sheet.SetContentsOfCell("A1", $"=A{size}"));
    }

    [TestMethod]
    public void Stress_ManyCellsDependingOnOne_AllUpdate()
    {
        const int size = 5000;
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "2");
        for (int i = 1; i <= size; i++)
        {
            sheet.SetContentsOfCell($"B{i}", $"=A1*{i}");
        }

        IList<string> result = sheet.SetContentsOfCell("A1", "3");

        Assert.HasCount(size + 1, result);
        Assert.AreEqual(3.0 * size, sheet.GetCellValue($"B{size}"));
    }

    [TestMethod]
    public void Stress_SaveAndLoadManyCells_RoundTrips()
    {
        string file = $"{nameof(Stress_SaveAndLoadManyCells_RoundTrips)}.json";
        const int size = 2000;
        Spreadsheet sheet = new();
        sheet.SetContentsOfCell("A1", "0");
        for (int i = 2; i <= size; i++)
        {
            sheet.SetContentsOfCell($"A{i}", $"=A{i - 1}+1");
        }

        sheet.Save(file);
        Spreadsheet loaded = new(file);

        Assert.HasCount(size, loaded.GetNamesOfAllNonemptyCells());
        Assert.AreEqual((double)(size - 1), loaded.GetCellValue($"A{size}"));
    }

    [TestMethod]
    public void Stress_RepeatedlyChangingCells_KeepsValuesConsistent()
    {
        // Diamond-shaped dependencies: every Ci depends on both Ai and Bi, and
        // D1 sums a block of C cells.  Rewrite the A cells many times.
        const int size = 200;
        Spreadsheet sheet = new();
        for (int i = 1; i <= size; i++)
        {
            sheet.SetContentsOfCell($"A{i}", "1");
            sheet.SetContentsOfCell($"B{i}", $"=A{i}*2");
            sheet.SetContentsOfCell($"C{i}", $"=A{i}+B{i}");
        }

        sheet.SetContentsOfCell("D1", string.Join("+", Enumerable.Range(1, size).Select(i => $"C{i}")).Insert(0, "="));

        for (int round = 2; round <= 10; round++)
        {
            for (int i = 1; i <= size; i++)
            {
                sheet.SetContentsOfCell($"A{i}", round.ToString());
            }

            Assert.AreEqual(3.0 * round * size, sheet.GetCellValue("D1"));
        }
    }
}
