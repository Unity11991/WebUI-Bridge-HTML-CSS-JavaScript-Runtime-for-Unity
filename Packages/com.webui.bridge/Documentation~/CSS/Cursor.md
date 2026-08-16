# CSS Cursor Property

WebUI Bridge provides complete support for the CSS `cursor` property, mapping standard W3C CSS cursor values to high-resolution, pixel-accurate Unity cursor textures and hardware cursor modes.

---

## 1. Syntax & Overview

```css
/* Keyword values */
.custom-item {
    cursor: pointer;
}

.draggable-panel {
    cursor: move;
}

.table-cell {
    cursor: cell;
}
```

Inline HTML attribute styling:
```html
<span style="cursor: crosshair">crosshair</span>
<span style="cursor: wait">wait</span>
<span style="cursor: progress">progress</span>
<span style="cursor: help">help</span>
```

---

## 2. Supported Cursor Types

| CSS Cursor | Visual Appearance | Typical Usage |
| :--- | :--- | :--- |
| `auto` / `default` | Standard OS platform arrow | Default pointer |
| `pointer` / `hand` | Hand with pointing index finger | Hyperlinks, buttons, interactive controls |
| `crosshair` | Precise centered crosshair (`+`) | Selection tools, drawing canvases, reticles |
| `text` / `vertical-text` | I-beam text insertion marker | Selectable / editable text inputs & textareas |
| `move` / `all-scroll` | 4-directional omni arrow (`▲ ◄ ► ▼`) | Draggable windows, repositionable objects |
| `help` | Arrow pointer with question mark (`?`) | Tooltips, help links, info popups |
| `wait` | Hourglass / Watch | Blocking asynchronous tasks |
| `progress` | Arrow pointer with hourglass/spinner | Background loading operations |
| `not-allowed` / `no-drop`| Circle with diagonal slash (🚫) | Disabled elements, invalid drop targets |
| `n-resize` / `s-resize` / `ns-resize` / `row-resize` | Vertical double-headed arrow (`▲|▼`) | Vertical resizing handles, table rows |
| `e-resize` / `w-resize` / `ew-resize` / `col-resize` | Horizontal double-headed arrow (`◄—►`) | Horizontal resizing handles, splitters |
| `ne-resize` / `sw-resize` / `nesw-resize` | Diagonal arrow (↗↙) | Corner resizing (bottom-left / top-right) |
| `nw-resize` / `se-resize` / `nwse-resize` | Diagonal arrow (↖↘) | Corner resizing (top-left / bottom-right) |
| `grab` | Open hand (✋) | Draggable items before grab |
| `grabbing` | Closed fist (✊) | Items currently being dragged |
| `zoom-in` | Magnifying glass with plus (`+`) | Zoom in viewport |
| `zoom-out` | Magnifying glass with minus (`-`) | Zoom out viewport |
| `copy` / `alias` | Arrow pointer with plus (`+`) | Copy / duplicate drop target |
| `cell` | Thick table cell cross (`✛`) | Spreadsheet / grid cell selection |
| `none` | Fully invisible cursor | Immersive games, custom in-game reticles |

---

## 3. Interactive State Lifecycle

1. **Hover Entry (`PointerEnterEvent`)**:
   - Evaluates computed and inline `cursor` style.
   - Automatically loads and assigns the pixel-accurate cursor texture and hotspot through `Cursor.SetCursor(texture, hotspot, CursorMode.Auto)`.
2. **Hover Exit (`PointerLeaveEvent`)**:
   - Calls `WebUICursorEngine.ResetCursor()`, immediately restoring the OS default cursor (`Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto)`).
3. **Parent Style Inheritance**:
   - Child elements inherit cursor styles from parent containers (`div`, `section`, `table`, etc.) according to CSS cascade specifications unless overridden.

---

## 4. Unity Scripting API

You can programmatically set or reset cursors via C#:

```csharp
using WebUIBridge.Runtime.Rendering;

// Explicitly change cursor
WebUICursorEngine.SetCursor("pointer");
WebUICursorEngine.SetCursor("crosshair");
WebUICursorEngine.SetCursor("wait");

// Query current cursor name
string current = WebUICursorEngine.CurrentCursor;

// Restore default OS cursor
WebUICursorEngine.ResetCursor();
```
