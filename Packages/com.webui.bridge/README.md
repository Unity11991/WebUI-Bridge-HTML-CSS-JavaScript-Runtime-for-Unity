# WebUI Bridge — HTML/CSS Authoring for Unity UI Toolkit

**com.webui.bridge v1.0.0**

WebUI Bridge brings standard web technology (HTML, CSS, JavaScript) directly into Unity UI Toolkit! Author game interfaces, menus, HUDs, and dialog systems using familiar web markup, CSS Flexbox styling, and JavaScript logic natively translated into high-performance Unity UI Toolkit `VisualElement` hierarchies.

---

## Key Features

- **HTML5 Parser & DOM Engine**: Tokenizes and parses HTML documents into a standard C# DOM tree (`Document`, `Element`, `TextNode`, `QuerySelector`, `ClassList`).
- **W3C DOM Event System**: Full 3-phase propagation (`CapturingPhase`, `AtTarget`, `BubblingPhase`), `stopPropagation()`, `preventDefault()`, and native UI Toolkit event forwarding.
- **CSS Cascade Engine & Flexbox Adapter**: Parses CSS rules, calculates W3C specificity tuples `(Inline, ID, Class, Tag)`, and translates Flexbox properties (`display`, `flex-direction`, `justify-content`, `align-items`, `width`, `height`, `margin`, `padding`, `position`) to UI Toolkit `IStyle`.
- **Jint JavaScript Runtime & DOM Proxies**: Embedded ECMAScript engine with `window`, `document`, `console`, `setTimeout`, `setInterval`, Promises, Async/Await, and type-safe `ElementJSProxy` DOM interop.
- **Unity Custom Control Tags**: HTML custom elements `<unity-slider>`, `<unity-toggle>`, `<unity-dropdown>`, and `<unity-scrollview>` mapped to native UI Toolkit controls.
- **Developer Tooling & Security**: Custom Inspector with hot rebuild buttons, `AssetPostprocessor` live file watcher, HTML script tag sanitization, and path traversal security protection.

---

## Quickstart Guide

1. Attach the `WebUIPage` component to any GameObject with a `UIDocument`.
2. Set **Page Path** to your HTML asset (e.g. `UI/MainMenu/index.html`).
3. Press Play! Your HTML & CSS layout will render as native UI Toolkit `VisualElement` controls automatically.
