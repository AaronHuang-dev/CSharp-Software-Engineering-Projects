// <copyright file="Spreadsheet.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>

// Written by Joe Zachary for CS 3500, September 2013
// Update by Profs Kopta, de St. Germain, Martin, Fall 2021, Fall 2024, Fall 2025
//     - Updated return types
//     - Updated documentation
// <authors> Wei an Huang </authors>
// <date> 2026-10-26 </date>

namespace Spreadsheets;

using Formula;
using DependencyGraph;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

/// <summary>
///   <para>
///     Thrown to indicate that a change to a cell will cause a circular dependency.
///   </para>
/// </summary>
public class CircularException : Exception
{
}

/// <summary>
///   <para>
///     Thrown to indicate that a name parameter was invalid.
///   </para>
/// </summary>
public class InvalidNameException : Exception
{
}

/// <summary>
/// <para>
///   Thrown to indicate that a read or write attempt has failed with
///   an expected error message informing the user of what went wrong.
/// </para>
/// </summary>
public class SpreadsheetReadWriteException : Exception
{
    /// <summary>
    ///   <para>
    ///     Creates the exception with a message defining what went wrong.
    ///   </para>
    /// </summary>
    /// <param name="msg"> An informative message to the user. </param>
    public SpreadsheetReadWriteException(string msg)
    : base(msg)
    {
    }
}

/// <summary>
///   <para>
///     A Spreadsheet object represents the state of a simple spreadsheet.  A
///     spreadsheet represents an infinite number of named cells.
///   </para>
/// <para>
///     Valid Cell Names: A string is a valid cell name if and only if it is one or
///     more letters followed by one or more numbers, e.g., A5, BC27.
/// </para>
/// <para>
///    Cell names are case-insensitive, so "x1" and "X1" are the same cell name.
///    Your code should normalize (uppercased) any stored name but accept either.
/// </para>
/// <para>
///     A spreadsheet represents a cell corresponding to every possible cell name.  (This
///     means that a spreadsheet contains an infinite number of cells.)  In addition to
///     a name, each cell has a contents and a value.  The distinction is important.
/// </para>
/// <para>
///     The <b>contents</b> of a cell can be (1) a string, (2) a double, or (3) a Formula.
///     If the contents of a cell is set to the empty string, the cell is considered empty.
/// </para>
/// <para>
///     By analogy, the contents of a cell in Excel is what is displayed on
///     the editing line when the cell is selected.
/// </para>
/// <para>
///     In a new spreadsheet, the contents of every cell is the empty string. Note:
///     this is by definition (it is IMPLIED, not stored).
/// </para>
/// <para>
///     The <b>value</b> of a cell can be (1) a string, (2) a double, or (3) a FormulaError.
///     (By analogy, the value of an Excel cell is what is displayed in that cell's position
///     in the grid.)
/// </para>
/// <list type="number">
///   <item>If a cell's contents is a string, its value is that string.</item>
///   <item>If a cell's contents is a double, its value is that double.</item>
///   <item>
///     <para>
///       If a cell's contents is a Formula, its value is either a double or a FormulaError,
///       as reported by the Evaluate method of the Formula class.  The value of a Formula,
///       of course, can depend on the values of variables.  The value of a variable is the
///       value of the spreadsheet cell it names (if that cell's value is a double) or
///       is undefined (otherwise).
///     </para>
///   </item>
/// </list>
/// <para>
///     Spreadsheets are never allowed to contain a combination of Formulas that establish
///     a circular dependency.  A circular dependency exists when a cell depends on itself,
///     either directly or indirectly.
///     For example, suppose that A1 contains B1*2, B1 contains C1*2, and C1 contains A1*2.
///     A1 depends on B1, which depends on C1, which depends on A1.  That's a circular
///     dependency.
/// </para>
/// </summary>
public class Spreadsheet
{
    /// <summary>
    ///   A cell name is one or more letters followed by one or more digits, e.g.
    ///   "A5" or "BC27".  This pattern is used (case-insensitively) to validate
    ///   every name passed into this class before it is normalized to upper case.
    /// </summary>
    private static readonly Regex CellNamePattern = new(@"^[a-zA-Z]+\d+$", RegexOptions.Compiled);

