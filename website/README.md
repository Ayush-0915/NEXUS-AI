# Nexus AI — Showcase Website

Standalone Gen-Z editorial showcase website for **Nexus AI** (developed by Ayushh).

## Preview locally

Just double-click `index.html`, or serve it cleanly with Python:

```powershell
cd website
python -m http.server 8080
```

Then open `http://localhost:8080`.

## Files

- `index.html` — full landing page (hero, interactive screenshot stage, how-it-works pipeline, command console, feature bento, setup guide + shortcut deck, contact details, early-access pre-registration form)
- `styles.css` — dark ink / bone paper / acid-volt `#D4FF00` / crimson `#FF3B30` brutalist-editorial theme
- `script.js` — live IST clock, screenshot tabs & lightbox, command simulator, copy buttons, pre-reg validation, `localStorage` pass generator, `mailto:` sender, and optional backend hook
- `assets/` — real Nexus AI screenshots (`cockpit.jpg`, `deep-focus.jpg`, `research.jpg`, `first-steps.jpg`) + `favicon.ico`

## Connect a live backend for the pre-registration form (optional)

By default, submitting the form:
1. Generates an **Early Access Pass (`#NX-001`)** saved in the visitor's browser (`localStorage`).
2. Lets them click **Send via Email** (`mailto:ayushofficaluse@gmail.com`) or **Download Pass (.txt)**.

To collect submissions directly in an inbox/dashboard with zero backend code (e.g. Formspree or Web3Forms), paste your form endpoint URL into `PRE_REG_ENDPOINT` at the top of `script.js`:

```js
const PRE_REG_ENDPOINT = "https://formspree.io/f/your-id";
```

## Deploy for free

- **GitHub Pages:** Settings → Pages → serve from `main` branch `/website` folder (or copy `website/` into a `gh-pages` branch).
- **Vercel / Netlify:** Drop the `website/` folder straight onto Netlify Drop or connect the repo with Root Directory set to `website`.
