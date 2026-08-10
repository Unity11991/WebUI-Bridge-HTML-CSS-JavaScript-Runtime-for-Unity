# WebUI Bridge Architecture

The WebUI Bridge core container `WebUIContext` unifies 8 engine subsystems:
1. **AssetLoader**: `IWebUIAssetLoader` (Security path resolution & caching)
2. **HTML Parser**: Tokenization & DOM Tree Construction
3. **DOM Engine**: W3C Node/Element hierarchy & SelectorEngine
4. **StyleEngine**: CSS Parsing, Specificity Tuples, & Cascade Resolution
5. **LayoutEngine**: Flexbox & Position Translation to UI Toolkit `IStyle`
6. **Renderer**: Incremental `VisualElement` Tree Updates
7. **JavaScriptRuntime**: Jint ECMAScript Engine & Proxy Interop
8. **EventSystem**: 3-Phase DOM Event Dispatcher & UI Toolkit Forwarding
