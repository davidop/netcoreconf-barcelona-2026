# NetCoreConf Barcelona 2026 · editable Slidev conference branding

## Version status

- Published on `main` and GitHub Pages (PR #23, #28 and the asset publication PR). The exported artwork, speaker portraits and MVP badge are committed in `slides/public/conference/`; the organiser PPTX is not.
- Slide 1: editable names, roles, portrait images, dual Microsoft MVP badges and QR; official cover artwork is an independent background.
- Slide 2: the **actual, unmodified** official sponsor slide, not a reconstruction of sponsors.
- Final slide: official `GRACIAS` artwork with the repository link.
- The organiser PowerPoint **must never be added** to the public repository. Private speaker registration links also stay out.
- Source: `netcoreconfBarcelona2026.pptx` supplied by organiser (SHA-256 `98e835314add9a0fb95aa1525220b021618f281c86b849e130346ad2e31c6c30`).
- Portraits: the speakers' public LinkedIn profile photos (Érika 400×400, David 200×200, the largest sizes LinkedIn serves without sign-in), published at the speakers' request. Replace with speaker-approved full-resolution portraits as needed.
- Text / narrative: **Érika = La aprendiz**, `Microsoft MVP · M365 Copilot Specialist`; **David = Merlín**, `Microsoft MVP · Microsoft Specialist`. No employers' logos.

## Binary assets (committed; separate from the organiser PPTX)

Committed in `slides/public/conference/`. They are **not** covered by the repository's MIT licence; see [the brand folder](../assets/brand/README.md#conference-artwork-speaker-portraits-and-mvp-badge).

| File | Purpose |
| --- | --- |
| `official-cover.webp` | Official blank cover background, 16:9 |
| `official-sponsors.webp` | Unmodified original sponsor slide, 16:9 — exported from **PPTX slide 5** (slide 2 is an earlier revision) |
| `official-thanks.webp` | Official organiser closing slide |
| `official-content.webp` | Background for every content slide — exported from **PPTX slide 3** (header/footer rules and event logo) |
| `erika.webp` / `david.webp` | Editable separate speaker portrait sources |
| `feedback-qr.png` | Session feedback QR from the event's speaker portal («Download session QR code»), cropped to the code without its caption, unaltered otherwise. Shown on the thanks slide (#19), as the portal asks («on the last slide or during Q&A»). |
| `mvp-badge.png` | Official Microsoft MVP badge (`MVP_Digital_RGB_31_badge_full_color_blue.png` from the MVP Program Brand Kit, June 2026), **unaltered**, shown under both speakers. Used by the two MVP awardees next to their names, as the MVP Logo Guide permits for presentation materials and websites. The kit's confidential logo guide is not committed. The closing slide carries the trademark attribution the guide asks for. |

Slidev still shows a branded text fallback if an asset is missing (for example in a fork without these files).

## Local review

```powershell
git fetch origin
git switch main
cd slides
npm install
npm run dev
# http://localhost:3030/
```

Check portrait identity/crop, both MVP marks, QR scans to `https://github.com/davidop/netcoreconf-barcelona-2026`, official sponsor artwork at slide 2 (PPTX slide 5), and the transitions into Mission Control. Mission Control is slide **11** and IncidentImprovement slide **12** in the storytelling order (cases and solution come first). The scenario data remains synthetic and the real cloud circuit remains pending independent approval.
