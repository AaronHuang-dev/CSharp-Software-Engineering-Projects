// <copyright file="SpreadsheetPage.razor.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang </authors>
// <date> 2026-10-26 </date>

using System.Diagnostics;
using Formula;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Spreadsheets;

namespace GUI.Components.Pages;

/// <summary>
///   <para>
///     The code behind the spreadsheet page.  It acts as the controller between the
///     <see cref="Spreadsheet"/> model (contents, values, dependencies) and the HTML
///     view in SpreadsheetPage.razor (the grid and the toolbar above it).
///   </para>
///   <para>
///     The page always has exactly one selected cell (A1 when the page opens).  The
///     toolbar shows the selected cell's name and value (read only) and its contents
///     (editable).  Pressing Enter, or clicking "Set", sends the edited contents to the
///     spreadsheet; only the cells the spreadsheet reports as changed are redrawn.
///   </para>
///   <para>
///     The <see cref="Spreadsheet"/> class accepts any cell name such as AA1 or A100,
///     but this GUI only has cells A1 to Z50.  Restricting names to the visible grid
///     is therefore done here, in <see cref="TryGetCoordinates"/>.
///   </para>
///   <para>
///     Additional feature (dependency highlighting): the cells the selected cell uses
///     are colored blue and the cells that use it orange (lighter when the relation is
///     indirect).  The page keeps a <see cref="DependencyTrace"/> of the selected cell
///     in <see cref="Trace"/>, recomputed by <see cref="UpdateTrace"/>, and
///     <see cref="CellCssClass"/> turns each cell's <see cref="TraceRole"/> into a color.
///   </para>
/// </summary>
/// <remarks>
///   Note: the class is named <c>Formula.Formula</c> in full below because the
///   namespace and the class are both called <c>Formula</c>; a bare <c>Formula</c>
///   would refer to the namespace.
/// </remarks>
public partial class SpreadsheetPage
{
    /// <summary>
    /// Based on your computer, you could shrink/grow this value based on performance.
    /// </summary>
    private const int Rows = 50;

    /// <summary>
    /// Number of columns, which will be labeled A-Z.
    /// </summary>
    private const int Cols = 26;

    /// <summary>
    ///   The largest file (in bytes) the Load button accepts.  The browser upload
    ///   stream refuses anything over 512 KB unless a larger limit is given.
    /// </summary>
    private const long MaxLoadFileBytes = 10 * 1024 * 1024;

    /// <summary>
    ///   The id of the contents text box in SpreadsheetPage.razor, used to give it
    ///   keyboard focus after a cell is clicked.
    /// </summary>
    private const string ContentsInputId = "contentsInput";

    /// <summary>
    ///   The most cell names listed in the dependency bar on each side ("uses" /
    ///   "used by"); the rest are summarized as "+N more".  They are all still
    ///   highlighted in the grid.
    /// </summary>
    private const int MaxListedNames = 12;

    /// <summary>
    ///   The names of all grid cells, indexed [row, col], built once so rendering
    ///   1300 cells does not build 1300 new strings every time.
    /// </summary>
    private static readonly string[,] CellNames = BuildCellNames();

    /// <summary>
    ///   The choices of the "Dependencies" selector (the additional feature).
    /// </summary>
    private enum TraceMode
    {
        /// <summary> No dependency highlighting. </summary>
        Off,

        /// <summary> Highlight the cells the selected cell uses directly, and the cells using it directly. </summary>
        Direct,

        /// <summary> Also highlight cells related only through other cells. </summary>
        All,
    }

    /// <summary>
    ///   What kind of value a grid cell displays.  Used only to choose a CSS class
    ///   (numbers are right-aligned, errors are red, like in Excel).
    /// </summary>
    private enum CellKind
    {
        /// <summary> A string value (including an empty cell). </summary>
        Text,

        /// <summary> A double value. </summary>
        Number,

        /// <summary> A FormulaError value. </summary>
        Error,
    }

    /// <summary>
    /// Provides an easy way to convert from an index to a letter (0 -> A)
    /// </summary>
    private char[] Alphabet { get; } = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

    /// <summary>
    ///   Gets or sets the name of the file to be saved.  After a successful load it
    ///   becomes the name of the loaded file, so Save writes back under that name.
    /// </summary>
    private string FileSaveName { get; set; } = "Spreadsheet.sprd";

