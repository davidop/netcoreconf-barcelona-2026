---
name: El aprendiz de agente · NetCoreConf Barcelona 2026
description: Slidev talk deck on the NetCoreConf Barcelona '26 template, with MerlinOps demo consoles placed on its stage.
colors:
  stage-night: "#170b40"
  stage-indigo: "#24187c"
  stage-ultramarine: "#2c2db2"
  stage-violet: "#6230c0"
  stage-ink: "#241358"
  text-white: "#ffffff"
  text-lavender: "#ece6fb"
  text-muted: "#e2d9f6"
  sunset-amber: "#ffd6a8"
  glow-pink: "#ffd0f2"
  pass-mint: "#7ff0d2"
  deny-coral: "#ff9aa6"
  glass-fill: "rgba(20, 11, 72, 0.58)"
  glass-edge: "rgba(255, 255, 255, 0.22)"
  rule-white: "rgba(255, 255, 255, 0.6)"
  console-night: "#170c4f"
  console-indigo: "#22186e"
  console-band: "#2a1d78"
  console-floor: "#1e1460"
  console-tile: "#2a1e74"
  console-control: "#2c2080"
  console-edge: "#7a62d6"
  console-line: "#5a46b0"
  console-text: "#e6f3ff"
  console-muted: "#a0b7d3"
  console-cyan: "#78e7f7"
  signal-pass: "#7cebcf"
  signal-pass-fill: "#13493f"
  signal-deny: "#ffb1bb"
  signal-deny-fill: "#5e2534"
  signal-pending: "#ffe4a8"
  signal-pending-fill: "#675424"
  signal-simulated: "#d6dce5"
  signal-simulated-fill: "#304a6c"
  provenance-amber: "#ffe0ab"
  provenance-edge: "#b48354"
typography:
  display:
    fontFamily: "Poppins, Segoe UI, Arial, sans-serif"
    fontSize: "5.5rem"
    fontWeight: 700
  cover-title:
    fontFamily: "Poppins, Segoe UI, Arial, sans-serif"
    fontSize: "29px"
    fontWeight: 600
    lineHeight: 1.12
    letterSpacing: "-0.5px"
  headline:
    fontFamily: "Poppins, Segoe UI, Arial, sans-serif"
    fontSize: "1.55rem"
    fontWeight: 600
    lineHeight: 1.2
    letterSpacing: "-0.01em"
  title:
    fontFamily: "Poppins, Segoe UI, Arial, sans-serif"
    fontSize: "1.4rem"
    fontWeight: 600
    lineHeight: 1.25
  metric:
    fontFamily: "Poppins, Segoe UI, Arial, sans-serif"
    fontSize: "2rem"
    fontWeight: 600
  body:
    fontFamily: "Open Sans, Segoe UI, Arial, sans-serif"
    fontSize: "1.1rem"
    fontWeight: 400
    lineHeight: 1.5
  body-small:
    fontFamily: "Open Sans, Segoe UI, Arial, sans-serif"
    fontSize: "0.85rem"
    fontWeight: 400
  label:
    fontFamily: "Poppins, Segoe UI, Arial, sans-serif"
    fontSize: "0.78rem"
    fontWeight: 600
    letterSpacing: "0.06em"
  console-body:
    fontFamily: "Open Sans, Segoe UI, Arial, sans-serif"
    fontSize: "13px"
    fontWeight: 400
  console-label:
    fontFamily: "Open Sans, Segoe UI, Arial, sans-serif"
    fontSize: "11px"
    fontWeight: 700
rounded:
  control: "7px"
  tile: "8px"
  node: "10px"
  metric: "14px"
  card: "16px"
  panel: "18px"
  pill: "18px"
spacing:
  slide-top: "66px"
  slide-x: "42px"
  slide-bottom: "38px"
  card-gap: "1.1rem"
  card-pad: "1.4rem"
  panel-pad: "12px 16px"
  control-gap: "8px"