    /// <summary>
    ///   Options used when writing a spreadsheet to disk.  Indented output matches
    ///   the human-readable format shown in the assignment specification, and the
    ///   relaxed encoder keeps formula characters such as '+' readable (e.g. "=A1+2"
    ///   rather than "=A1\u002B2").
    /// </summary>
    private static readonly JsonSerializerOptions SaveOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    ///   Tracks, for every non-empty cell, the relationship "dependent cell's formula
    ///   references dependee cell".  Concretely, for a pair (s, t) in this graph, t's
    ///   formula references s, i.e., t depends on s and s must be evaluated before t.
    /// </summary>
    /// <remarks>
    ///   Not readonly: <see cref="LoadFromJson(string)"/> swaps in a freshly built
    ///   graph so that a failed load leaves this spreadsheet untouched.
    /// </remarks>
    private DependencyGraph dependencyGraph = new();

    /// <summary>
    ///   Maps every non-empty cell's normalized (upper-cased) name to the Cell object
    ///   holding its contents and its (already computed) value.  A cell name that is
    ///   not a key in this dictionary is, by definition, empty (its implied contents
    ///   and value are both the empty string).
    /// </summary>
    /// <remarks>
    ///   Not readonly, for the same reason as <see cref="dependencyGraph"/>.
    /// </remarks>
    private Dictionary<string, Cell> cells = new();

    /// <summary>
    ///   Initializes a new instance of the <see cref="Spreadsheet"/> class in which
    ///   every cell is empty.
    /// </summary>
    public Spreadsheet()
    {
        this.Changed = false;
    }

    /// <summary>
    /// Constructs a spreadsheet using the saved data in the file referred to by
    /// the given filename.
    /// <see cref="Save(string)"/>
    /// </summary>
    /// <exception cref="SpreadsheetReadWriteException">
    ///   Thrown if the file can not be loaded into a spreadsheet for any reason
    /// </exception>
    /// <param name="filename">The path to the file containing the spreadsheet to load</param>
    public Spreadsheet(string filename)
    {
        string json;
        try
        {
            json = File.ReadAllText(filename);
        }
        catch (Exception e)
        {
            throw new SpreadsheetReadWriteException($"Unable to read spreadsheet file \"{filename}\": {e.Message}");
        }

        // Loading is part of construction, so LoadFromJson leaves Changed false.
        this.LoadFromJson(json);
    }

    /// <summary>
    ///   Replaces the entire contents of this spreadsheet with the spreadsheet
    ///   described by the given JSON string, in the same format that
    ///   <see cref="GetJson"/> produces and <see cref="Save(string)"/> writes.
    /// </summary>
    /// <remarks>
    ///   The JSON is first loaded into a separate, scratch spreadsheet.  Only if
    ///   every cell loads successfully are this spreadsheet's cells and dependency
    ///   graph replaced, so a bad JSON string leaves this spreadsheet unchanged.
    ///   After a successful load, <see cref="Changed"/> is false.
    /// </remarks>
    /// <param name="json"> The JSON representation of a spreadsheet. </param>
    /// <exception cref="SpreadsheetReadWriteException">
    ///   Thrown if the JSON can not be turned into a spreadsheet for any reason
    ///   (malformed JSON, missing fields, invalid names or formulas, circular dependencies, ...).
    /// </exception>
    public void LoadFromJson(string json)
    {
        Spreadsheet scratch = new();

        try
        {
            SavedSpreadsheet? saved = JsonSerializer.Deserialize<SavedSpreadsheet>(json);

            if (saved?.Cells is null)
            {
                throw new SpreadsheetReadWriteException("The JSON does not contain a \"Cells\" object.");
            }

            foreach ((string name, SavedCell? savedCell) in saved.Cells)
            {
                if (savedCell?.StringForm is null)
                {
                    throw new SpreadsheetReadWriteException($"Cell \"{name}\" is missing its \"StringForm\".");
                }

                // Re-using the public API means every name is validated, every
                // formula is parsed, cycles are detected, and values are computed,
                // exactly as if a user had typed each cell in by hand.
                scratch.SetContentsOfCell(name, savedCell.StringForm);
            }
        }
        catch (SpreadsheetReadWriteException)
        {
            throw;
        }
        catch (Exception e)
        {
            throw new SpreadsheetReadWriteException($"Unable to load spreadsheet: {e.Message}");
        }

        // Everything loaded, so it is now safe to replace this spreadsheet's state.
        this.cells = scratch.cells;
        this.dependencyGraph = scratch.dependencyGraph;
        this.Changed = false;
    }

