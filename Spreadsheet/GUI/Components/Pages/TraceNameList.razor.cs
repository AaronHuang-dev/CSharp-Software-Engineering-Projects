// <copyright file="TraceNameList.razor.cs" company="UofU-CS3500">
// Copyright (c) 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang </authors>
// <date> 2026-10-26 </date>

using Microsoft.AspNetCore.Components;

namespace GUI.Components.Pages;

/// <summary>
///   <para>
///     A list of cell names for the dependency bar of the spreadsheet page, e.g. the
///     cells the selected cell uses.  Direct names come first, then the indirect ones
///     after "indirectly:".  Each name is a button; clicking it raises
///     <see cref="OnNameClicked"/> so the page can jump to that cell.
///   </para>
///   <para>
///     At most <see cref="MaxNames"/> names are shown; the rest are summarized as
///     "+N more" so a cell used by hundreds of others does not flood the page.
///   </para>
/// </summary>
public partial class TraceNameList
{
    /// <summary> Gets or sets the directly related cells, in display order. </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<string> Direct { get; set; } = [];

    /// <summary> Gets or sets the indirectly related cells, in display order. </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<string> Indirect { get; set; } = [];

    /// <summary> Gets or sets the CSS class that colors the direct names. </summary>
    [Parameter]
    public string DirectCss { get; set; } = string.Empty;

    /// <summary> Gets or sets the CSS class that colors the indirect names. </summary>
    [Parameter]
    public string IndirectCss { get; set; } = string.Empty;

    /// <summary> Gets or sets the text shown when there are no names at all. </summary>
    [Parameter]
    public string EmptyText { get; set; } = "none";

    /// <summary> Gets or sets the most names to show (direct ones first). </summary>
    [Parameter]
    public int MaxNames { get; set; } = 12;

    /// <summary> Gets or sets the callback run with the name of a clicked cell. </summary>
    [Parameter]
    public EventCallback<string> OnNameClicked { get; set; }

    /// <summary> Gets the direct names that fit within <see cref="MaxNames"/>. </summary>
    private List<string> ShownDirect => Direct.Take( MaxNames ).ToList();

    /// <summary> Gets the indirect names that fit in the room the direct ones left. </summary>
    private List<string> ShownIndirect => Indirect.Take( Math.Max( 0, MaxNames - Direct.Count ) ).ToList();

    /// <summary> Gets how many names are not shown. </summary>
    private int HiddenCount => Math.Max( 0, Direct.Count + Indirect.Count - MaxNames );
}
