# Changelog — WebUI Bridge

All notable changes to the `com.webui.bridge` Unity package will be documented in this file.

## [1.0.0] - 2026-08-10

### Added
- **Phase 0**: Technical Validation Proofs for Jint 3.1.0, DOM rendering, and C# <-> JS interop.
- **Phase 1**: Package Foundation & UPM structure (`Packages/com.webui.bridge`).
- **Phase 2**: `WebUIContext` container uniting 8 core engine interfaces and `WebUIPage` component.
- **Phase 3**: HTML Tokenizer, HTML Parser, DOM Element/Node tree, `QuerySelector` & `ClassList`.
- **Phase 4**: `WebUIRenderer` mapping DOM trees to native UI Toolkit `VisualElement` hierarchies.
- **Phase 5**: `JintJavaScriptRuntime` exposing `window`, `document`, `console`, `setTimeout`, `setInterval`, Promises, Async/Await.
- **Phase 6**: W3C 3-Phase DOM Event System (`CapturingPhase`, `AtTarget`, `BubblingPhase`), `stopPropagation()`, `preventDefault()`.
- **Phase 7**: `CSSParser`, `CSSRule`, W3C Specificity Tuple `(Inline, ID, Class, Tag)` cascade resolver.
- **Phase 8**: `WebUILayoutEngine` converting CSS Flexbox & Positioning properties to UI Toolkit `IStyle`.
- **Phase 9**: `JintDOMBridge` type-safe proxies (`DocumentJSProxy`, `ElementJSProxy`) for JS DOM manipulation.
- **Phase 10**: Custom Unity Control Tags (`<unity-slider>`, `<unity-toggle>`, `<unity-dropdown>`, `<unity-scrollview>`) and end-to-end full system pipeline.
- **Phase 11**: `WebUISecuritySanitizer` (script tag stripping & path traversal blocking), `WebUIPageEditor` Custom Inspector, `WebUIFileWatcher` hot-reload.
- **Phase 12**: `DOMObjectPool` zero-GC allocation pooling, `WebUIProfiler` microsecond performance metrics, complete documentation.