    /// <summary>
    /// True if this spreadsheet has been changed since it was
    /// created or saved (whichever happened most recently),
    /// False otherwise.
    /// </summary>
    public bool Changed { get; private set; }

    /// <summary>
    ///   <para>
    ///     Return the value of the named cell, as defined by
    ///     <see cref="GetCellValue(string)"/>.
    ///   </para>
    /// </summary>
    /// <param name="name"> The cell in question. </param>
    /// <returns>
    ///   <see cref="GetCellValue(string)"/>
    /// </returns>
    /// <exception cref="InvalidNameException">
    ///   If the provided name is invalid, throws an InvalidNameException.
    /// </exception>
    public object this[string name] => this.GetCellValue(name);

    /// <summary>
    ///   Provides a copy of the normalized names of all the cells in the spreadsheet
    ///   that contain information (i.e., non-empty cells).
    /// </summary>
    /// <returns>
    ///   A set of the names of all the non-empty cells in the spreadsheet.
    /// </returns>
    public ISet<string> GetNamesOfAllNonemptyCells()
    {
        // Only non-empty cells are ever stored as keys of "cells" (SetCellContents
        // removes a cell's entry whenever it is set back to the empty string), so
        // the key set is exactly what is being asked for here.  A defensive copy is
        // returned so a caller cannot mutate our internal dictionary's key set.
        return new HashSet<string>(this.cells.Keys);
    }

    /// <summary>
    ///   Returns the names of the cells whose formulas use the named cell directly
    ///   (the named cell's direct dependents).  Added for the GUI's dependency
    ///   highlighting (PS7).
    /// </summary>
    /// <example>
    ///   If B1 contains =A1*2 and C1 contains =B1+A1, the cells using A1 are B1 and C1,
    ///   and the only cell using B1 is C1.
    /// </example>
    /// <param name="name"> The cell in question, in any letter case. </param>
    /// <returns> A new set of normalized names; empty if no formula uses the cell. </returns>
    /// <exception cref="InvalidNameException"> If the name is invalid. </exception>
    public ISet<string> GetCellsUsing(string name)
    {
        return new HashSet<string>(this.GetDirectDependents(NormalizeName(name)));
    }

    /// <summary>
    ///   Returns the names of the cells that the named cell's formula uses directly
    ///   (the named cell's direct dependees), whether or not those cells are empty.
    ///   Added for the GUI's dependency highlighting (PS7).
    /// </summary>
    /// <example>
    ///   If C1 contains =B1+A1, the cells used by C1 are A1 and B1.  A cell that does not
    ///   contain a formula uses no cells.
    /// </example>
    /// <param name="name"> The cell in question, in any letter case. </param>
    /// <returns> A new set of normalized names; empty if the cell has no formula. </returns>
    /// <exception cref="InvalidNameException"> If the name is invalid. </exception>
    public ISet<string> GetCellsUsedBy(string name)
    {
        // The pair (s, t) means "t's formula references s", so the dependees of a
        // cell are exactly the variables of its formula.
        return new HashSet<string>(this.dependencyGraph.GetDependees(NormalizeName(name)));
    }

