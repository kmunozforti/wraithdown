# WraithDown - Offline AI Writing Assistant

**Fully offline, no internet required!** Built-in Qwen3-4B-Instruct model for story drafting and creative assistance.

## Installation Options:

### Option A - Simple Download (.exe only)  
1. Download `WraithDown.exe` from [Releases](https://github.com/kmunozforti/wraithdown/releases/tag/v1.0.4) and double-click to run! 
2. App extracts bundled resources on first launch — no other files needed

### Option B - With Shortcuts (.exe + .bat installer)
1. Download both `WraithDown.exe` AND `WraithDown-Setup.bat` from [Releases](https://github.com/kmunozforti/wraithdown/releases/tag/v1.0.4)
2. Run Setup.bat — automatically creates Desktop & Start Menu shortcuts pointing to portable exe

The .bat is optional convenience for users who want automatic shortcut creation!

### From Source
```bash
python build_phantom_draft.py  # Creates WraithDown.exe (~2.3 GB with embedded model)
```

## Features

- 🖋️ **Ghostwriter Chat**: Built-in Qwen3-4B-Instruct offline AI model
- 📝 **Markdown Editor** with syntax highlighting, LaTeX math (KaTeX), and diagrams (Mermaid)
- 🔧 **100% Offline Operation**: All features work disconnected from the internet
- ⚡ **Fast Performance**: Native WebView2 integration + llama-server backend for streaming responses
- 💾 **Local Storage**: Your documents stay on your machine — zero cloud dependency

## Configuration

### Model Selection (Settings → Model dropdown)
- `Ghostwriter (Bundled, Offline)` — built-in Qwen3 model (~4 billion parameters)
- `Off (no AI)` — disables all AI features completely
- Custom entry for advanced users with external Ollama/LM Studio servers

### Workspace Layout
Reorder editor/preview panes via Settings modal to match your workflow preference.

## Architecture

```
┌───────────────┐     ┌──────────────┐    ┌───────────────┐
│   WraithDown  │◄──►│ llama-server │◄──►│   Qwen3-4B    │
│ WebView2 UI    │ NDJSON stream     │ GGUF model        │
└───────────────┘                      └───────────────┘
```

**File Structure:**
- `phantomdraft.html`: Main HTML application (embedded in exe as managed resource)
- `PhantomDraftApp.cs`: C# host code for WebView2 native integration
- `web/vendor/`: Third-party libraries bundled with the app
- `build_phantom_draft.py`: Build script that creates WraithDown.exe

## Update Checking

WraithDown checks GitHub releases on first save in Settings:
- Compares current version (`localStorage.wraithdown_version_v4`) against latest release tag
- Shows dialog if new version available, opens browser tab when user accepts update prompt
- Silent failure by design — app works fully offline even without internet connectivity

**Update checker location**: `web/update-check.js` (loaded dynamically on first settings save)

## Building from Source

### Prerequisites
- Python 3.8+
- .NET Framework 4.x (comes with Windows)
- WebView2 Runtime (usually pre-installed on modern Windows)

### Build Steps
```bash
python build_phantom_draft.py
# Output: WraithDown.exe (~2.3 GB including embedded Ghostwriter model)
```

The build script embeds all web assets as PE overlay resources within the executable using .NET Framework csc.exe:

| Resource | Purpose |
|----------|---------|
| `phantomdraft.html` | Main UI HTML/CSS/JS bundle |
| `wraithdown.ico` | App icon and toolbar SVG logo resource |
| `vendor/marked.min.js` | Markdown parser for preview pane |
| `vendor/hljs.min.js` | Syntax highlighting (v11.9.0) |
| `vendor/mermaid.min.js` | Diagram rendering (v10.6.1) |
| `vendor/katex/*` | Math typesetting library + fonts |

## License

MIT License - see [LICENSE](LICENSE) file for details.

### Third-party Libraries Included:

| Library | Version | License | Usage |
|---------|---------|---------|-------|
| highlight.js | v11.9.0 | BSD-3-Clause | Syntax highlighting in preview pane |
| mermaid | v10.6.1 | MIT | Diagram rendering (flowcharts, sequence diagrams) |
| KaTeX | v0.16.9 | MIT | Math typesetting and font rendering |
| marked.js | latest | MIT | Markdown parsing for live preview |

### Model:
**Qwen3-4B-Instruct-2507-GGUF (Q4_K_S quantization)** — 4-billion parameter instruction-tuned model optimized for creative writing tasks.

## Support

For issues, questions, or feature requests, please visit the [GitHub repository](https://github.com/kmunozforti/wraithdown).

---

**WraithDown**: Where ghosts write stories in shadow. ✨👻