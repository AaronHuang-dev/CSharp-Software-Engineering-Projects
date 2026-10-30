// <copyright file="DependencyTrace.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang and Yujie Chen</authors>
// <date> 2026-10-26 </date>

using Spreadsheets;

namespace GUI;

/// <summary>
///   How a cell is related to the cell being traced.
/// </summary>
public enum TraceRole
{
    /// <summary> Not related to the traced cell (or it is the traced cell itself). </summary>
    None,

    /// <summary> The traced cell's formula uses this cell. </summary>
    DirectPrecedent,

    /// <summary> The traced cell uses this cell, but only through other cells. </summary>
    IndirectPrecedent,

    /// <summary> This cell's formula uses the traced cell. </summary>
    DirectDependent,

    /// <summary> This cell uses the traced cell, but only through other cells. </summary>
    IndirectDependent,
}

/// <summary>
///   <para>
///     The result of tracing one cell's dependencies (the additional feature of PS7):
///     which cells it uses (its <i>precedents</i>) and which cells use it (its
///     <i>dependents</i>), each split into direct and indirect.
///   </para>
///   <para>
///     Example: if B1 = <c>=A1*2</c> and C1 = <c>=B1+1</c>, tracing B1 gives
///     direct precedent A1 and direct dependent C1; tracing C1 with indirect
///     cells included gives direct precedent B1 and indirect precedent A1.
///   </para>
///   <para>
///     A trace is an immutable snapshot: after the spreadsheet changes, compute a
///     new one with <see cref="For"/>.
///   </para>
/// </summary>
public sealed class DependencyTrace
{
    /// <summary>
    ///   The role of every cell related to the traced cell.  Cells that are not keys
    ///   have role <see cref="TraceRole.None"/>.  Keys are normalized (upper-case) names.
    /// </summary>
    private readonly Dictionary<string, TraceRole> roles;

    /// <summary>
    ///   Initializes a new instance of the <see cref="DependencyTrace"/> class.
    /// </summary>
    /// <param name="cell"> The traced cell, or null for an empty trace. </param>
    /// <param name="roles"> The role of every related cell. </param>
    private DependencyTrace( string? cell, Dictionary<string, TraceRole> roles )
    {
        Cell = cell;
        this.roles = roles;

        DirectPrecedents = NamesWithRole( TraceRole.DirectPrecedent );
        IndirectPrecedents = NamesWithRole( TraceRole.IndirectPrecedent );
        DirectDependents = NamesWithRole( TraceRole.DirectDependent );
        IndirectDependents = NamesWithRole( TraceRole.IndirectDependent );
    }

    /// <summary>
    ///   Gets a trace that highlights nothing (used when the feature is switched off).
    /// </summary>
    public static DependencyTrace None { get; } = new( null, new Dictionary<string, TraceRole>() );

    /// <summary>
    ///   Gets the normalized name of the traced cell, or null for <see cref="None"/>.
    /// </summary>
    public string? Cell { get; }

    /// <summary> Gets the cells the traced cell's formula uses, in reading order. </summary>
    public IReadOnlyList<string> DirectPrecedents { get; }

    /// <summary> Gets the cells the traced cell uses only through other cells, in reading order. </summary>
    public IReadOnlyList<string> IndirectPrecedents { get; }

    /// <summary> Gets the cells whose formulas use the traced cell, in reading order. </summary>
    public IReadOnlyList<string> DirectDependents { get; }

    /// <summary> Gets the cells that use the traced cell only through other cells, in reading order. </summary>
    public IReadOnlyList<string> IndirectDependents { get; }