    /// <summary>
    ///   Returns the contents (as opposed to the value) of the named cell.
    /// </summary>
    ///
    /// <exception cref="InvalidNameException">
    ///   Thrown if the name is invalid.
    /// </exception>
    ///
    /// <param name="name">The name of the spreadsheet cell to query. </param>
    /// <returns>
    ///   The contents as either a string, a double, or a Formula.
    ///   See the class header summary.
    /// </returns>
    public object GetCellContents(string name)
    {
        string normalizedName = NormalizeName(name);

        // Every cell not explicitly stored is, by definition, empty.
        if (this.cells.TryGetValue(normalizedName, out Cell? cell))
        {
            return cell.Contents;
        }

        return string.Empty;
    }

    /// <summary>
    ///   <para>
    ///     Return the value of the named cell.
    ///   </para>
    /// </summary>
    /// <param name="name"> The cell in question. </param>
    /// <returns>
    ///   Returns the value (as opposed to the contents) of the named cell.  The return
    ///   value should be either a string, a double, or a CS3500.Formula.FormulaError.
    /// </returns>
    /// <exception cref="InvalidNameException">
    ///   If the provided name is invalid, throws an InvalidNameException.
    /// </exception>
    public object GetCellValue(string name)
    {
        string normalizedName = NormalizeName(name);

        // Values are computed eagerly whenever contents change, so this is just a lookup.
        if (this.cells.TryGetValue(normalizedName, out Cell? cell))
        {
            return cell.Value;
        }

        return string.Empty;
    }

    /// <summary>
    ///   <para>
    ///     Set the contents of the named cell to be the provided string
    ///     which will either represent (1) a string, (2) a number, or
    ///     (3) a formula (based on the prepended '=' character).
    ///   </para>
    ///   <para>
    ///     Rules of parsing the input string:
    ///   </para>
    ///   <list type="bullet">
    ///     <item>
    ///       <para>
    ///         If 'content' parses as a double, the contents of the named
    ///         cell becomes that double.
    ///       </para>
    ///     </item>
    ///     <item>
    ///         If the string does not begin with an '=', the contents of the
    ///         named cell becomes 'content'.
    ///     </item>
    ///     <item>
    ///       <para>
    ///         If 'content' begins with the character '=', an attempt is made
    ///         to parse the remainder of content into a Formula f using the Formula
    ///         constructor.  There are then three possibilities:
    ///       </para>
    ///       <list type="number">
    ///         <item>
    ///           If the remainder of content cannot be parsed into a Formula, a
    ///           CS3500.Formula.FormulaFormatException is thrown.
    ///         </item>
    ///         <item>
    ///           Otherwise, if changing the contents of the named cell to be f
    ///           would cause a circular dependency, a CircularException is thrown,
    ///           and no change is made to the spreadsheet.
    ///         </item>
    ///         <item>
    ///           Otherwise, the contents of the named cell becomes f.
    ///         </item>
    ///       </list>
    ///     </item>
    ///   </list>
    /// </summary>
    /// <returns>
    ///   <para>
    ///     The method returns a list consisting of the name plus the names
    ///     of all other cells whose value depends, directly or indirectly,
    ///     on the named cell. The order of the list should be any order
    ///     such that if cells are re-evaluated in that order, their dependencies
    ///     are satisfied by the time they are evaluated.
    ///   </para>
    ///   <example>
    ///     For example, if name is A1, B1 contains A1*2, and C1 contains B1+A1, the
    ///     list {A1, B1, C1} is returned.
    ///   </example>
    /// </returns>
    /// <exception cref="InvalidNameException">
    ///     If name is invalid, throws an InvalidNameException.
    /// </exception>
    /// <exception cref="CircularException">
    ///     If a formula would result in a circular dependency, throws CircularException.
    /// </exception>
    public IList<string> SetContentsOfCell(string name, string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        string normalizedName = NormalizeName(name);

        IList<string> cellsToRecalculate;
        if (double.TryParse(content, out double number))
        {
            cellsToRecalculate = this.SetCellContents(normalizedName, number);
        }
        else if (content.StartsWith('='))
        {
            // The Formula constructor throws FormulaFormatException on bad syntax,
            // before anything in the spreadsheet has been touched.
            cellsToRecalculate = this.SetCellContents(normalizedName, new Formula(content[1..]));
        }
        else
        {
            cellsToRecalculate = this.SetCellContents(normalizedName, content);
        }

        // The returned list is already in a valid evaluation order, so
        // recomputing in that order only touches the cells that can change.
        foreach (string cellName in cellsToRecalculate)
        {
            this.Recalculate(cellName);
        }

        this.Changed = true;
        return cellsToRecalculate;
    }

