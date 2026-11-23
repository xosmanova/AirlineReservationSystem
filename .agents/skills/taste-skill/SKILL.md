---
name: taste-skill
description: >-
  Provides aesthetic guidelines, UI tokens, and UX best practices for building
  clean, premium, accessible, and responsive vanilla HTML5/CSS3/JS client applications
  without external UI frameworks (no React, no Tailwind, no Bootstrap). Use when designing
  and implementing user interfaces, CSS design tokens, responsive layouts, and UX flows.
---

# Taste Skill: Premium Airline Client Design System

This skill enforces high-taste aesthetic standards, robust UX principles, and accessibility
guidelines for the **SkyReserve** client web application. It guides the creation of `docs/DESIGN.md`,
`css/tokens.css`, responsive components, and UI interactions using pure, unbloated web technologies.

---

## 1. Core Principles & Philosophy

1. **Anti-Generic & Premium Airline Aesthetic:**
   - Avoid generic "template AI" or corporate Bootstrap looks (blue gradient buttons with harsh bevels, cluttered layouts).
   - Draw inspiration from modern, elegant airline interfaces (clean deep navy `#0A2540`, crisp sky blue `#0066CC`, fresh mint accent `#00D4B2`, crisp white `#FFFFFF`, and warm slate `#0F172A`).
   - Prioritize generous white space, clear visual hierarchy, and breathing room between flight cards, forms, and seat maps.

2. **Strict Tech Stack Constraints:**
   - **Zero external CSS/JS frameworks:** No React, Vue, Tailwind, Bootstrap, GSAP, or heavy jQuery.
   - **Pure Vanilla Web:** Semantic HTML5, Modern CSS (Flexbox, Grid, CSS Custom Properties/Variables), and modular ES6+ JavaScript.
   - **Performance:** Instant first contentful paint (FCP), zero build-step overhead, and lightweight static assets.

3. **Language & Typography:**
   - Full native support for the Azerbaijani Latin alphabet:
     `ə, ı, ö, ğ, ç, ş, ü / Ə, I, Ö, Ğ, Ç, Ş, Ü`.
   - Font stack must render Azerbaijani glyphs flawlessly:
     `system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif`.
   - Never use fonts that render Azerbaijani `ə` or `ı` with odd font-fallback substitutions.

4. **Accessibility (WCAG 2.1 AA):**
   - Minimum color contrast ratio: 4.5:1 for standard body text, 3:1 for large headings and UI icons.
   - Never convey status purely by color (e.g., seat map states must combine color, icons/patterns, and `aria-label`).
   - Keyboard accessible: Visible `:focus-visible` outlines on all interactive elements (buttons, inputs, links, seat buttons).
   - Minimum touch target: 44x44px for buttons, seat selection tiles, and nav triggers.

---

## 2. Design Tokens (`css/tokens.css`)

All colors, dimensions, typography, and shadows must be driven by standard CSS custom properties:

