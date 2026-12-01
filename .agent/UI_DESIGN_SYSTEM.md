# VIACO WEB UI DESIGN SYSTEM (FROM MOCKUPS)

## 1. BRANDING & COLOR PALETTE
- **Brand Mark:** `VIACO` wordmark in Deep Forest Green (`#0A3622`) with Lime Leaf geometric triangle accent (`#8CC63F`) inside the 'A' (and standalone 'V' icon mark in `#5CB82A` -> `#8CC63F`).
- **Left Navigation Sidebar:** Deep Forest Gradient (`linear-gradient(180deg, #06371B 0%, #0A4D26 60%, #052914 100%)`) with subtle organic wave overlay.
  - Active Nav Item Pill: Vibrant Emerald (`#2E8B3E`) with white text & rounded corners (`10px`).
  - Bottom Profile Card: Dark translucent green border (`rgba(255,255,255,0.15)`), circular monogram avatar (`MB`, `AG`, `MG`), name, and role subtitle.
- **Main Canvas Background:** Soft Off-White / Cool Alabaster (`#F6F8F7`).
- **Surface Cards:** Pure White (`#FFFFFF`), `1px solid #E2E8E5` border, `12px` border-radius, subtle elevation.
- **Primary Action Buttons:** Deep Forest Green (`#0D5C2E`, hover `#094221`) with white text (`Weiter >`, `Erfahrung melden`, `+ Neue Person hinzufügen`, `Bestätigen`).
- **Secondary / Highlight Badges:** Soft Mint Tint (`#E8F5E9`) with Forest Green text (`#1B5E20`) for KPI icons, date pills (`2018`, `Heute`), and active chat bubbles.

## 2. GLOBAL 3-COLUMN LAYOUT SHELL
All 3 modules share a consistent shell:
1. **Left Sidebar (`240px` fixed):** VIACO Logo + Module Title (`VIACO Journey` / `VIACO Wissenshub` / `VIACO Hub`), primary navigation menu, bottom `Hilfe` & `Einstellungen`, and logged-in user switcher (useful for Client Demo role switching!).
2. **Center Workspace (`flex-1`):** Top breadcrumb (`Overview > Onboarding Journey`), header title + subtitle, KPI summary strip (in Hub & Management), and main interactive card area.
3. **Right Contextual Panel (`360px`–`380px` fixed):**
   - In **Journey**: `VIACO AI — Dein persönlicher Onboarding-Mentor` (Chat stream, clickable `Quelle:` citation cards, bottom input `Stelle eine Frage ...`).
   - In **Wissenshub**: Top `VIACO AI` quick search + Bottom `Erkannte Erkenntnis bestätigen` card (`Problem`, `Lösung`, `Datum`, `Mitarbeiter`, `Bestätigen` / `Bearbeiten` buttons).
   - In **Management Hub**: Selected Employee Inspector (`Max Behzadi`, metadata rows `Journey-Start`, `Mentor`, `Standort`, 7-step checklist `Onboarding-Schritte (4 von 7 abgeschlossen)`, and `Qualitative Fortschrittsindikatoren` progress bars).