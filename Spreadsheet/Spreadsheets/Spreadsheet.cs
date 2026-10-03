// <copyright file="Spreadsheet.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>

// Written by Joe Zachary for CS 3500, September 2013
// Update by Profs Kopta, de St. Germain, Martin, Fall 2021, Fall 2024, Fall 2025
//     - Updated return types
//     - Updated documentation
// <authors> Wei an Huang </authors>
// <date> 2026-09-29 </date>

namespace Spreadsheets;

using Formula;
using DependencyGraph;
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
///     in the grid.) We are not concerned with cell values yet, only with their contents,
///     but for context:
/// </para>
/// <list type="number">
///   <item>If a cell's contents is a string, its value is that string.</item>
///   <item>If a cell's contents is a double, its value is that double.</item>
///   <item>
///     <para>
///       If a cell's contents is a Formula, its value is either a double or a FormulaError,
///       as reported by the Evaluate method of the Formula class.  For this assignment,
///       you are not dealing with values yet.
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
    ///   Tracks, for every non-empty cell, the relationship "dependent cell's formula
    ///   references dependee cell".  Concretely, for a pair (s, t) in this graph, t's
    ///   formula references s, i.e., t depends on s and s must be evaluated before t.
    /// </summary>
    private readonly DependencyGraph dependencyGraph = new();

    /// <summary>
    ///   Maps every non-empty cell's normalized (upper-cased) name to the Cell object
    ///   holding its contents.  A cell name that is not a key in this dictionary is,
    ///   by definition, empty (its implied contents is the empty string).
    /// </summary>
    private readonly Dictionary<string, Cell> cells = new();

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
    ///  Set the contents of the named cell to the given number.
    /// </summary>
    ///
    /// <exception cref="InvalidNameException">
    ///   If the name is invalid, throw an InvalidNameException.
    /// </exception>
    ///
    /// <param name="name"> The name of the cell. </param>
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
    public IList<string> SetCellContents(string name, double number)
    {
        string normalizedName = NormalizeName(name);

        // A number has no variables, so this cell no longer depends on anything.
        this.dependencyGraph.ReplaceDependees(normalizedName, Enumerable.Empty<string>());
        this.cells[normalizedName] = new Cell(number);

        return new List<string>(this.GetCellsToRecalculate(normalizedName));
    }

    /// <summary>
    ///   The contents of the named cell becomes the given text.
    /// </summary>
    ///
    /// <exception cref="InvalidNameException">
    ///   If the name is invalid, throw an InvalidNameException.
    /// </exception>
    /// <param name="name"> The name of the cell. </param>
    /// <param name="text"> The new contents of the cell. </param>
    /// <returns>
    ///   The same list as defined in <see cref="SetCellContents(string, double)"/>.
    /// </returns>
    public IList<string> SetCellContents(string name, string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        string normalizedName = NormalizeName(name);

        // Plain text has no variables, so this cell no longer depends on anything.
        this.dependencyGraph.ReplaceDependees(normalizedName, Enumerable.Empty<string>());

        if (text.Length == 0)
        {
            // Setting a cell's contents to the empty string makes it empty again,
            // so it should no longer be tracked as a non-empty cell.
            this.cells.Remove(normalizedName);
        }
        else
        {
            this.cells[normalizedName] = new Cell(text);
        }

        return new List<string>(this.GetCellsToRecalculate(normalizedName));
    }

    /// <summary>
    ///   Set the contents of the named cell to the given formula.
    /// </summary>
    /// <exception cref="InvalidNameException">
    ///   If the name is invalid, throw an InvalidNameException.
    /// </exception>
    /// <exception cref="CircularException">
    ///   <para>
    ///     If changing the contents of the named cell to be the formula would
    ///     cause a circular dependency, throw a CircularException, and no
    ///     change is made to the spreadsheet.
    ///   </para>
    /// </exception>
    /// <param name="name"> The name of the cell. </param>
    /// <param name="formula"> The new contents of the cell. </param>
    /// <returns>
    ///   The same list as defined in <see cref="SetCellContents(string, double)"/>.
    /// </returns>
    public IList<string> SetCellContents(string name, Formula formula)
    {
        ArgumentNullException.ThrowIfNull(formula);

        string normalizedName = NormalizeName(name);

        // Remember what this cell used to depend on so we can roll the
        // dependency graph back if the new formula would create a cycle.
        List<string> oldDependees = new(this.dependencyGraph.GetDependees(normalizedName));

        this.dependencyGraph.ReplaceDependees(normalizedName, formula.GetVariables());

        List<string> cellsToRecalculate;
        try
        {
            cellsToRecalculate = new List<string>(this.GetCellsToRecalculate(normalizedName));
        }
        catch (CircularException)
        {
            // Undo the dependency-graph change so the spreadsheet is left
            // exactly as it was before this call, per the method contract.
            this.dependencyGraph.ReplaceDependees(normalizedName, oldDependees);
            throw;
        }

        // Only now, once we know the change is legal, do we actually store it.
        this.cells[normalizedName] = new Cell(formula);

        return cellsToRecalculate;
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
    ///   Represents a single non-empty cell in the spreadsheet: nothing more than
    ///   a holder for that cell's contents (a string, a double, or a Formula).
    /// </summary>
    private class Cell
    {
        /// <summary>
        ///   Initializes a new instance of the <see cref="Cell"/> class with the given contents.
        /// </summary>
        /// <param name="contents"> The cell's contents: a string, a double, or a Formula. </param>
        public Cell(object contents)
        {
            this.Contents = contents;
        }

        /// <summary>
        ///   Gets the contents of this cell: a string, a double, or a Formula.
        /// </summary>
        public object Contents { get; }
    }
}