components:
  glass-card:
    backgroundColor: "{colors.glass-fill}"
    textColor: "{colors.text-white}"
    rounded: "{rounded.card}"
    padding: "{spacing.card-pad}"
  console-panel:
    backgroundColor: "{colors.console-night}"
    textColor: "{colors.console-text}"
    rounded: "{rounded.panel}"
    padding: "{spacing.panel-pad}"
  console-button:
    backgroundColor: "{colors.console-control}"
    textColor: "{colors.console-text}"
    rounded: "{rounded.control}"
    padding: "5px 9px"
  console-tile:
    backgroundColor: "{colors.console-tile}"
    textColor: "{colors.console-text}"
    rounded: "{rounded.tile}"
    padding: "6px 8px"
  status-pass:
    backgroundColor: "{colors.signal-pass-fill}"
    textColor: "{colors.signal-pass}"
    rounded: "5px"
    padding: "2px 5px"
  status-deny:
    backgroundColor: "{colors.signal-deny-fill}"
    textColor: "{colors.signal-deny}"
    rounded: "5px"
    padding: "2px 5px"
  status-pending:
    backgroundColor: "{colors.signal-pending-fill}"
    textColor: "{colors.signal-pending}"
    rounded: "5px"
    padding: "2px 5px"
  status-simulated:
    backgroundColor: "{colors.signal-simulated-fill}"
    textColor: "{colors.signal-simulated}"
    rounded: "5px"
    padding: "2px 5px"
  provenance-pill:
    textColor: "{colors.provenance-amber}"
    rounded: "{rounded.pill}"
    padding: "5px 9px"
---

# Design System: El aprendiz de agente · NetCoreConf Barcelona 2026

## Overview

**Creative North Star: "The Organiser's Stage"**

The NetCoreConf Barcelona '26 template is the authority. Its violet-to-ultramarine field, magenta glows, thin white header and footer rules, Poppins headings and Open Sans body are not a starting point to reinterpret; they are the stage every slide stands on. Official artwork (cover, content background, sponsors, thanks) ships unaltered as background images, and everything the speakers add is editable Vue on top of it.

What we add falls into exactly two layers. **Performers** live on the stage: translucent glass cards, speaker portraits, the MerlinOps mascot, big status words. They are theatrical and belong to the template's light. **Instruments** are placed on the stage: the demo consoles (Mission Control on slide 7, the v1/v2 comparison on slide 8). They are opaque, lifted, and rigorous, built like a control panel where colour means state and nothing else. The tone is theatrical in the telling and rigorous in the evidence: warmth in the narrative, instrument discipline wherever a number, gate or provenance appears.

The canvas is fixed (Slidev 980 × 551.25, scaled by transform, about 1.96× on a 1080p projector), so the system is designed for one projected aspect ratio, not a fluid page. Every surface that shows synthetic data says so on its face.

**Key Characteristics:**

- Template first: official artwork untouched, content placed inside its header band, body field and footer band.
- Two layers: glass performers on the stage, opaque elevated instruments for demos.
- Colour on the stage is light and warmth (amber, pink); colour in a console is state (pass, deny, pending, simulated, provenance).
- Self-hosted Poppins + Open Sans; no web-font requests (the deck must render offline at the venue).
- Provenance is always visible: REPLAY / SIMULATED / SYNTHETIC labels and a truth line in every console.

## Colors

A night-violet stage lit by sunset amber and magenta glow, with a separate indigo instrument palette where hue is reserved for state.

### Primary

- **Sunset Amber** (`sunset-amber`, `--nc-warm`): taken from the official cover art's sunset. Speaker names in cues, role attributions (ÉRIKA · LA APRENDIZ), scenario numerals, metric figures, flow arrows. The deck's one warm accent.

### Secondary

- **Glow Pink** (`glow-pink`, `--nc-pink`): the template's magenta glow, lightened for projector contrast. Like Sunset Amber and Muted Lavender, it is as light as it must be to hold 4.5:1 on the lightest glow of the gradient (#7d3dcd); at that lightness each value is already the most saturated sRGB colour of its hue. Links, highlighted architecture nodes, scenario tags (MAF LOCAL, DENY EN .NET).