    /// <summary>
    /// Saves this spreadsheet to a file
    /// </summary>
    /// <param name="filename"> The name (with path) of the file to save to.</param>
    /// <exception cref="SpreadsheetReadWriteException">
    ///   If there are any problems opening, writing, or closing the file,
    ///   the method should throw a SpreadsheetReadWriteException with an
    ///   explanatory message.
    /// </exception>
    public void Save(string filename)
    {
        try
        {
            File.WriteAllText(filename, this.GetJson());
        }
        catch (Exception e)
        {
            throw new SpreadsheetReadWriteException($"Unable to save spreadsheet to \"{filename}\": {e.Message}");
        }

        this.Changed = false;
    }

    /// <summary>
    ///   Returns the JSON representation of this spreadsheet, i.e., exactly the text
    ///   that <see cref="Save(string)"/> writes to a file:
    ///   <c>{ "Cells": { "A1": { "StringForm": "5" }, ... } }</c>.
    ///   Only non-empty cells are included.
    /// </summary>
    /// <remarks>
    ///   This does not change <see cref="Changed"/>; nothing has been saved yet.
    /// </remarks>
    /// <returns> The JSON text describing this spreadsheet. </returns>
    public string GetJson()
    {
        Dictionary<string, SavedCell?> savedCells = new();
        foreach ((string name, Cell cell) in this.cells)
        {
            savedCells[name] = new SavedCell { StringForm = cell.StringForm };
        }

        SavedSpreadsheet saved = new() { Cells = savedCells };
        return JsonSerializer.Serialize(saved, SaveOptions);
    }

    /// <summary>
    ///  Set the contents of the named cell to the given number.
    /// </summary>
    /// <param name="name"> The normalized name of the cell (already validated by the caller). </param>
    /// <param name="number"> The new contents of the cell. </param>
    /// <returns>
    ///   <para>
    ///     This method returns an ordered list consisting of the passed in name
    ///     followed by the names of all other cells whose value depends, directly
    ///     or indirectly, on the named cell.
    ///   </para>
    ///   <para>
    ///     The order must correspond to a valid dependency ordering for recomputing
    ///     all the cells, i.e., if you re-evaluate each cell in the order of the list,
    ///     the overall spreadsheet will be correctly updated.
    ///   </para>
    ///   <para>
    ///     For example, if name is A1, B1 contains A1*2, and C1 contains B1+A1, the
    ///     list [A1, B1, C1] is returned, i.e., A1 was changed, so then A1 must be
    ///     evaluated, followed by B1, followed by C1.
    ///   </para>
    /// </returns>
    private IList<string> SetCellContents(string name, double number)
    {
        // A number has no variables, so this cell no longer depends on anything.
        this.dependencyGraph.ReplaceDependees(name, Enumerable.Empty<string>());
        this.cells[name] = new Cell(number);

        return new List<string>(this.GetCellsToRecalculate(name));
    }

