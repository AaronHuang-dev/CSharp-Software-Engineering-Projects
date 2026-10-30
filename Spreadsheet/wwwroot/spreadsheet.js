// Helper functions called from SpreadsheetPage.razor.cs through IJSRuntime.
//
// These used to live in a <script> block inside SpreadsheetPage.razor.  Blazor's
// enhanced navigation does not run <script> blocks in page content, so after
// going About -> Spreadsheet through the menu they were undefined and the page
// failed.  Loading them from App.razor makes them available on every page.

function focusElement(id) {
    console.log(`looking for: ${id}`);
    var element = document.getElementById(id);
    if (element) {
        console.log(`focusing element: ${id} ${element}`)
        element.focus();
    }
}

window.addKeyPressListener = function (dotNetObject) {
    console.log("registering key press event handler");
    document.addEventListener('keydown', function (event) {
        console.log(`got key: ${event.key}`);
        if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(event.key)) {
            event.preventDefault(); // Prevent arrow keys from scrolling
        }
        dotNetObject.invokeMethodAsync('HandleKeyPress', event.key);
    });
};

function downloadFile(fileName, fileContent) {
    console.log(`download file ${fileName}`);
    // Create a blob with the file content
    const blob = new Blob([fileContent], { type: "text/plain" });

    // Create a link element
    const a = document.createElement("a");
    a.href = URL.createObjectURL(blob);
    a.download = fileName;

    // Append the anchor element to the body
    document.body.appendChild(a);

    // Click the link to trigger download
    a.click();

    // Remove the anchor element from the DOM
    document.body.removeChild(a);
}

// Scrolls the grid (only as much as needed) so the element with the given id is
// visible.  Used when a cell name in the dependency bar is clicked.
function scrollCellIntoView(id) {
    const element = document.getElementById(id);
    if (element) {
        element.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    }
}