### Tertiary

- **Pass Mint** (`pass-mint`, `--nc-pass`) and **Deny Coral** (`deny-coral`, `--nc-deny`): stage-scale status. The giant DENY word and the rollback arrow. Same meaning as the console signals, tuned for large type on the violet field.

### Neutral

- **Stage Night → Stage Indigo → Stage Ultramarine → Stage Violet** (`stage-*`): the template gradient, left to right. Only the fallback build paints it; with the asset pack present the official artwork supplies it.
- **Stage Ink** (`stage-ink`): solid base under official-art slides.
- **White** (`text-white`): titles and emphasis. **Lavender Text** (`text-lavender`): body copy. **Muted Lavender** (`text-muted`): captions and small print.
- **Glass Fill** and **Glass Edge** (`glass-fill`, `glass-edge`): card surface and its hairline. **Rule White** (`rule-white`): the template's header and footer rules.

### Console palette (instrument layer)

- **Console Night → Console Indigo** (`console-night`, `console-indigo`): panel gradient. **Console Band** (`console-band`) for the header strip, **Console Floor** (`console-floor`) for the footer strip.
- **Console Tile** and **Console Control** (`console-tile`, `console-control`): metric tiles and buttons/selects; **Console Edge** (`console-edge`) outlines the panel, **Console Line** (`console-line`) divides inside it.
- **Console Text**, **Console Muted**, **Console Cyan** (`console-text`, `console-muted`, `console-cyan`): readings, labels, and the panel's name (MERLINOPS).
- **Signals** (`signal-*` on `signal-*-fill`): PASS mint, DENY rose, PENDING honey, SIMULATED steel. **Provenance Amber** on **Provenance Edge** for the REPLAY / SIMULATED / LOCAL pill.

### Named Rules

**The State-Only Colour Rule.** Inside a console, hue carries state and nothing else: mint passes, rose denies, honey is pending, steel is neutral (simulated or still waiting), amber names provenance. Never use a signal colour for decoration or emphasis.

**The Shared Verdict Rule.** PASS and DENY mean the same on stage and in a console. Stage uses `pass-mint` / `deny-coral` at display size; consoles use `signal-pass` / `signal-deny` on their fills.

**The Token Debt Rule.** The stage palette exists as `--nc-*` custom properties in `slides/styles/index.css`; the console palette is still hard-coded in `MissionControl.vue` and `IncidentImprovement.vue`. New console work uses the values above and should land as `--nc-console-*` tokens, not as more literals.

## Typography

**Display Font:** Poppins (with Segoe UI, Arial)

**Body Font:** Open Sans (with Segoe UI, Arial)

**Label/Mono Font:** Poppins for labels; the system monospace only for event sequence numbers.

**Character:** The template's own pairing. Poppins is geometric and friendly for titles and verdicts; Open Sans is plain and legible for everything read in a sentence. Both are self-hosted through @fontsource (400/500/600/700 Poppins, 400/600/700 Open Sans).

### Hierarchy

- **Display** (700, 5.5rem): single verdict words on stage (DENY, ↩). One per slide at most.
- **Cover Title** (600, 29px, 1.12, -0.5px): the talk title on the official cover only. The cover text column starts at 53.5 % of the width, clear of the artwork.
- **Headline** (600, 1.55rem, 1.2, -0.01em): slide title, single line, sitting in the template's header band above the rule and left of the event logo.
- **Title** (600, 1.25–1.875rem, ~1.25): card and section headings inside the body field.
- **Metric** (600, 2rem): evidence figures on stage (9 → 4, 55,6%), in Sunset Amber.
- **Body** (400, 1.1rem, 1.5): paragraphs on stage, in Lavender Text.
- **Body Small** (400, 0.85rem): card copy and captions.
- **Label** (600, 0.78rem, 0.06em, authored in capitals): speaker role attributions and tag lines.
- **Console Body / Console Label** (400 13px / 700 11px): readings and labels inside instruments. 11 canvas px is the floor for anything projected, on stage or in a console (about 22 px on a 1080p projector, 14 px on a 720p one); only the presenter-view speaker cue and the YAML tile, which stands in for an icon in a 34 px tile, sit below it.