    /// <summary>
    ///   <para> Gets or sets the data for all the cells in the spreadsheet GUI. </para>
    ///   <remarks>
    ///     Backing Store for HTML.  Holds the display text of every cell's value, and is
    ///     updated (together with <see cref="CellKinds"/>) only by <see cref="RefreshCell"/>.
    ///   </remarks>
    /// </summary>
    private string[,] CellsBackingStore { get; set; } = new string[Rows, Cols];

    /// <summary>
    ///   Gets or sets the kind of value shown in every grid cell, parallel to
    ///   <see cref="CellsBackingStore"/>.
    /// </summary>
    private CellKind[,] CellKinds { get; set; } = new CellKind[Rows, Cols];

    /// <summary>
    ///   Gets or sets the spreadsheet model behind this page.  It is replaced as a
    ///   whole when a file is loaded.
    /// </summary>
    private Spreadsheet Sheet { get; set; } = new();

    /// <summary>
    ///   Gets or sets the zero-based row of the selected cell.
    /// </summary>
    private int SelectedRow { get; set; } = 0;

    /// <summary>
    ///   Gets or sets the zero-based column of the selected cell.
    /// </summary>
    private int SelectedCol { get; set; } = 0;

    /// <summary>
    ///   Gets the name of the selected cell, e.g. "A1".
    /// </summary>
    private string SelectedName => CellName( SelectedRow, SelectedCol );

    /// <summary>
    ///   Gets the value of the selected cell, as shown in the read-only value box.
    ///   Unlike the grid, a FormulaError also shows its reason here.
    /// </summary>
    private string SelectedValue
    {
        get
        {
            object value = Sheet.GetCellValue( SelectedName );
            return value is FormulaError error ? $"#ERROR: {error.Reason}" : DisplayText( value );
        }
    }

    /// <summary>
    ///   Gets or sets the text in the editable contents box.  It is bound with
    ///   <c>oninput</c>, so it is always up to date when Enter is pressed.
    /// </summary>
    private string ContentsText { get; set; } = string.Empty;

    /// <summary>
    ///   Gets or sets the message shown under the toolbar after a failed edit or a
    ///   failed load.  Empty when there is nothing to report.
    /// </summary>
    private string ErrorMessage { get; set; } = string.Empty;

    /// <summary>
    ///   Gets or sets the @key of the file chooser.  Changing it after every load makes
    ///   Blazor create a fresh file input, so choosing the same file again (e.g. after
    ///   fixing it) still triggers a load.
    /// </summary>
    private int FileInputKey { get; set; } = 0;

    /// <summary>
    ///   Gets or sets the selected choice of the "Dependencies" selector.
    /// </summary>
    private TraceMode Mode { get; set; } = TraceMode.Direct;

    /// <summary>
    ///   Gets or sets the dependency trace of the selected cell, which decides the
    ///   highlight colors in the grid.  Recomputed by <see cref="UpdateTrace"/>
    ///   whenever the selection, the spreadsheet, or <see cref="Mode"/> changes.
    /// </summary>
    private DependencyTrace Trace { get; set; } = DependencyTrace.None;

    /// <summary>
    ///   Builds the table of all grid cell names.
    /// </summary>
    /// <returns> The names, indexed [row, col]: [0, 0] is "A1". </returns>
    private static string[,] BuildCellNames()
    {
        string[,] names = new string[Rows, Cols];
        for ( int row = 0; row < Rows; row++ )
        {
            for ( int col = 0; col < Cols; col++ )
            {
                names[row, col] = $"{(char)( 'A' + col )}{row + 1}";
            }
        }

        return names;
    }

    /// <summary>
    ///   Returns the name of the cell at the given zero-based grid coordinates.
    /// </summary>
    /// <param name="row"> The zero-based row (0 is row 1). </param>
    /// <param name="col"> The zero-based column (0 is column A). </param>
    /// <returns> The cell name, e.g. (0, 0) gives "A1". </returns>
    private static string CellName( int row, int col )
    {
        return CellNames[row, col];
    }