    /// <summary>
    ///   Traces the dependencies of one cell.
    /// </summary>
    /// <param name="sheet"> The spreadsheet to look in. </param>
    /// <param name="cell"> The cell to trace (any letter case). </param>
    /// <param name="includeIndirect">
    ///   False to find only the cells directly used by / directly using the cell;
    ///   true to also follow the dependencies all the way through.
    /// </param>
    /// <returns> The trace of the cell. </returns>
    /// <exception cref="InvalidNameException"> If the cell name is invalid. </exception>
    public static DependencyTrace For( Spreadsheet sheet, string cell, bool includeIndirect )
    {
        string start = cell.ToUpperInvariant();
        Dictionary<string, TraceRole> roles = new();

        // Walking "used by" edges finds precedents; walking "using" edges finds
        // dependents.  The two never overlap, because the spreadsheet does not allow
        // circular dependencies (a cell that was both would depend on itself).
        AddReachable( start, sheet.GetCellsUsedBy, includeIndirect,
            TraceRole.DirectPrecedent, TraceRole.IndirectPrecedent, roles );
        AddReachable( start, sheet.GetCellsUsing, includeIndirect,
            TraceRole.DirectDependent, TraceRole.IndirectDependent, roles );

        return new DependencyTrace( start, roles );
    }

    /// <summary>
    ///   Returns how the named cell is related to the traced cell.
    /// </summary>
    /// <param name="name"> A normalized (upper-case) cell name. </param>
    /// <returns> The cell's role, or <see cref="TraceRole.None"/>. </returns>
    public TraceRole RoleOf( string name )
    {
        return roles.TryGetValue( name, out TraceRole role ) ? role : TraceRole.None;
    }

    /// <summary>
    ///   Breadth-first search from <paramref name="start"/>, following <paramref name="next"/>.
    ///   Cells one step away get <paramref name="directRole"/>; cells further away get
    ///   <paramref name="indirectRole"/>.  Because the search is breadth-first, a cell
    ///   reachable both directly and through other cells is always marked direct.
    /// </summary>
    /// <param name="start"> The traced cell (normalized). </param>
    /// <param name="next"> Gives the cells one step away from a cell. </param>
    /// <param name="includeIndirect"> Whether to go beyond one step. </param>
    /// <param name="directRole"> The role for cells one step away. </param>
    /// <param name="indirectRole"> The role for cells further away. </param>
    /// <param name="roles"> Where the roles are recorded. </param>
    private static void AddReachable(
        string start,
        Func<string, IEnumerable<string>> next,
        bool includeIndirect,
        TraceRole directRole,
        TraceRole indirectRole,
        Dictionary<string, TraceRole> roles )
    {
        HashSet<string> visited = new() { start };
        Queue<string> toVisit = new();

        foreach ( string name in next( start ) )
        {
            if ( visited.Add( name ) )
            {
                roles[name] = directRole;
                toVisit.Enqueue( name );
            }
        }

        if ( !includeIndirect )
        {
            return;
        }

        while ( toVisit.Count > 0 )
        {
            foreach ( string name in next( toVisit.Dequeue() ) )
            {
                if ( visited.Add( name ) )
                {
                    roles[name] = indirectRole;
                    toVisit.Enqueue( name );
                }
            }
        }
    }

    /// <summary>
    ///   Returns the names with the given role in reading order: by row, then by column
    ///   (A1, B1, A2, ...), rather than string order (which would put A10 before A2).
    /// </summary>
    /// <param name="role"> The role to look for. </param>
    /// <returns> The sorted names. </returns>
    private List<string> NamesWithRole( TraceRole role )
    {
        return roles.Where( pair => pair.Value == role )
                    .Select( pair => pair.Key )
                    .OrderBy( RowNumber )
                    .ThenBy( name => ColumnLetters( name ).Length )
                    .ThenBy( ColumnLetters, StringComparer.Ordinal )
                    .ToList();
    }

    /// <summary> Returns the letters of a cell name, e.g. "AB" for "AB12". </summary>
    /// <param name="name"> A valid cell name. </param>
    /// <returns> The leading letters. </returns>
    private static string ColumnLetters( string name )
    {
        return new string( name.TakeWhile( char.IsLetter ).ToArray() );
    }

    /// <summary> Returns the row number of a cell name, e.g. 12 for "AB12". </summary>
    /// <param name="name"> A valid cell name. </param>
    /// <returns> The row number (very long numbers sort last). </returns>
    private static long RowNumber( string name )
    {
        return long.TryParse( name.AsSpan( ColumnLetters( name ).Length ), out long row ) ? row : long.MaxValue;
    }
}