```css
:root {
  /* Brand Palette */
  --color-primary: #0052cc;
  --color-primary-hover: #0747a6;
  --color-primary-light: #deebff;
  --color-navy: #0a2540;
  --color-navy-dark: #061727;
  --color-accent: #00c7e6;

  /* Neutral Surface & Borders */
  --color-bg-page: #f8fafc;
  --color-bg-card: #ffffff;
  --color-bg-muted: #f1f5f9;
  --color-border: #e2e8f0;
  --color-border-focus: #0052cc;

  /* Typography Colors */
  --color-text-main: #0f172a;
  --color-text-muted: #64748b;
  --color-text-inverse: #ffffff;

  /* Semantic Feedback Colors */
  --color-success: #10b981;
  --color-success-bg: #ecfdf5;
  --color-warning: #f59e0b;
  --color-warning-bg: #fffbeb;
  --color-danger: #ef4444;
  --color-danger-bg: #fef2f2;
  --color-info: #3b82f6;
  --color-info-bg: #eff6ff;

  /* Seat Status Colors */
  --seat-available: #e2e8f0;
  --seat-available-border: #94a3b8;
  --seat-selected: #0052cc;
  --seat-occupied: #94a3b8;
  --seat-held: #f59e0b;
  --seat-blocked: #cbd5e1;

  /* Spacing Scale (4px baseline) */
  --space-1: 0.25rem;  /* 4px */
  --space-2: 0.5rem;   /* 8px */
  --space-3: 0.75rem;  /* 12px */
  --space-4: 1rem;     /* 16px */
  --space-5: 1.25rem;  /* 20px */
  --space-6: 1.5rem;   /* 24px */
  --space-8: 2rem;     /* 32px */
  --space-10: 2.5rem;  /* 40px */
  --space-12: 3rem;    /* 48px */

  /* Typography Scale */
  --font-family: system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
  --text-xs: 0.75rem;   /* 12px */
  --text-sm: 0.875rem;  /* 14px */
  --text-base: 1rem;    /* 16px */
  --text-lg: 1.125rem;  /* 18px */
  --text-xl: 1.25rem;   /* 20px */
  --text-2xl: 1.5rem;   /* 24px */
  --text-3xl: 1.875rem; /* 30px */

  /* Elevation Shadows */
  --shadow-sm: 0 1px 2px 0 rgba(15, 23, 42, 0.05);
  --shadow-md: 0 4px 6px -1px rgba(15, 23, 42, 0.1), 0 2px 4px -2px rgba(15, 23, 42, 0.1);
  --shadow-lg: 0 10px 15px -3px rgba(15, 23, 42, 0.1), 0 4px 6px -4px rgba(15, 23, 42, 0.1);

  /* Border Radii */
  --radius-sm: 4px;
  --radius-md: 8px;
  --radius-lg: 12px;
  --radius-xl: 16px;
  --radius-full: 9999px;

  /* Transitions */
  --transition-fast: 150ms ease-in-out;
  --transition-normal: 250ms ease-in-out;
}
```

---

## 3. Component Architecture & UI Patterns

### A. Navigation & Shell (`navbar.js`, `navbar.css`)
- Clean, fixed or sticky header with brand logo ("SkyReserve"), links (Uçuş axtarışı, Rezervasiyalarım), and user authentication pill.
- If logged in: displays user name, role, and "Çıxış" button.
- If logged out: displays "Giriş" and "Qeydiyyat" buttons.
- Fully responsive with mobile hamburger toggle and accessible ARIA attributes (`aria-expanded`, `aria-label`).

### B. Standardized Toast Notifications (`toast.js`, `toast.css`)
- Non-blocking notification toasts anchored at top-right or bottom-center.
- Types: `success`, `error`, `warning`, `info`.
- Auto-dismiss after 4 seconds with smooth fade/slide animation.
- Includes close icon (`✕`) and accessible announcement (`role="alert"`).

### C. Accessible Modal Dialogs (`modal.js`, `modal.css`)
- Overlay backdrop with subtle blur (`backdrop-filter: blur(4px)`).
- Traps focus inside modal while open, closes on `Escape` key or backdrop click.
- Restores focus to the triggering element upon closing.
- Disables background page scrolling (`overflow: hidden` on `<body>`).

### D. Form Inputs & Client Validation (`validators.js`, `auth.js`)
- Form inputs have clear floating or stacked `<label>` elements (never placeholder-only).
- Validation state indicators:
  - Error: Red border, error icon, descriptive helper text beneath input.
  - Success: Subtle green check indicator.
- Submit buttons enter a loading state during async API fetch (spinner + disabled state to prevent duplicate submissions).

---

## 4. Responsive Breakpoints

Always design mobile-first:
1. **Compact Mobile (360px - 640px):** Single-column layout, full-width touch cards, sticky bottom action bars for booking summaries.
2. **Tablet (641px - 1024px):** 2-column forms, responsive flight result cards, horizontal scrolling for aircraft seat layout if needed.
3. **Desktop (1025px - 1280px+):** Sidebar filters + flight cards grid, sticky price breakdown summary, multi-column seat map.

---

## 5. UI Audit Checklist (Day 27 Refinement)

Before declaring any client feature complete, verify:
- [ ] No horizontal overflow / horizontal scrollbar on mobile viewports (360px).
- [ ] Azerbaijani characters (`ə`, `ğ`, `ı`, `ö`, `ş`, `ü`) render cleanly without mismatched font glyphs.
- [ ] Tab navigation reaches every button and input with a clearly visible focus outline.
- [ ] API error messages from `ApiResponse.Message` display in user-friendly toasts without raw JSON leaks.
- [ ] Expired hold countdown triggers visual warning before timing out and returning to search.
