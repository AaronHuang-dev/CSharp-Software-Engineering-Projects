// <copyright file="SpreadsheetTests.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang </authors>
// <date> 2026-09-29 </date>

namespace SpreadsheetTests;

using Spreadsheets;
using Formula;

/// <summary>
///   Unit tests for the <see cref="Spreadsheet"/> class.
/// </summary>
[TestClass]
public class SpreadsheetTests
{
    // ---------------------------------------------------------------
    // GetNamesOfAllNonemptyCells
    // ---------------------------------------------------------------

    [TestMethod]
    public void GetNamesOfAllNonemptyCells_NewSpreadsheet_IsEmpty()
    {
        Spreadsheet sheet = new();

        Assert.IsEmpty(sheet.GetNamesOfAllNonemptyCells());
    }

    [TestMethod]
    public void GetNamesOfAllNonemptyCells_AfterSettingCells_ContainsAllOfThem()
    {
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", 5.0);
        sheet.SetCellContents("B1", "hello");
        sheet.SetCellContents("C1", new Formula("A1+1"));

        ISet<string> names = sheet.GetNamesOfAllNonemptyCells();

        CollectionAssert.AreEquivalent(new[] { "A1", "B1", "C1" }, names.ToList());
    }

    [TestMethod]
    public void GetNamesOfAllNonemptyCells_ReturnedSetIsIndependentCopy()
    {
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", 1.0);

        ISet<string> names = sheet.GetNamesOfAllNonemptyCells();
        names.Add("Z9");

        // Mutating the returned set must not affect the spreadsheet's own state.
        CollectionAssert.DoesNotContain(sheet.GetNamesOfAllNonemptyCells().ToList(), "Z9");
    }

    [TestMethod]
    public void GetNamesOfAllNonemptyCells_SettingTextBackToEmpty_RemovesCell()
    {
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", "not empty");
        sheet.SetCellContents("A1", string.Empty);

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
    public void GetCellContents_AfterSettingNumber_ReturnsThatNumber()
    {
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", 17.5);

        Assert.AreEqual(17.5, sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void GetCellContents_AfterSettingText_ReturnsThatText()
    {
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", "hello world");

        Assert.AreEqual("hello world", sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void GetCellContents_AfterSettingFormula_ReturnsEqualFormula()
    {
        Spreadsheet sheet = new();
        Formula formula = new("B1+2");
        sheet.SetCellContents("A1", formula);

        Assert.AreEqual(formula, sheet.GetCellContents("A1"));
    }

    [TestMethod]
    public void GetCellContents_NameIsCaseInsensitive()
    {
        Spreadsheet sheet = new();
        sheet.SetCellContents("a1", 9.0);

        Assert.AreEqual(9.0, sheet.GetCellContents("A1"));
    }

    // ---------------------------------------------------------------
    // SetCellContents: invalid names
    // ---------------------------------------------------------------

    [TestMethod]
    public void SetCellContents_Number_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.SetCellContents("5A", 1.0));
    }

    [TestMethod]
    public void SetCellContents_Text_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.SetCellContents("!!", "text"));
    }

    [TestMethod]
    public void SetCellContents_Formula_InvalidName_Throws()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<InvalidNameException>(() => sheet.SetCellContents(string.Empty, new Formula("1+1")));
    }

    // ---------------------------------------------------------------
    // SetCellContents: recalculation-order return value
    // ---------------------------------------------------------------

    [TestMethod]
    public void SetCellContents_NoDependents_ReturnsOnlyItself()
    {
        Spreadsheet sheet = new();

        IList<string> result = sheet.SetCellContents("A1", 5.0);

        CollectionAssert.AreEqual(new[] { "A1" }, (List<string>)result);
    }

    [TestMethod]
    public void SetCellContents_ChainedFormulas_ReturnsValidRecalculationOrder()
    {
        // A1 = 5, B1 = A1 + 2, C1 = A1 + B1, D1 = A1 * 7
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", 5.0);
        sheet.SetCellContents("B1", new Formula("A1+2"));
        sheet.SetCellContents("C1", new Formula("A1+B1"));
        sheet.SetCellContents("D1", new Formula("A1*7"));

        IList<string> result = sheet.SetCellContents("A1", 6.0);

        Assert.HasCount(4, result);
        Assert.AreEqual("A1", result[0]);
        Assert.IsLessThan(result.IndexOf("C1"), result.IndexOf("B1"));
        CollectionAssert.AreEquivalent(new[] { "A1", "B1", "C1", "D1" }, (List<string>)result);
    }

    [TestMethod]
    public void SetCellContents_OverwritingFormulaWithNumber_RemovesOldDependency()
    {
        // B1 depends on A1; after B1 is overwritten with a plain number, changing
        // A1 should no longer trigger a recalculation of B1.
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", 1.0);
        sheet.SetCellContents("B1", new Formula("A1+1"));
        sheet.SetCellContents("B1", 100.0);

        IList<string> result = sheet.SetCellContents("A1", 2.0);

        CollectionAssert.AreEqual(new[] { "A1" }, (List<string>)result);
    }

    // ---------------------------------------------------------------
    // Circular dependencies
    // ---------------------------------------------------------------

    [TestMethod]
    public void SetCellContents_DirectSelfReference_ThrowsCircularException()
    {
        Spreadsheet sheet = new();
        Assert.ThrowsExactly<CircularException>(() => sheet.SetCellContents("A1", new Formula("A1+1")));
    }

    [TestMethod]
    public void SetCellContents_IndirectCircularReference_ThrowsCircularException()
    {
        // A1 -> B1 -> C1 -> A1
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", new Formula("B1+1"));
        sheet.SetCellContents("B1", new Formula("C1+1"));

        Assert.ThrowsExactly<CircularException>(() => sheet.SetCellContents("C1", new Formula("A1+1")));
    }

    [TestMethod]
    public void SetCellContents_CircularReference_LeavesSpreadsheetUnchanged()
    {
        Spreadsheet sheet = new();
        sheet.SetCellContents("A1", 5.0);
        sheet.SetCellContents("B1", new Formula("A1+1"));

        try
        {
            // This would create A1 -> B1 -> A1; must be rejected.
            sheet.SetCellContents("A1", new Formula("B1+1"));
        }
        catch (CircularException)
        {
            // Expected; fall through to the assertions below.
        }

        // A1 must still hold its original number, not the rejected formula.
        Assert.AreEqual(5.0, sheet.GetCellContents("A1"));

        // The dependency graph must still be intact: changing A1 (as a number)
        // must still cause B1 to be recalculated.
        IList<string> result = sheet.SetCellContents("A1", 6.0);
        CollectionAssert.AreEquivalent(new[] { "A1", "B1" }, (List<string>)result);
    }
}