    /// <summary>
    ///   The contents of the named cell becomes the given text.
    /// </summary>
    /// <param name="name"> The normalized name of the cell (already validated by the caller). </param>
    /// <param name="text"> The new contents of the cell. </param>
    /// <returns>
    ///   The same list as defined in <see cref="SetCellContents(string, double)"/>.
    /// </returns>
    private IList<string> SetCellContents(string name, string text)
    {
        // Plain text has no variables, so this cell no longer depends on anything.
        this.dependencyGraph.ReplaceDependees(name, Enumerable.Empty<string>());

        if (text.Length == 0)
        {
            // Setting a cell's contents to the empty string makes it empty again,
            // so it should no longer be tracked as a non-empty cell.
            this.cells.Remove(name);
        }
        else
        {
            this.cells[name] = new Cell(text);
        }

        return new List<string>(this.GetCellsToRecalculate(name));
    }

    /// <summary>
    ///   Set the contents of the named cell to the given formula.
    /// </summary>
    /// <exception cref="CircularException">
    ///   <para>
    ///     If changing the contents of the named cell to be the formula would
    ///     cause a circular dependency, throw a CircularException, and no
    ///     change is made to the spreadsheet.
    ///   </para>
    /// </exception>
    /// <param name="name"> The normalized name of the cell (already validated by the caller). </param>
    /// <param name="formula"> The new contents of the cell. </param>
    /// <returns>
    ///   The same list as defined in <see cref="SetCellContents(string, double)"/>.
    /// </returns>
    private IList<string> SetCellContents(string name, Formula formula)
    {
        // Remember what this cell used to depend on so we can roll the
        // dependency graph back if the new formula would create a cycle.
        List<string> oldDependees = new(this.dependencyGraph.GetDependees(name));

        this.dependencyGraph.ReplaceDependees(name, formula.GetVariables());

        List<string> cellsToRecalculate;
        try
        {
            cellsToRecalculate = new List<string>(this.GetCellsToRecalculate(name));
        }
        catch (CircularException)
        {
            // Undo the dependency-graph change so the spreadsheet is left
            // exactly as it was before this call, per the method contract.
            this.dependencyGraph.ReplaceDependees(name, oldDependees);
            throw;
        }

        // Only now, once we know the change is legal, do we actually store it.
        this.cells[name] = new Cell(formula);

        return cellsToRecalculate;
    }

    /// <summary>
    ///   Recomputes the stored value of the named cell.  Only formula cells need
    ///   work: a number's or a string's value is fixed when the cell is created,
    ///   and an empty cell has no stored value at all.
    /// </summary>
    /// <param name="name"> The normalized name of the cell to recompute. </param>
    private void Recalculate(string name)
    {
        if (this.cells.TryGetValue(name, out Cell? cell) && cell.Contents is Formula formula)
        {
            cell.Value = formula.Evaluate(this.LookupValue);
        }
    }

    /// <summary>
    ///   The lookup delegate handed to <see cref="Formula.Evaluate(Lookup)"/>.  A variable
    ///   only has a numeric value when the cell it names currently holds a double value.
    /// </summary>
    /// <param name="name"> The normalized name of a cell referenced by a formula. </param>
    /// <returns> The numeric value of the named cell. </returns>
    /// <exception cref="ArgumentException">
    ///   If the named cell is empty, holds a string, or holds a FormulaError.
    /// </exception>
    private double LookupValue(string name)
    {
        if (this.cells.TryGetValue(name, out Cell? cell) && cell.Value is double value)
        {
            return value;
        }

        throw new ArgumentException($"Cell {name} does not have a numeric value.");
    }

