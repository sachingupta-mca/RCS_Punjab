# UX4G Handbook Reference

_Source: UX4G User Experience Handbook (https://www.ux4g.gov.in/assets/img/pdf/UX4G-Handbook.pdf) & Accessibility Widgets doc (https://doc.ux4g.gov.in/ux4g-accessibility/accessibility-widgets.php)._ 

## Design Foundation Highlights
- **Typography**: Use `Noto Sans` across the app, maintain sentence-case labels, keep body text 16px with 1.5 line height, respect WCAG contrast (4.5:1 small / 3:1 large), support text scaling and multilingual glyph coverage.
- **Color System**: Primary violet (`#613AF5`) with tonal ramp, secondary lavender (`#938BB6`), functional semantic colors (Info `#00AAFF`, Success `#3C9718`, Warning `#B77224`, Danger `#B7131A`), and neutral greys for surfaces/backgrounds. Use complementary secondary hues for depth and ensure contrast.
- **Spacing & Surface**: Rounded shapes (8–32px radii), airy spacing (24–32px on desktop), elevated cards with soft shadows (0 30px 80px rgba(7,17,38,.15)).

## Accessibility Expectations
- Provide skip links, semantic headings, focus-visible outlines, and meaningful alt text.
- Respect prefers-reduced-motion, support keyboard navigation, allow text resize up to 200%.
- Integrate the official Accessibility Widget by loading the local copy at `assets/vendor/ux4g/accessibility-widget.js` before `</body>` (mirrors `https://cdn.ux4g.gov.in/tools/accessibility-widget.js`).

## Implementation Notes
- Global style tokens defined in `src/styles.scss` mirror the UX4G palette + typography and expose helper classes (`.ux-btn`, `.ux-field`, `.ux-surface-card`).
- Tailwind CSS is compiled locally (no CDN) via `tailwindcss@3` + PostCSS. Arbitrary color utilities (e.g., `bg-[#0D63A8]`) are overridden to map onto the UX4G palette until templates are fully refactored.
- Accessibility widget script is loaded in `src/index.html` and body carries the expected `id="body"` hook used by the CDN bundle.

Keep this file updated as more sections of the Handbook are implemented (Mobile patterns, Grid specs, etc.).
