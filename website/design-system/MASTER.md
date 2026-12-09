# DotnetPilot design system

DotnetPilot helps a .NET engineer understand what an AI-assisted change means for the rest of a solution. Start with a recognizable engineering question. Show the command, project reference, or line of C# that answers it. End with the action the engineer can take.

## Visual language

The landing page introduces “Code with context.” A violet layer in the brand mark reappears in the exploded architecture illustration. The diagram gives the reader a mental model before the terminal demonstrates a reference that crosses a boundary. The sample dashboard and report carry that same Orders example through to remediation.

UI/UX Pro Max supplied the Swiss Modernism direction, modular alignment, low-clutter conversion flow, and accessibility guidance. The palette follows the shared brand brief. Editorial layouts borrow the pacing of Emotive Brand and Sanity. Technical demonstrations use Vercel as a reference for legibility, reports use Sentry for finding hierarchy, and documentation uses Mintlify for wayfinding.

## Tokens and composition

Edit `tokens.json` for the shared palette, type families, and spacing scale. The build emits `assets/tokens.css`. Page selectors in `assets/site.css` own density, column widths, and interaction timing.

| Role | Use |
| --- | --- |
| Paper and ink | Default reading surface and body text |
| Carbon and on-carbon | Terminal transcripts, source code, and solution inventory |
| Accent and on-accent | Primary action, active navigation, and focal sections |
| Lavender | Highlights and focus on carbon |
| Muted, field, and line | Secondary text, input boundaries, and structural dividers |
| Quiet | Summary metrics, selection feedback, and row hover |

Use the display stack for headings, the sans stack for reading, and the mono stack for source, filenames, and technical annotations. A single italic serif word gives the landing headline its editorial cadence. System fallbacks render immediately. The responsive wrapper caps at 86rem. Marketing uses unequal columns and large section intervals. The application aligns labels, values, states, and evidence to common edges. A 4px base spacing unit scales to 96px section breaks.

## Page overrides

The dial order is variance, motion, density. Values are art-direction targets. Runtime behavior is defined by the layout and interaction rules.

| Page | Dials | Composition and next action |
| --- | --- | --- |
| Landing | 8 / 6 / 3 | Oversized statement and annotated diagram, followed by host compatibility and a dark terminal. Installation is primary. Skills and the example report support exploration. |
| Marketplace | 4 / 3 / 6 | A searchable, filterable alphabetical index. Open a disclosure for its purpose and source. A zero-result state clears both filters. |
| Pricing | 5 / 3 / 4 | Lead with the released MIT toolkit and installation. Compare Community with explicitly proposed Pro and Team subscriptions in ruled rows. |
| Documentation | 2 / 1 / 6 | Keep the article narrow. Host selection updates setup and verification together. Preserve selectable code and copy feedback. |
| Dashboard | 3 / 2 / 8 | Show solution and branch, counts, recent checks, and project inventory. Each check resolves to the corresponding report. |
| Engineering reports | 3 / 2 / 8 | Present the verdict, evidence, and next action in that order. Each report has a stable fragment link. Express status in words. |

## Components and interaction

Use one primary action per decision. A square purple button advances installation. Outlined actions support exploration. Use underlined text links in reading contexts. The mobile menu expands in document flow and returns focus to its trigger on Escape. Native input, select, and disclosure elements supply keyboard behavior.

Terminal examples identify the command environment. Sample transcripts and workspaces carry a visible sample label. Keep production commands aligned with the repository README. Proposed subscriptions remain identifiable until commercial entitlements exist.

## Maintenance and validation

1. Edit authored HTML in `website/templates/`. The base template owns the header, footer, skip link, main landmark, scripts, and styles.
2. Update shared values in `design-system/tokens.json`. Edit presentation and page overrides in `assets/site.css`. Keep text contrast at least 4.5:1 and interactive boundaries and focus indicators at least 3:1 against adjacent surfaces.
3. Run `python website/build.py` from the repository root. This regenerates all six pages and the token stylesheet and discovers skills from repository front matter.
4. Run `python website/design-system/validate.py` and `node --check website/assets/site.js`. The validator checks token contrast, generated landmarks, IDs, asset and fragment references, and image alternatives.
5. Open `website/index.html` or serve the folder with `python -m http.server --directory website`. Exercise keyboard-only navigation, mobile menu dismissal, a zero-result search, all three hosts, copy feedback, and report deep links. Inspect narrow and wide layouts, text zoom, and reduced motion.

The illustration can be regenerated with `python website/design-system/draw-layers.py`. Update the label descriptions if its architecture changes.

The local UI/UX Pro Max CLI supports design-system and domain searches. Record page dials here and apply them in CSS when evolving the system. Use its UX search to review focus, contrast, responsive tables, and reduced-motion guidance alongside browser testing.