    /// <summary>
    ///   Converts a cell name to zero-based grid coordinates, if the cell is on the
    ///   grid.  This is the single place that decides which names are "in the grid":
    ///   one letter A-Z followed by a row number 1-50 with no leading zero.  Case is
    ///   ignored, so "b7" and "B7" are the same cell.
    /// </summary>
    /// <param name="name"> A cell name such as "B7". </param>
    /// <param name="row"> The zero-based row, if the method returns true. </param>
    /// <param name="col"> The zero-based column, if the method returns true. </param>
    /// <returns> True if the name is a cell on this grid; false otherwise (e.g. "AA1", "A51", "A0", "A01"). </returns>
    private static bool TryGetCoordinates( string name, out int row, out int col )
    {
        row = -1;
        col = -1;

        if ( name.Length < 2 )
        {
            return false;
        }

        char letter = char.ToUpperInvariant( name[0] );
        string digits = name[1..];

        if ( letter < 'A' || letter >= 'A' + Cols )
        {
            return false;
        }

        if ( digits[0] == '0' || !digits.All( char.IsAsciiDigit ) || !int.TryParse( digits, out int rowNumber ) )
        {
            return false;
        }

        if ( rowNumber < 1 || rowNumber > Rows )
        {
            return false;
        }

        row = rowNumber - 1;
        col = letter - 'A';
        return true;
    }

    /// <summary>
    ///   Returns the text shown in a grid cell for the given cell value.
    /// </summary>
    /// <param name="value"> A string, a double, or a FormulaError. </param>
    /// <returns> The value's text, or "#ERROR" for a FormulaError. </returns>
    private static string DisplayText( object value )
    {
        return value switch
        {
            FormulaError => "#ERROR",
            double number => number.ToString(),
            _ => value.ToString() ?? string.Empty,
        };
    }

    /// <summary>
    ///   Returns the text a user would type to recreate the given cell contents, so
    ///   it can be shown (and edited) in the contents box.
    /// </summary>
    /// <param name="contents"> A string, a double, or a Formula. </param>
    /// <returns> The string itself, the double's text, or "=" followed by the formula. </returns>
    private static string ContentsToText( object contents )
    {
        return contents switch
        {
            Formula.Formula formula => "=" + formula,
            double number => number.ToString(),
            _ => contents.ToString() ?? string.Empty,
        };
    }

    /// <summary>
    ///   Returns the CSS classes for one grid cell: its value kind, its relation to
    ///   the selected cell (dependency highlighting), plus "selected" for the
    ///   selected cell.
    /// </summary>
    /// <param name="row"> The zero-based row. </param>
    /// <param name="col"> The zero-based column. </param>
    /// <returns> A space-separated list of CSS class names. </returns>
    private string CellCssClass( int row, int col )
    {
        string kind = CellKinds[row, col] switch
        {
            CellKind.Number => "cell-number",
            CellKind.Error => "cell-error",
            _ => "cell-text",
        };

        if ( row == SelectedRow && col == SelectedCol )
        {
            return kind + " selected";
        }

        string trace = TraceCssClass( Trace.RoleOf( CellName( row, col ) ) );
        return trace.Length == 0 ? kind : kind + " " + trace;
    }

    /// <summary>
    ///   Returns the CSS class that colors a cell (or a name in the dependency bar)
    ///   with the given role: blue for cells the selected cell uses, orange for cells
    ///   that use it, a lighter shade when the relation is only indirect.
    /// </summary>
    /// <param name="role"> The cell's relation to the selected cell. </param>
    /// <returns> A CSS class name, or "" for <see cref="TraceRole.None"/>. </returns>
    private static string TraceCssClass( TraceRole role )
    {
        return role switch
        {
            TraceRole.DirectPrecedent => "trace-uses",
            TraceRole.IndirectPrecedent => "trace-uses-indirect",
            TraceRole.DirectDependent => "trace-used-by",
            TraceRole.IndirectDependent => "trace-used-by-indirect",
            _ => string.Empty,
        };
    }

    /// <summary>
    ///   Recomputes <see cref="Trace"/> for the selected cell and the current
    ///   <see cref="Mode"/>.
    /// </summary>
    private void UpdateTrace()
    {
        Trace = Mode == TraceMode.Off
            ? DependencyTrace.None
            : DependencyTrace.For( Sheet, SelectedName, includeIndirect: Mode == TraceMode.All );
    }

    /// <summary>
    ///   Handler for clicking a cell name in the dependency bar: selects that cell,
    ///   scrolls the grid so it is visible, and puts the focus in the contents box.
    ///   This lets the user walk along a chain of formulas.
    /// </summary>
    /// <param name="name"> The name of the cell to go to. </param>
    /// <returns> A task that completes when the cell is visible and the box has focus. </returns>
    private async Task GoToCell( string name )
    {
        if ( !TryGetCoordinates( name, out int row, out int col ) )
        {
            return;
        }

        SelectCell( row, col );
        await JsRuntime.InvokeVoidAsync( "scrollCellIntoView", CellElementId( row, col ) );
        await JsRuntime.InvokeVoidAsync( "focusElement", ContentsInputId );
    }

