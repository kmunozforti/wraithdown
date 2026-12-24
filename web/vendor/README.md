# Web Vendor Dependencies

Third-party libraries bundled with WraithDown for offline use:

## highlight.js (v11.9.0)
Syntax highlighting library used in the editor preview pane.

**File**: `web/vendor/hljs.min.js`  
**License**: BSD-3-Clause  
**Source**: https://github.com/highlightjs/highlight.js/

## mermaid (v10.6.1)
Diagram rendering engine for flowcharts, sequence diagrams, and more.

**File**: `web/vendor/mermaid.min.js`  
**License**: MIT  
**Source**: https://github.com/mermaid-js/mermaid/

## katex (v0.16.9)
Math typesetting library for rendering LaTeX-style equations in the preview pane.

**Directory**: `web/vendor/katex/`  
**License**: MIT  
**Source**: https://katex.org/

---

All dependencies are embedded as PE overlay resources within the WraithDown executable and extracted at runtime. No internet connection required for core functionality.