# WebUI Bridge — HTML, CSS & JavaScript Runtime for Unity UI Toolkit

[![Unity](https://img.shields.io/badge/Unity-2021.3%2B%20%7C%206.0%2B-blue.svg)](https://unity.com/)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](https://github.com/Unity11991/WebUI-Bridge-HTML-CSS-JavaScript-Runtime-for-Unity)

**WebUI Bridge** is a lightweight, ultra-fast HTML5, CSS3, and ES6 JavaScript runtime engine designed specifically for **Unity UI Toolkit**. It allows game developers and UI designers to author high-performance Unity user interfaces using standard web markup, CSS stylesheets, and JavaScript logic without webviews or browser overhead.

---

## 🌟 Key Features

* **HTML5 DOM Engine**: Full DOM API support (`document.querySelector`, `querySelectorAll`, `addEventListener`, `createElement`, `appendChild`, `classList`, `style`).
* **Advanced CSS Borders, Outlines & Custom Vector Rendering**:
  * **Border Styles**: Full W3C `border-style` implementation: `solid`, `dotted`, `dashed`, `double`, 3D `groove`, 3D `ridge`, 3D `inset`, 3D `outset`, `none`, `hidden`.
  * **Outline Engine (`outline-style`)**: Comprehensive `outline-style` support (`dotted`, `dashed`, `solid`, `double`, 3D `groove`, 3D `ridge`, 3D `inset`, 3D `outset`, `none`, `hidden`), `outline-width`, `outline-color`, `outline-offset`, and `outline` shorthand.
  * **Multi-Side Shorthands**: 1, 2, 3, and 4-value syntax support for `border-style` (e.g. `border-style: dotted dashed solid double`), `border-width`, `border-color`, `margin`, and `padding`.
  * **Vector Painting**: Pixel-perfect vector rendering powered by Unity UI Toolkit `Painter* **CSS Text Formatting, Typography & Icons**:
  * **CSS Icons & Font Awesome**: Built-in `WebUIIconEngine` supporting Font Awesome (`fa`, `fas`, `far`, `fab`, `fa-solid`, `fa-regular`, `fa-brands`), hundreds of mapped web icons, sizing multipliers (`fa-xs` through `fa-10x`), `fa-fw` (fixed-width), `fa-border`, `fa-pull-left`/`right`, transforms (`fa-rotate-90/180/270`, `fa-flip-horizontal/vertical`), and inline icon embedding in `<button>`, `<p>`, `<h1>`, and `<a>`.
  * **CSS Text Color & Backgrounds**: Full `color` support across named colors, HEX, RGB, RGBA, HSL, HSLA, `inherit`, and `initial` with complete DOM cascading from `body` down to descendant labels.
  * **CSS Text Alignment & Direction**: Full support for `text-align` (`left`, `right`, `center`, `justify`, `start`, `end`), `text-align-last` (`auto`, `left`, `right`, `center`, `justify`, `start`, `end`), `vertical-align` (`baseline`, `sub`, `super`, `top`, `text-top`, `middle`, `bottom`, `text-bottom`, length/%), `direction` (`ltr`, `rtl`), and `unicode-bidi` (`normal`, `bidi-override`, `isolate-override`).
  * **CSS Text Decoration**: Comprehensive `text-decoration` shorthand and sub-properties: `text-decoration-line` (`none`, `underline`, `overline`, `line-through`, combinations), `text-decoration-color`, `text-decoration-style` (`solid`, `double`, `dotted`, `dashed`, `wavy` sinusoidal vectors), `text-decoration-thickness` (`auto`, `from-font`, length, `%`), default link underlines, and `text-decoration: none`.
  * **Text Transformation & Spacing**: `text-transform` (`uppercase`, `lowercase`, `capitalize`), `text-indent` (positive & negative), `letter-spacing`, `word-spacing`, `line-height`, `white-space` (`normal`, `nowrap`, `pre`, `pre-line`, `pre-wrap`, `break-spaces`), and `text-shadow` (multi-shadows, neon glows, blur radii).
  * **W3C CSS Font Loading API**: Comprehensive support for `FontFace` interface, `FontFaceSet` (`document.fonts`), `FontFaceSetLoadEvent`, dynamic font loading promises (`fontFace.load()`, `document.fonts.load()`), and font status management (`document.fonts.check()`, `document.fonts.ready`).
  * **Full W3C CSS Font Module**: Support for `font` shorthand (`font: [font-style] [font-variant] [font-weight] [font-stretch] font-size[/line-height] font-family`), `font-family`, `font-size`, `font-style`, `font-weight`, `font-width`/`font-stretch`, `font-variant` shorthands & sub-properties, `font-synthesis`, `font-palette`, and `font-size-adjust`.
* **CSS Box Model & Dimension Engine**:
  * **The 4 Box Model Layers**: Exact standard CSS box model geometry with Content, Padding, Border, and Margin layers.
  * **DOM Metric Properties**: Real-time JavaScript DOM calculation for `offsetWidth`, `offsetHeight`, `clientWidth`, `clientHeight`, `clientTop`, and `clientLeft`.
  * **Box Sizing & Margins**: `box-sizing` (`border-box`, `content-box`), vertical `margin` collapse between sibling block elements, auto margins for horizontal centering.
  * **Dimensions & Constraints**: `width`, `height`, `min-width`, `max-width`, `min-height`, `max-height` with keywords (`auto`, `fit-content`, `max-content`, `min-content`).
  * **Text Wrapping & Bounds**: Automatic multi-line text wrapping within inner content box bounds (`width - padding - border`) with zero container overflow.
* **CSS Background Engine**:
  * **`background-image: url(...)`**: Native support for project assets and external textures.
  * **`background-attachment`**: `fixed` (pins background to viewport frame) and `scroll` (scrolls with content layer).
  * **`background-repeat`**: `no-repeat`, `repeat`, `repeat-x`, `repeat-y`.
  * **`background-position`**: Keywords (`right top`, `center`, `left bottom`) and lengths/percentages (`50% 50%`, `10px 20px`).
* **HTML5 Canvas 2D & SVG Vector Engine**:
  * **`<canvas>` 2D Context**: Full `getContext('2d')` API (`fillRect`, `strokeRect`, `beginPath`, `arc`, `lineTo`, `fill`, `stroke`, `fillStyle`, `strokeStyle`, `clear`).
  * **SVG Vector Engine**: Direct inline `<svg>` rendering (`<path>`, `<rect>`, `<circle>`, `<ellipse>`, `<line>`, `<polyline>`, `<polygon>`).
* **HTML5 Audio & Video Media**:
  * **`<video>` & `<audio>`**: Native media element integration with Unity `VideoPlayer` and `AudioSource`, complete with JS control methods (`play()`, `pause()`, `volume`, `src`).
* **Modern Web APIs & Web Workers**:
  * **Web Workers**: Multi-threaded JS background execution (`new Worker()`, `postMessage()`, `onmessage`, `terminate()`).
  * **HTML5 Drag & Drop**: Native UI Toolkit drag-and-drop integration (`draggable="true"`, `ondragstart`, `ondragover`, `ondrop`, `dataTransfer`).
  * **Web Storage & APIs**: `localStorage`, `sessionStorage`, `navigator.geolocation`, and `EventSource` (SSE).
* **HTML5 Forms & Actions**:
  * Form Elements: `<form>`, `<fieldset>`, `<legend>`, `<label>`, `<input>`, `<select>`, `<option>`, `<optgroup>`, `<textarea>`, `<button>`, `<datalist>`, `<output>`.
  * Form Attributes: `action`, `method` (GET/POST), `target` (`_blank`/`_self`), `novalidate`, `name`.
  * Form Actions & Validation: `GET` query parameter encoding (`/action_page?fname=John&lname=Doe`), `target="_blank"` browser launching, `required` field validation pass, `submit` & `reset` event dispatching, and `formaction` / `formmethod` button overrides.
* **Complete Input Types & Attributes**:
  * Input Types: `text`, `password` (masked `*`), `email`, `url`, `tel`, `number`, `range`, `color`, `date`, `file`, `checkbox`, `radio` (mutually exclusive group selection by `name`), `hidden`, `submit`, `reset`, `button`, `image`.
  * Attributes: `value`, `placeholder`, `disabled`, `readonly`, `required`, `checked`, `selected`, `min`, `max`, `step`, `maxlength`, `autofocus`.
* **HTML Entities & Computer Code Elements**:
  * W3C HTML Entity Decoder: Built-in decoding for reserved symbols (`&lt;`, `&gt;`, `&amp;`), currency & typography (`&copy;`, `&reg;`, `&trade;`, `&euro;`), math & Greek (`&divide;`, `&times;`, `&infin;`, `&pi;`), arrows & suits (`&rarr;`, `&spades;`), and numeric decimal/hex references (`&#169;`, `&#x2660;`).
  * Computer Code Tags: Dedicated styling for `<code>`, `<kbd>` (3D keycaps), `<samp>`, `<pre>` (preformatted multi-line block), and `<var>`.
* **Responsive Layouts & Media Queries**:
  * `@media (min-width: ...)` and `@media (max-width: ...)` query parsing and real-time layout re-evaluation on viewport resize.
* **Full W3C CSS Spec Support**:
  * **Flexbox & CSS Grid**: `flex-direction`, `justify-content`, `align-items`, `flex-wrap`, `display: grid`, `grid-template-columns`, `gap`.
  * **CSS Variables**: Custom properties `--primary-color` and dynamic `var(--primary-color, fallback)` resolution.
  * **Math Functions**: `calc(100% - 20px)`, `min()`, `max()`, `clamp()`.
  * **Advanced Selectors**: Combinators (`>`, `+`, `~`), Attribute Selectors (`[type="text"]`, `[disabled]`), and Pseudo-classes (`:first-child`, `:last-child`, `:nth-child`, `:hover`, `:active`, `:focus`).
  * **Cascade & Specificity**: `!important` precedence and specificity calculation.
  * **Comments & Inline Styles**: CSS `/* comment */` parsing and `<style>` inline block authoring.
* **Native `@keyframes` Animations**: 60 FPS real-time keyframe interpolation for `opacity`, `background-color`, `color`, `rotate`, `scale`, `width`, and `height`.
* **Linear Gradients & Translucent Glassmorphism**:
  * `linear-gradient(...)` multi-color bilinear texture generator.
  * `rgba(r, g, b, a)` color parser, individual corner border radii (`border-top-left-radius`, `border-top-right-radius`), and glass opacity.
* **ES6 JavaScript Engine (Jint)**: Fast, sandboxed script execution with zero-latency C# interop.
* **Live Hot Reloading**: Instant live UI updates in Unity Editor upon editing `.html`, `.css`, or `.js` files.

---

## 📦 Installation

### Option A: Unity Package Manager (Git URL)
1. Open Unity and go to **Window** > **Package Manager**.
2. Click the **+** button in the top left and select **Add package from git URL...**.
3. Enter the repository URL:
   ```
   https://github.com/Unity11991/WebUI-Bridge-HTML-CSS-JavaScript-Runtime-for-Unity.git?path=Packages/com.webui.bridge
   ```
4. Click **Add**.

### Option B: Manual Installation
1. Clone or download this repository.
2. Copy the `Packages/com.webui.bridge` folder into your Unity project's `Packages/` directory.

---

## 🚀 Quick Start Guide

### Step 1: Set Up Unity Scene
1. Create a new GameObject in your scene (e.g. `WebUI Showcase Root`).
2. Add a `UIDocument` component to the GameObject.
3. Add the `WebUIBridgeShowcaseRunner` component to the GameObject.

### Step 2: Create Web UI Files
Create a folder inside your project (e.g., `Assets/WebUIBridge/Samples/Showcase/`) containing `index.html`, `style.css`, and `app.js`.

#### `index.html`
```html
<!DOCTYPE html>
<html>
<head>
    <meta charset="utf-8" />
    <title>WebUI Bridge Quickstart</title>
    <link rel="stylesheet" href="style.css" />
</head>
<body>
    <div class="container">
        <h1 class="title"><i class="fa fa-cloud"></i> Hello, WebUI Bridge!</h1>
        <p class="dotted">A dotted border paragraph.</p>
        <p class="mix">A mixed 4-side border paragraph.</p>
        <form action="/action_page" target="_blank">
            <input type="text" name="username" placeholder="Enter name..." required />
            <button type="submit" class="btn"><i class="fa fa-heart"></i> Submit</button>
        </form>
    </div>
    <script src="app.js"></script>
</body>
</html>
```

#### `style.css`
```css
:root {
    --bg-gradient: linear-gradient(135deg, #0d1117, #1e1b4b, #3b0764);
    --btn-color: #ff8c00;
}

body {
    width: 100%;
    height: 100%;
    display: flex;
    align-items: center;
    justify-content: center;
    background: var(--bg-gradient);
    background-attachment: fixed;
}

.container {
    width: 380px;
    padding: 30px;
    background-color: rgba(255, 255, 255, 0.15);
    border-style: solid;
    border-width: 2px;
    border-color: rgba(255, 255, 255, 0.35);
    border-radius: 20px;
    display: flex;
    flex-direction: column;
    align-items: center;
}

.dotted {
    border-style: dotted;
    border-color: #ffffff;
    padding: 10px;
}

.mix {
    border-style: dotted dashed solid double;
    border-width: 3px;
    border-color: #ff8c00;
    padding: 10px;
}

.title {
    color: #ffffff;
    font-size: 24px;
    margin-bottom: 20px;
}

.btn {
    width: 180px;
    height: 48px;
    background-color: var(--btn-color);
    border-radius: 24px;
    color: #ffffff;
    font-size: 16px;
    font-weight: bold;
    cursor: pointer;
    transition-duration: 0.3s;
}

.btn:hover {
    transform: scale(1.05);
}
```

#### `app.js`
```javascript
var form = document.querySelector("form");

if (form) {
    form.addEventListener("submit", function(e) {
        console.log("Form submitted via WebUI Bridge!");
    });
}
```

### Step 3: Run the Scene
Press **Play** in Unity. Your HTML/CSS UI will render as native UI Toolkit `VisualElement` nodes in real time!

---

## 🎨 Supported Feature Matrix

| Category | Supported Features & Properties |
| :--- | :--- |
| **CSS Icons (Font Awesome)** | `fa`, `fas`, `far`, `fab`, `fa-solid`, `fa-regular`, `fa-brands`, `fa-cloud`, `fa-heart`, `fa-car`, `fa-file`, `fa-bars`, `fa-trash`, `fa-home`, `fa-user`, `fa-search`, `fa-star`, `fa-check`, `fa-times`, `fa-xs`..`fa-10x`, `fa-fw`, `fa-border`, `fa-rotate-90/180/270`, `fa-flip-horizontal/vertical`, inline icon support |
| **CSS Text Color & Backgrounds** | `color` (`red`, `#ff0000`, `rgb(...)`, `rgba(...)`, `hsl(...)`, `hsla(...)`, `inherit`, `initial`), DOM-wide inheritance, `background-color` (`inherit`, `initial`, `transparent`) |
| **CSS Text Alignment & Direction** | `text-align` (`left`, `right`, `center`, `justify`, `start`, `end`), `text-align-last`, `vertical-align` (`baseline`, `sub`, `super`, `top`, `middle`, `bottom`, lengths), `direction` (`ltr`, `rtl`), `unicode-bidi` |
| **CSS Text Decoration** | `text-decoration`, `text-decoration-line` (`none`, `underline`, `overline`, `line-through`, multi-line), `text-decoration-color`, `text-decoration-style` (`solid`, `double`, `dotted`, `dashed`, `wavy`), `text-decoration-thickness` (`auto`, `5px`, `25%`), link defaults & `none` |
| **CSS Text Transformation & Spacing** | `text-transform` (`uppercase`, `lowercase`, `capitalize`, `none`), `text-indent` (+/-), `letter-spacing` (+/-), `word-spacing` (+/-), `line-height`, `white-space` (`normal`, `nowrap`, `pre`, `pre-line`, `pre-wrap`, `break-spaces`), `text-shadow` (multi-shadows, glow) |
| **CSS Borders & Outlines** | `border-style`, `outline-style`: `dotted`, `dashed`, `solid`, `double`, `groove`, `ridge`, `inset`, `outset`, `none`, `hidden`, multi-side `mix` (`border-style: dotted dashed solid double`), `outline-width` (`thin`, `medium`, `thick`, lengths), `outline-color` (`invert`), `outline-offset`, rounded corner outlines, `outline` shorthand |
| **CSS Box Model & Sizing** | 4-layer box model (Content, Padding, Border, Margin), `offsetWidth`, `offsetHeight`, `clientWidth`, `clientHeight`, `clientTop`, `clientLeft`, `box-sizing: border-box/content-box`, vertical `margin` collapse, `margin` (auto centering), `padding`, `width`, `height`, `min/max-width`, `min/max-height` |
| **CSS Backgrounds** | `background-image: url(...)`, `background-attachment: fixed/scroll`, `background-repeat`, `background-position` |
| **Shorthands & Dimensions** | 1, 2, 3, 4-value syntax for `margin`, `padding`, `border-width`, `border-color`, `border-style`, `outline`, `text-decoration` |
| **Canvas & SVG** | `<canvas>` 2D context (`fillRect`, `strokeRect`, `arc`, `fill`, `stroke`), inline `<svg>` rendering (`<path>`, `<rect>`, `<circle>`, `<ellipse>`, `<line>`) |
| **Media Elements** | `<video>`, `<audio>` with Unity VideoPlayer & AudioSource interop and JS control API (`play()`, `pause()`, `volume`) |
| **Web APIs & Workers** | `new Worker()`, HTML5 Drag & Drop (`draggable`, `ondragstart`, `ondrop`), `localStorage`, `sessionStorage`, `navigator.geolocation`, `EventSource` (SSE) |
| **Form Controls** | `<form>`, `<fieldset>`, `<legend>`, `<label>`, `<input>`, `<select>`, `<option>`, `<optgroup>`, `<textarea>`, `<button>`, `<output>`, `<datalist>` |
| **Input Types** | `text`, `password`, `email`, `url`, `tel`, `number`, `range`, `color`, `date`, `file`, `checkbox`, `radio` (grouping), `hidden`, `submit`, `reset`, `button`, `image` |
| **Form Actions & Attributes** | `action`, `method` (GET/POST), `target` (`_blank`/`_self`), `required` validation, `novalidate`, `placeholder`, `disabled`, `readonly`, `maxlength`, `min`, `max`, `step` |
| **HTML Entities** | W3C Reserved (`&lt;`, `&gt;`, `&amp;`), Symbols (`&copy;`, `&reg;`, `&trade;`, `&euro;`), Math (`&divide;`, `&times;`, `&infin;`), Suits & Arrows (`&spades;`, `&rarr;`), Numeric Decimal/Hex (`&#169;`, `&#x2660;`) |
| **Code Elements** | `<code>`, `<kbd>` (3D keycap), `<samp>`, `<pre>` (multi-line preformatted), `<var>` |
| **Flexbox & Grid** | `display: flex/grid`, `flex-direction`, `flex-wrap`, `justify-content`, `align-items`, `grid-template-columns`, `gap` |
| **Responsive & Media** | `@media (min-width: ...)` and `@media (max-width: ...)` dynamic re-evaluation on window resize |
| **Animations & Gradients** | Native `@keyframes`, `transition-duration`, `linear-gradient(...)` multi-color bilinear generator |
| **Variables & Math** | `var(--custom-prop, fallback)`, `calc(100% - 20px)`, `min()`, `max()`, `clamp()` |

---

## 🛠️ C# Architecture Overview

```mermaid
graph TD
    HTMLFile[HTML File] --> HTMLParser[HTMLParser]
    CSSFile[CSS File] --> CSSParser[CSSParser]
    JSFile[JS File] --> JintRuntime[JintJavaScriptRuntime]

    HTMLParser --> DOMTree[DOM Document Tree]
    CSSParser --> StyleEngine[WebUIStyleEngine]

    DOMTree --> Renderer[WebUIRenderer]
    StyleEngine --> LayoutEngine[WebUILayoutEngine]
    StyleEngine --> Renderer

    Renderer --> CustomBorderRenderer[WebUICustomBorderRenderer]
    Renderer --> CustomOutlineRenderer[WebUICustomOutlineRenderer]
    Renderer --> IconEngine[WebUIIconEngine]
    Renderer --> UIToolkit[Unity VisualElement Tree]
    CustomBorderRenderer --> UIToolkit
    CustomOutlineRenderer --> UIToolkit
    IconEngine --> UIToolkit

    JintRuntime <--> EventSystem[WebUIEventSystem]
    EventSystem <--> UIToolkit
```

### Core C# Runtime Classes
* **`WebUIRenderer`**: Translates HTML DOM nodes into Unity UI Toolkit `VisualElement` nodes.
* **`WebUIIconEngine`**: Handles Font Awesome & CSS Icon glyph mapping, sizing (`fa-2x`), utilities (`fa-border`, `fa-fw`), and rotations.
* **`WebUILayoutEngine`**: Applies Box Model styles (`margin`, `padding`, `width`/`height`, `box-sizing`), calculates margin collapse, and parses outline/text-decoration shorthands.
* **`WebUICustomBorderRenderer`**: Renders custom vector border styles (`dotted`, `dashed`, `double`, `wavy`, 3D `groove`, 3D `ridge`, 3D `inset`, 3D `outset`) using UI Toolkit `Painter2D`.
* **`WebUICustomOutlineRenderer`**: Renders custom vector outlines (`outline-style`, `outline-width`, `outline-color`, `outline-offset`, rounded corners) outside element bounds using UI Toolkit `Painter2D`.
* **`HTMLEntityDecoder`**: Decodes W3C named and numeric HTML entities.
* **`WebUIStyleEngine`**: Cascades CSS styles, evaluates specificity, media queries, and resolves `var()` variables.
* **`WebUIAnimationEngine`**: Runs 60 FPS `@keyframes` animations directly on UI Toolkit `VisualElement.style`.
* **`Canvas2DContext` & `SVGRenderer`**: Renders 2D canvas drawing calls and inline SVG vector paths.
* **`WebUIMediaEngine`**: Bridges HTML5 `<video>` and `<audio>` tags to Unity's native `VideoPlayer` and `AudioSource`.
* **`JintJavaScriptRuntime`**: Sandboxed JavaScript environment executing DOM interactions and event listeners.
* **`WebUIEventSystem`**: Manages event dispatching, button clicks, link navigation, form validation, and Form Action execution.

---

## 🤝 Contributing

Contributions are welcome! Please feel free to open issues or submit Pull Requests to help improve WebUI Bridge.

---

## 📄 License

This project is licensed under the **MIT License**.