### Named Rules

**The Template Type Rule.** Headings are Poppins, reading text is Open Sans. No third family enters the deck; Arial appears only as the organiser's own GRACIAS fallback.

**The One-Line Title Rule.** Slide titles stay on one line in the header band (they truncate with an ellipsis before colliding with the event logo). Write titles that fit.

## Layout

A fixed 980 × 551.25 canvas reproducing the template's PPTX geometry. Content slides pad 66 px top, 42 px sides, 38 px bottom. The header band holds the title (top 13 px, left 42 px, 200 px kept clear on the right for the event logo); the header rule runs at y = 55 (744 px wide), the footer rule at y = 520 (897 px wide). The speaker cue sits in the band below the footer rule. Context lines under a title stay within 740 px so they clear the logo, which reaches below the header rule.

Body compositions are simple grids: two columns for dialogue (the apprentice and Merlín side by side), three for scenarios and metrics, a 38 / 62 split for mascot + text, a 30 / 70 split for verdict word + explanation, a centred stack for the architecture. Gaps are 1–1.1 rem between cards. Consoles fill the body field at a fixed height (410–448 px) and lay out internally with 6–8 px gaps.

The canvas scales as a whole on every landscape screen: projector, laptop, tablet and phone turned sideways (about 0.7× on a phone). The one breakpoint is a phone held upright (`orientation: portrait` and at most 640 px wide), where a 16:9 strip would leave text at 3–5 px. There the main slide drops Slidev's scale transform and becomes a reading mode (`slides/styles/reading.css`, plus matching blocks in the two consoles):

- every grid collapses to one column and each slide scrolls vertically inside its own page, over a fixed template field; a horizontal swipe still changes slide;
- the title wraps above a rule drawn left of the event logo, which is an unaltered crop of the official artwork at its projector size, aligned so the artwork's rule meets the title rule;
- the cover and closing slides show their official art as a band, with the content stacked beneath; the sponsor slide shows the official image whole;
- the speaker cue moves under a footer rule, one speaker per line;
- console controls become 44 px touch targets, and Mission Control puts metrics and the log directly under its controls, ahead of the mascot.

Execution against the local API still needs the local setup; the synthetic replay works on a phone.

## Elevation & Depth

Hybrid, split by layer. The stage is flat: glass cards are translucent violet with a 1 px white hairline and a 6 px backdrop blur, and they cast no shadow. Instruments are lifted: consoles are opaque and float on a wide, soft, ink-coloured shadow so they read as objects you operate. Portraits get a small shadow to separate the photo from the field.

### Shadow Vocabulary

- **Instrument lift** (`box-shadow: 0 25px 50px #0b04288f`): Mission Control panel.
- **Instrument lift, light** (`box-shadow: 0 15px 40px #0b04286e`): comparison panel on slide 8.
- **Portrait** (`box-shadow: 0 4px 14px rgba(10, 4, 40, .5)`): speaker avatars; `0 5px 16px #0f073280` for the larger cover portraits.

### Named Rules

**The Glass Stage Rule.** Stage cards are glass: translucent fill, hairline edge, backdrop blur, no shadow. Shadows belong to instruments and portraits only.

**The Opaque Instrument Rule.** A console never uses glass or blur. It is a solid object with a clear edge, so data inside it never competes with the background art.

## Shapes

Softly rounded rectangles throughout, with radius growing with the size of the object: 5 px status chips, 7 px controls, 8 px tiles, 10 px architecture nodes, 14–16 px stage cards, 18 px console panels and pills. Portraits and avatars are circles with a light ring (2–3 px, white or lavender at 60–70 %). Borders are 1 px hairlines; there are no heavy outlines. The template's rules are 1 px white lines, never decorative bars.

## Components

### Buttons and selects (console)

Precise instruments: compact, thin-edged, no ornament.