    /// <summary>
    ///   Returns the HTML id of a grid cell, used to scroll it into view.
    /// </summary>
    /// <param name="row"> The zero-based row. </param>
    /// <param name="col"> The zero-based column. </param>
    /// <returns> The id, e.g. "cell-A1". </returns>
    private static string CellElementId( int row, int col )
    {
        return "cell-" + CellName( row, col );
    }

    /// <summary>
    ///   Copies the named cell's current value from the spreadsheet into the grid's
    ///   backing store.  Cells that are not on the grid are ignored.
    /// </summary>
    /// <param name="name"> The (normalized) name of the cell to redraw. </param>
    private void RefreshCell( string name )
    {
        if ( !TryGetCoordinates( name, out int row, out int col ) )
        {
            return;
        }

        object value = Sheet.GetCellValue( name );
        CellsBackingStore[row, col] = DisplayText( value );
        CellKinds[row, col] = value switch
        {
            FormulaError => CellKind.Error,
            double => CellKind.Number,
            _ => CellKind.Text,
        };
    }

    /// <summary>
    ///   Clears the grid and redraws every non-empty cell of the spreadsheet.  Used
    ///   after a whole new spreadsheet has been loaded.
    /// </summary>
    private void RefreshAllCells()
    {
        CellsBackingStore = new string[Rows, Cols];
        CellKinds = new CellKind[Rows, Cols];

        foreach ( string name in Sheet.GetNamesOfAllNonemptyCells() )
        {
            RefreshCell( name );
        }
    }

    /// <summary>
    ///   Makes the given cell the selected cell, shows its contents in the contents
    ///   box (discarding any edit that was not set), and clears the error message.
    /// </summary>
    /// <param name="row"> The zero-based row. </param>
    /// <param name="col"> The zero-based column. </param>
    private void SelectCell( int row, int col )
    {
        SelectedRow = row;
        SelectedCol = col;
        ContentsText = ContentsToText( Sheet.GetCellContents( SelectedName ) );
        ErrorMessage = string.Empty;
        UpdateTrace();
    }

    /// <summary>
    /// Handler for when a cell is clicked: selects it and puts the keyboard focus in
    /// the contents box, so the user can start typing right away.
    /// </summary>
    /// <param name="row">The row component of the cell's coordinates</param>
    /// <param name="col">The column component of the cell's coordinates</param>
    /// <returns> A task that completes when the contents box has focus. </returns>
    private async Task CellClicked( int row, int col )
    {
        SelectCell( row, col );
        await JsRuntime.InvokeVoidAsync( "focusElement", ContentsInputId );
    }

    /// <summary>
    ///   Handles key presses in the contents box: Enter sets the contents of the
    ///   selected cell, Escape throws the edit away.
    /// </summary>
    /// <param name="e"> The keyboard event. </param>
    private void HandleContentsKeyDown( KeyboardEventArgs e )
    {
        if ( e.Key == "Enter" )
        {
            CommitContents();
        }
        else if ( e.Key == "Escape" )
        {
            SelectCell( SelectedRow, SelectedCol );
        }
    }

    /// <summary>
    ///   <para>
    ///     Sends the text in the contents box to the selected cell.
    ///   </para>
    ///   <para>
    ///     On success, every cell the spreadsheet reports as changed (the cell itself
    ///     and all of its direct and indirect dependents) is redrawn, and the contents
    ///     box shows the contents as the spreadsheet stored them (e.g. "=a1+1" becomes
    ///     "=A1+1").
    ///   </para>
    ///   <para>
    ///     On failure (an invalid formula, a formula that uses a cell outside the grid,
    ///     or a circular dependency) an error message is shown and nothing else changes:
    ///     the spreadsheet rejects the edit before modifying anything, and the typed
    ///     text is left in the box so the user can fix it.
    ///   </para>
    /// </summary>
    private void CommitContents()
    {
        try
        {
            // The spreadsheet itself accepts names like AA1 or A100, so check the
            // grid bounds here, before the spreadsheet is touched.
            if ( ContentsText.StartsWith( '=' ) )
            {
                Formula.Formula formula = new( ContentsText[1..] );
                foreach ( string variable in formula.GetVariables() )
                {
                    if ( !TryGetCoordinates( variable, out _, out _ ) )
                    {
                        throw new FormulaFormatException(
                            $"{variable} is not a cell in this spreadsheet (cells are A1 to {Alphabet[Cols - 1]}{Rows})." );
                    }
                }
            }

            IList<string> changed = Sheet.SetContentsOfCell( SelectedName, ContentsText );
            foreach ( string name in changed )
            {
                RefreshCell( name );
            }

            ContentsText = ContentsToText( Sheet.GetCellContents( SelectedName ) );
            ErrorMessage = string.Empty;

            // The cell's formula (and so its dependencies) may have changed.
            UpdateTrace();
        }
        catch ( FormulaFormatException e )
        {
            ErrorMessage = $"Invalid formula: {e.Message}";
        }
        catch ( CircularException )
        {
            ErrorMessage = $"Circular dependency: {SelectedName} would end up depending on itself.";
        }
        catch ( InvalidNameException )
        {
            // Can not happen for a cell on the grid, but never crash the page.
            ErrorMessage = $"{SelectedName} is not a valid cell name.";
        }
    }