    /// <summary>
    ///   Returns an enumeration, without duplicates, of the names of all cells whose
    ///   values depend directly on the value of the named cell.
    /// </summary>
    /// <param name="name"> This <b>MUST</b> be a valid name.  </param>
    /// <returns>
    ///   <para>
    ///     Returns an enumeration, without duplicates, of the names of all cells
    ///     that contain formulas containing name.
    ///   </para>
    ///   <para>For example, suppose that: </para>
    ///   <list type="bullet">
    ///      <item>A1 contains 3</item>
    ///      <item>B1 contains the formula A1 * A1</item>
    ///      <item>C1 contains the formula B1 + A1</item>
    ///      <item>D1 contains the formula B1 - C1</item>
    ///   </list>
    ///   <para> The direct dependents of A1 are B1 and C1. </para>
    /// </returns>
    private IEnumerable<string> GetDirectDependents(string name)
    {
        // In our DependencyGraph, the pair (name, t) means "t depends on name",
        // i.e., t's formula references name.  GetDependents(name) returns
        // exactly the set of such t's, which is exactly the set of cells
        // whose formulas directly reference "name".
        return this.dependencyGraph.GetDependents(name);
    }

    /// <summary>
    ///   <para>
    ///     This method is implemented for you, but makes use of your GetDirectDependents.
    ///   </para>
    ///   <para>
    ///     Returns an enumeration of the names of all cells whose values must
    ///     be recalculated, assuming that the contents of the cell referred
    ///     to by name has changed.  The cell names are enumerated in an order
    ///     in which the calculations should be done.
    ///   </para>
    ///   <exception cref="CircularException">
    ///     If the cell referred to by name is involved in a circular dependency,
    ///     throws a CircularException.
    ///   </exception>
    ///   <para>
    ///     For example, suppose that:
    ///   </para>
    ///   <list type="number">
    ///     <item>
    ///       A1 contains 5
    ///     </item>
    ///     <item>
    ///       B1 contains the formula A1 + 2.
    ///     </item>
    ///     <item>
    ///       C1 contains the formula A1 + B1.
    ///     </item>
    ///     <item>
    ///       D1 contains the formula A1 * 7.
    ///     </item>
    ///     <item>
    ///       E1 contains 15
    ///     </item>
    ///   </list>
    ///   <para>
    ///     If A1 has changed, then A1, B1, C1, and D1 must be recalculated,
    ///     and they must be recalculated in an order which has A1 first, and B1 before C1
    ///     (there are multiple such valid orders).
    ///     The method will produce one of those enumerations.
    ///   </para>
    ///   <para>
    ///      PLEASE NOTE THAT THIS METHOD DEPENDS ON THE METHOD GetDirectDependents.
    ///      IT WON'T WORK UNTIL GetDirectDependents IS IMPLEMENTED CORRECTLY.
    ///   </para>
    /// </summary>
    /// <param name="name"> The name of the cell.  Requires that name be a valid cell name.</param>
    /// <returns>
    ///    Returns an enumeration of the names of all cells whose values must
    ///    be recalculated.
    /// </returns>
    private IEnumerable<string> GetCellsToRecalculate(string name)
    {
        LinkedList<string> changed = new();
        HashSet<string> visited = [];
        Visit(name, name, visited, changed);
        return changed;
    }

    /// <summary>
    ///   <para>
    ///     A helper for the GetCellsToRecalculate method.  Performs a depth-first
    ///     search, starting at <paramref name="name"/>, following direct-dependent
    ///     edges (i.e., visiting cells whose formulas reference the cell we're
    ///     currently standing on).
    ///   </para>
    ///   <para>
    ///     Every cell reached by the search is prepended to <paramref name="changed"/>
    ///     only after all of the cells that depend on it have themselves been
    ///     prepended.  Because insertions happen at the front of a linked list,
    ///     this "post-order, add to the front" pattern produces a list where each
    ///     cell appears before every cell that (directly or indirectly) depends on
    ///     it -- exactly the recalculation order GetCellsToRecalculate promises.
    ///   </para>
    ///   <para>
    ///     If, while following dependents, we ever arrive back at <paramref name="start"/>,
    ///     then start participates in a cycle (it indirectly depends on itself), and a
    ///     <see cref="CircularException"/> is thrown.
    ///   </para>
    /// </summary>
    /// <param name="start"> The cell whose change triggered this search; used to detect cycles. </param>
    /// <param name="name"> The cell currently being visited. </param>
    /// <param name="visited"> The set of cells already visited during this search. </param>
    /// <param name="changed"> Accumulates the recalculation order, built up from the back. </param>
    private void Visit(string start, string name, ISet<string> visited, LinkedList<string> changed)
    {
        // Mark this cell as visited before recursing so that a cell already on
        // the current path is never re-explored (that would either loop forever
        // or double-count work).
        visited.Add(name);
        foreach (string n in GetDirectDependents(name))
        {
            if (n.Equals(start))
            {
                // We followed a chain of dependents that led right back to the
                // cell whose change started this search: a circular dependency.
                throw new CircularException();
            }
            else if (!visited.Contains(n))
            {
                Visit(start, n, visited, changed);
            }
        }

        // All of "name"'s dependents (direct and indirect) are already in
        // "changed" by this point, so "name" itself must be evaluated before
        // any of them: add it to the front.
        changed.AddFirst(name);
    }

