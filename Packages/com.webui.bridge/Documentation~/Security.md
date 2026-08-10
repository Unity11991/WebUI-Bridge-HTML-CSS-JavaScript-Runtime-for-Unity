# WebUI Security Architecture

WebUI Bridge enforces strict security sandboxing for game UIs:
- **Whitelisted API Registration**: No arbitrary C# reflection is exposed. Every bridge method must be explicitly registered via `context.Register()`.
- **Path Traversal Security**: Sanitizes relative paths to prevent directory traversal attacks (`/../../System32`).
- **HTML Script Sanitization**: Strips untrusted inline script injections when operating in restricted security mode.
- **Process & Filesystem Isolation**: JS scripts running in Jint have zero direct access to native operating system APIs or shell execution.