    /// <summary>
    ///   Returns a cell (or a cell used in a formula) of the given spreadsheet that is
    ///   not on this grid, or null if there is none.  A loaded file is only accepted
    ///   when this returns null, so that formulas never refer to cells the user can
    ///   not see.
    /// </summary>
    /// <param name="sheet"> The spreadsheet to check. </param>
    /// <returns> The first offending cell name found, or null. </returns>
    private static string? FindCellOutsideGrid( Spreadsheet sheet )
    {
        foreach ( string name in sheet.GetNamesOfAllNonemptyCells() )
        {
            if ( !TryGetCoordinates( name, out _, out _ ) )
            {
                return name;
            }

            if ( sheet.GetCellContents( name ) is Formula.Formula formula )
            {
                string? outside = formula.GetVariables().FirstOrDefault( v => !TryGetCoordinates( v, out _, out _ ) );
                if ( outside is not null )
                {
                    return outside;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Saves the current spreadsheet, by providing a download of a file
    /// containing the json representation of the spreadsheet.
    /// </summary>
    /// <returns> A task that completes when the browser has been asked to download the file. </returns>
    private async Task SaveFile()
    {
        string fileName = string.IsNullOrWhiteSpace( FileSaveName ) ? "Spreadsheet.sprd" : FileSaveName.Trim();
        await JsRuntime.InvokeVoidAsync( "downloadFile", fileName, Sheet.GetJson() );
    }

    /// <summary>
    /// This method will run when the file chooser is used, for loading a file.
    /// Uploads a file containing a json representation of a spreadsheet, and
    /// replaces the current sheet with the loaded one.
    /// </summary>
    /// <remarks>
    ///   The file is loaded into a new <see cref="Spreadsheet"/> first and checked
    ///   against the grid; the current spreadsheet is only replaced if both succeed.
    ///   A bad file therefore never destroys the user's current work.
    /// </remarks>
    /// <param name="args">The event arguments, which contains the selected file</param>
    /// <returns> A task that completes when the file has been loaded (or rejected). </returns>
    private async Task HandleFileChooser( InputFileChangeEventArgs args )
    {
        IBrowserFile file = args.File;

        try
        {
            using var stream = file.OpenReadStream( MaxLoadFileBytes );
            using var reader = new StreamReader( stream );

            // fileContent will contain the contents of the loaded file
            string fileContent = await reader.ReadToEndAsync();

            Spreadsheet loaded = new();
            loaded.LoadFromJson( fileContent );

            string? outside = FindCellOutsideGrid( loaded );
            if ( outside is not null )
            {
                ErrorMessage = $"Could not load \"{file.Name}\": it uses cell {outside}, which is outside A1 to {Alphabet[Cols - 1]}{Rows}.";
                return;
            }

            Sheet = loaded;
            FileSaveName = file.Name;
            RefreshAllCells();
            SelectCell( SelectedRow, SelectedCol );
        }
        catch ( SpreadsheetReadWriteException e )
        {
            ErrorMessage = $"Could not load \"{file.Name}\": {e.Message}";
        }
        catch ( Exception e )
        {
            // e.g. the file is too large or the upload was interrupted.
            Debug.WriteLine( "an error occurred while loading the file..." + e );
            ErrorMessage = $"Could not read \"{file.Name}\": {e.Message}";
        }
        finally
        {
            FileInputKey++;
        }
    }
}