    /// <summary>
    ///   Validates that <paramref name="name"/> is a legal cell name (one or more
    ///   letters followed by one or more digits) and returns its normalized
    ///   (upper-cased) form.
    /// </summary>
    /// <param name="name"> The candidate cell name, in any letter case. </param>
    /// <returns> The normalized (upper-cased) cell name. </returns>
    /// <exception cref="InvalidNameException"> If name is null or not a legal cell name. </exception>
    private static string NormalizeName(string name)
    {
        if (name is null || !CellNamePattern.IsMatch(name))
        {
            throw new InvalidNameException();
        }

        return name.ToUpperInvariant();
    }

    /// <summary>
    ///   Represents a single non-empty cell in the spreadsheet: its contents
    ///   (a string, a double, or a Formula) and its current value (a string,
    ///   a double, or a FormulaError).
    /// </summary>
    private class Cell
    {
        /// <summary>
        ///   Initializes a new instance of the <see cref="Cell"/> class with the given contents.
        ///   A string's or a number's value is simply the contents itself; a formula's
        ///   value is filled in by the spreadsheet right after the cell is stored.
        /// </summary>
        /// <param name="contents"> The cell's contents: a string, a double, or a Formula. </param>
        public Cell(object contents)
        {
            this.Contents = contents;
            this.Value = contents;
        }

        /// <summary>
        ///   Gets the contents of this cell: a string, a double, or a Formula.
        /// </summary>
        public object Contents { get; }

        /// <summary>
        ///   Gets or sets the value of this cell: a string, a double, or a FormulaError.
        /// </summary>
        public object Value { get; set; }

        /// <summary>
        ///   Gets the text a user would type to recreate this cell's contents:
        ///   the string itself, the double's ToString(), or "=" followed by the formula.
        /// </summary>
        public string StringForm
        {
            get
            {
                if (this.Contents is Formula formula)
                {
                    // A formula is written back with its leading "=".
                    return "=" + formula.ToString();
                }
                else if (this.Contents is double number)
                {
                    // A number is written with ToString(), so 5.0 becomes "5".
                    return number.ToString();
                }
                else
                {
                    // The only other possible contents is a string.
                    return (string)this.Contents;
                }
            }
        }
    }

    /// <summary>
    ///   The JSON shape of a saved spreadsheet: { "Cells": { "A1": { "StringForm": "5" }, ... } }.
    /// </summary>
    private class SavedSpreadsheet
    {
        /// <summary>
        ///   Gets or sets the saved cells, keyed by normalized cell name.
        /// </summary>
        [JsonPropertyName("Cells")]
        public Dictionary<string, SavedCell?>? Cells { get; set; }
    }

    /// <summary>
    ///   The JSON shape of one saved cell: { "StringForm": "..." }.
    /// </summary>
    private class SavedCell
    {
        /// <summary>
        ///   Gets or sets the text that recreates the cell when passed to SetContentsOfCell.
        /// </summary>
        [JsonPropertyName("StringForm")]
        public string? StringForm { get; set; }
    }
}
