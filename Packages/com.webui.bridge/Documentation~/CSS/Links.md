# CSS Links & Hyperlink Styling in WebUI Bridge

WebUI Bridge provides native support for HTML `<a>` link elements, CSS link pseudo-classes (`:link`, `:visited`, `:hover`, `:active`), and standard W3C cascade ordering within Unity UI Toolkit.

---

## 1. HTML Link Elements (`<a>`)

Links in HTML documents are declared using the standard `<a>` anchor tag:

```html
<a href="https://example.com" target="_blank" id="externalLink" class="btn-link">
    Visit Example
</a>

<a href="#home" class="nav-link" id="homeLink">
    Home
</a>
```

### Supported Attributes

| Attribute | Status | Description |
| :--- | :--- | :--- |
| `href` | **SUPPORTED** | Specifies the URL, anchor target, or mailto link. |
| `target` | **SUPPORTED** | Supports `_blank` (opens external browser), `_self` (default). |
| `id` | **SUPPORTED** | Unique element identifier matching `#id` and `#id:hover` selectors. |
| `class` | **SUPPORTED** | Class token list matching `.class` and `.class:hover` selectors. |
| `title` | **SUPPORTED** | Tooltip/title attribute stored on DOM node. |
| `style` | **SUPPORTED** | Inline style declaration with highest CSS specificity. |

---

## 2. CSS Link Pseudo-Classes

WebUI Bridge supports the four standard CSS link pseudo-classes:

```css
/* Unvisited link */
a:link {
    color: #ff1493; /* hotpink */
    background-color: #ffff00; /* yellow */
    text-decoration: none;
}

/* Visited link */
a:visited {
    color: #008000; /* green */
    background-color: #00ffff; /* cyan */
    text-decoration: none;
}

/* Mouse over link */
a:hover {
    color: #ff69b4; /* hotpink */
    background-color: #90ee90; /* lightgreen */
    text-decoration: underline;
}

/* Selected/Active link (on click/press) */
a:active {
    color: #0000ff; /* blue */
    background-color: #ff1493; /* hotpink */
    text-decoration: underline;
}
```

### Pseudo-Class Matching Rules

- **`:link`**: Matches `<a>` elements that have an `href` attribute and have not yet been activated/visited (`!element.IsVisited`).
- **`:visited`**: Matches `<a>` elements that have an `href` attribute and have been activated/visited (`element.IsVisited == true`).
- **`:hover`**: Matches any element currently hovered by the pointer (`element.IsHovered == true`).
- **`:active`**: Matches any element currently pressed/clicked by the pointer (`element.IsActive == true`).

---

## 3. CSS Cascade & Recommended Order (LVHA)

Per W3C CSS specifications, `:link`, `:visited`, `:hover`, and `:active` pseudo-classes have identical specificity `(0, 0, 1, 1)`. Therefore, subsequent rules in stylesheet order override earlier rules.

The recommended LVHA order is:

1. **`a:link`**
2. **`a:visited`**
3. **`a:hover`**
4. **`a:active`**

```css
/* Correct LVHA order */
a:link { color: red; }
a:visited { color: green; }
a:hover { color: hotpink; }
a:active { color: blue; }
```

---

## 4. Supported CSS Properties on Links

| CSS Property | Status | Description in WebUI Bridge |
| :--- | :--- | :--- |
| `color` | **SUPPORTED** | Full support for named colors, hex (`#rrggbb`), `rgb()`, `rgba()`, `hsl()`, `hsla()`. Dynamic updates on hover/active. |
| `background-color` | **SUPPORTED** | Native UI Toolkit background color updates immediately on state transitions. |
| `font-size` | **SUPPORTED** | Font sizes in `px`, `pt`, `%`, `em`, `rem`. |
| `font-family` | **SUPPORTED** | Native Unity font assets, Google Web Fonts, and font family stacks. |
| `font-weight` | **SUPPORTED** | `normal`, `bold`, `100`–`900` font weight mappings. |
| `text-decoration` | **SUPPORTED** | `none`, `underline`, `line-through`, `overline`, `text-decoration-color`, `text-decoration-style` (`solid`, `double`, `dotted`, `dashed`, `wavy`), and `text-decoration-thickness`. |
| `opacity` | **SUPPORTED** | Smooth alpha transparency on the link element. |
| `border` / `border-radius` | **SUPPORTED** | Full box model border widths, styles, colors, and rounded corners. |
| `padding` / `margin` | **SUPPORTED** | 1, 2, 3, 4-value box model spacing syntax. |
| `cursor` | **SUPPORTED** | Automatically defaults to `pointer` for links; customizable via `cursor: default / pointer / grab / etc.`. |

---

## 5. JavaScript DOM Integration

Link elements participate in the standard W3C DOM Event architecture:

```javascript
var myLink = document.getElementById("homeLink");

myLink.addEventListener("click", function(event) {
    console.log("Home link clicked!");
    
    // Prevent default navigation if needed
    // event.preventDefault();
    
    // Stop propagation if needed
    // event.stopPropagation();
});
```

- **`addEventListener('click', ...)`**: Registers standard click handlers.
- **`event.preventDefault()`**: Suppresses external browser URL opening or navigation actions.
- **`event.stopPropagation()`**: Halts event bubbling to parent containers.

---

## 6. Performance & Dynamic Recomputation

WebUI Bridge employs a targeted dirty-state architecture:
- When a pointer enters or exits a link, only the affected `Element` computed style and its associated `VisualElement` are re-evaluated.
- Full DOM reconstruction and stylesheet re-parsing are avoided, ensuring 60+ FPS responsive UI interactions.

---

## 7. Compatibility & Limitations Matrix

| Feature | Support Level | Notes |
| :--- | :--- | :--- |
| `<a>` HTML Tag | **SUPPORTED** | Renders as UI Toolkit Label or container VisualElement. |
| `href` URL Navigation | **SUPPORTED** | External links (`http://`, `https://`, `mailto:`) launch via `Application.OpenURL`. |
| `:link` Pseudo-Class | **SUPPORTED** | Matches unvisited links with `href`. |
| `:visited` Pseudo-Class | **SUPPORTED** | Matches links activated during the current session (`IsVisited`). |
| `:hover` Pseudo-Class | **SUPPORTED** | Immediate state updates on pointer enter/leave. |
| `:active` Pseudo-Class | **SUPPORTED** | Immediate state updates on pointer down/up. |
| Compound Selectors (`a.btn:hover`, `a#id:active`) | **SUPPORTED** | Fully parsed and matched by SelectorEngine. |
| Descendant Combinators (`.nav a:hover`) | **SUPPORTED** | Fully parsed and matched by SelectorEngine. |
| Cross-Session Visited History Storage | **NOT SUPPORTED** | WebUI Bridge does not access OS browser history for security and sandboxing reasons. Visited status is maintained per runtime session. |
| HTML `<area>` Image Map Navigation | **PARTIALLY SUPPORTED** | Pseudo-class matching supported; polygon image map layout not implemented. |