- **Shape:** gently rounded (7 px).
- **Default:** Console Control fill, Console Text, 1 px `#6a58c0` edge, 5–9 px padding, inherits the console body size.
- **Focus:** 2 px cyan-white outline at 2 px offset (`#9bf6ff` in Mission Control, white on slide 8).
- **Disabled:** 43–50 % opacity, `not-allowed` cursor.
- **Behaviour:** a mouse click releases focus so the presenter's clicker keeps driving the deck (`slides/setup/main.ts`); keyboard users keep focus, and Escape hands keys back to the deck.

### Status chips

- **Style:** small bold label on its signal fill (PASS, DENY, PENDING, SIMULATED), 5 px radius, 2 px × 5 px padding, 11 px.
- **Use:** one chip per event or decision; never as decoration.

### Provenance pill

- **Style:** Provenance Amber text on transparent, 1 px Provenance Edge, 18 px radius, bold 11 px.
- **Use:** top-right of every console (REPLAY · SYNTHETIC, LOCAL · SIMULATED). Announced to assistive technology as a status.

### Cards / Containers (stage)

- **Corner Style:** 16 px (14 px for metric cards, 10 px for architecture nodes).
- **Background:** Glass Fill with 6 px backdrop blur.
- **Shadow Strategy:** none (The Glass Stage Rule).
- **Border:** 1 px Glass Edge; architecture nodes swap the edge to Glow Pink (entry/output) or Sunset Amber (orchestrator) to mark their role.
- **Internal Padding:** 1.4 rem (cards), 1.3 rem (metrics).

### Speaker cue

A one-line strip below the footer rule naming who drives the slide: 20 px avatar, name in Poppins 600 Sunset Amber, action in Lavender Text, a small amber ✦ between the two speakers. Roles are fixed: Érika is always the apprentice, who proposes and runs; David is always Merlín, who demands evidence. The cue names both on every content slide; what alternates is the dialogue, never the roles.

### Demo console (signature component)

The instrument layer. Header strip (Console Band) with the cyan panel name and the provenance pill; a command row of buttons and selects; a body of metric tiles, a progress track and an event log; a footer strip (Console Floor) with the current state on the left (or the error, in rose) and the truth line on the right (DATOS FICTICIOS · SIN CAMBIOS AZURE · LIVE DESHABILITADO). Fixed height, opaque, lifted. Counts and progress figures are Console Text; only the gate verdict takes its signal colour (PASS mint, DENY rose, PENDING honey, WAITING steel).

### MerlinOps mascot

Procedural 3D (three.js): a cone-robed wizard with hat, staff and orbiting stars in the template's blues and cyan, idling with a slow sway. It renders only while on screen, at the projector's pixel density. Under reduced motion or without WebGL it is replaced by a flat SVG of the same figure. It represents technical events, not an infallible AI, and the deck says so.

## Do's and Don'ts

### Do:

- **Do** keep the official NetCoreConf artwork (`slides/public/conference/official-*.webp`) unaltered as background and put speaker text, portraits, badges and QR codes on top as editable components.
- **Do** keep slide titles in the header band, left of the event logo, with the 200 px logo zone clear.
- **Do** label every synthetic number and run with its provenance (REPLAY, SIMULATED, SYNTHETIC, fixture) on the surface that shows it.
- **Do** use glass cards on the stage and opaque, lifted panels for anything interactive.
- **Do** keep console text at 9 canvas px or larger, and keep stage body text at 1.1 rem.
- **Do** self-host every font and asset the deck needs; the venue may be offline.

### Don't:

- **Don't** recolour, crop, or redraw the organiser's artwork, the event logo, or the Microsoft MVP badge.
- **Don't** add shadows to stage cards or glass and blur to consoles.
- **Don't** use a signal colour (mint, rose, honey, steel, provenance amber) for decoration inside a console.
- **Don't** load fonts or icons from a CDN, or reintroduce the Seriph theme's PT Serif / PT Mono.
- **Don't** present simulated or replayed results without their provenance label.
