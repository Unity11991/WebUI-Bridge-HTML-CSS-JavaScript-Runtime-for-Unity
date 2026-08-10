# WebUI Bridge — HTML, CSS & JavaScript Runtime for Unity UI Toolkit

[![Unity](https://img.shields.io/badge/Unity-2021.3%2B%20%7C%206.0%2B-blue.svg)](https://unity.com/)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](https://github.com/Unity11991/WebUI-Bridge-HTML-CSS-JavaScript-Runtime-for-Unity)

**WebUI Bridge** is a lightweight, ultra-fast HTML5, CSS3, and ES6 JavaScript runtime engine designed specifically for **Unity UI Toolkit**. It allows game developers and UI designers to author high-performance Unity user interfaces using standard web markup, CSS stylesheets, and JavaScript logic without webviews or browser overhead.

---

## 🌟 Key Features

* **HTML5 DOM Engine**: Full DOM API support (`document.querySelector`, `querySelectorAll`, `addEventListener`, `createElement`, `appendChild`, `classList`, `style`).
* **Full W3C CSS Spec Support**:
  * **Flexbox & CSS Grid**: `flex-direction`, `justify-content`, `align-items`, `flex-wrap`, `display: grid`, `grid-template-columns`, `gap`.
  * **CSS Variables**: Custom properties `--primary-color` and dynamic `var(--primary-color, fallback)` resolution.
  * **Math Functions**: `calc(100% - 20px)`, `min()`, `max()`, `clamp()`.
  * **Advanced Selectors**: Combinators (`>`, `+`, `~`), Attribute Selectors (`[type="text"]`, `[disabled]`), and Pseudo-classes (`:first-child`, `:last-child`, `:nth-child`, `:hover`, `:active`, `:focus`).
  * **Cascade & Specificity**: `!important` precedence and specificity calculation.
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
        <h1 class="title">Hello, WebUI Bridge!</h1>
        <button id="counterBtn" class="btn">Clicks: 0</button>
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
}

.container {
    width: 380px;
    padding: 30px;
    background-color: rgba(255, 255, 255, 0.15);
    border-color: rgba(255, 255, 255, 0.35);
    border-width: 2px;
    border-radius: 20px;
    display: flex;
    flex-direction: column;
    align-items: center;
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
var counterBtn = document.getElementById("counterBtn");
var count = 0;

if (counterBtn) {
    counterBtn.addEventListener("click", function() {
        count++;
        counterBtn.textContent = "Clicks: " + count;
    });
}
```

### Step 3: Run the Scene
Press **Play** in Unity. Your HTML/CSS UI will render as native UI Toolkit `VisualElement` nodes in real time!

---

## 🎨 Supported CSS Feature Matrix

| Category | Supported Features & Properties |
| :--- | :--- |
| **Flexbox** | `display: flex`, `flex-direction`, `flex-wrap`, `justify-content`, `align-items`, `align-self`, `flex-grow`, `flex-shrink`, `flex-basis` |
| **Grid** | `display: grid`, `grid-template-columns`, `gap`, `row-gap`, `column-gap` |
| **Positioning** | `position: absolute / relative`, `top`, `bottom`, `left`, `right`, `z-index` |
| **Box Model** | `width`, `height`, `min-width`, `max-width`, `min-height`, `max-height`, `margin`, `padding`, `box-sizing` |
| **Borders** | `border-width`, `border-color`, `border-radius`, `border-top-left-radius`, `border-top-right-radius`, `border-bottom-left-radius`, `border-bottom-right-radius` |
| **Colors & Backgrounds**| `#hex`, `rgb()`, `rgba()`, `linear-gradient(...)` bilinear texture, `background-color`, `background-image` |
| **Animations** | Native `@keyframes`, `animation-name`, `animation-duration`, `animation-iteration-count`, `transition-duration` |
| **Variables & Math** | `var(--custom-prop, fallback)`, `calc(100% - 20px)`, `min()`, `max()`, `clamp()` |
| **Selectors** | Class (`.class`), ID (`#id`), Tag (`div`), Wildcard (`*`), Combinators (`>`, `+`, `~`), Attributes (`[attr="val"]`), Pseudo-classes (`:hover`, `:active`, `:focus`, `:first-child`, `:last-child`, `:nth-child`) |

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
    StyleEngine --> Renderer

    Renderer --> UIToolkit[Unity VisualElement Tree]
    JintRuntime <--> EventSystem[WebUIEventSystem]
    EventSystem <--> UIToolkit
```

### Core C# Runtime Classes
* **`WebUIRenderer`**: Translates HTML DOM nodes into Unity UI Toolkit `VisualElement` nodes.
* **`WebUIStyleEngine`**: Cascades CSS styles, evaluates specificity, and resolves `var()` variables.
* **`WebUIAnimationEngine`**: Runs 60 FPS `@keyframes` animations directly on UI Toolkit `VisualElement.style`.
* **`JintJavaScriptRuntime`**: Sandboxed JavaScript environment executing DOM interactions and event listeners.

---

## 🤝 Contributing

Contributions are welcome! Please feel free to open issues or submit Pull Requests to help improve WebUI Bridge.

---

## 📄 License

This project is licensed under the **MIT License**.
