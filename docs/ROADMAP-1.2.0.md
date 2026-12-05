# Magpie — roadmap and approved designs for 1.2.0

Everything here was **approved by Krishna on 28 Sep 2026** (designs B1–B7, AD1–AD4 on the design canvas). This file is the text version so Claude Code can build without the canvas. Build order (default, Krishna may reorder): dark theme → rules → signatures + quick replies → Gatekeeper + Set aside → auto-delete + OTP delete → invites → contacts → calendar.

Ship as one release **1.2.0** or as 1.2.0 / 1.2.1 / … — releasing is automatic: merging a PR that sets a new version publishes it (design E1, `docs/CI-CD.md`).

## Queue

| # | Item | Design | Status | GitHub |
|---|---|---|---|---|
| 5 | Fixes from real Gmail use | — | Log of 29 Sep – 10 Oct reviewed: offline noise, certificate check after wake-up, lost queued changes, Gmail FETCH NO, unreadable emails — fixed in 8.1.1 (PR #96); ask for the next `magpie.log` after real use of 8.1.1 | [#1](https://github.com/krishnabhunia/Magpie-email-client/issues/1) |
| 6 | Dark theme (Match Windows / Light / Dark) | B1 | Built — not yet tried on Windows | [#2](https://github.com/krishnabhunia/Magpie-email-client/issues/2) |
| 7 | Calendar — Day / Week / Month / Agenda, Google Calendar sync | B2 | Built (3.0.0) — not yet tried on Windows; each Google account must sign in again once (calendar scope) | [#3](https://github.com/krishnabhunia/Magpie-email-client/issues/3) |
| 8 | Meeting invites in threads — Accept / Maybe / Decline | B3 | Built — not yet tried on Windows. Calendar is now built (#7); still to do: an answer in the email also shown in Magpie's calendar right away, "Open in Calendar", clash line from the calendar | [#4](https://github.com/krishnabhunia/Magpie-email-client/issues/4) |
| 9 | Contacts (Google Contacts) + recipient auto-complete | B4 | People API on (Krishna, 10 Oct 2026) · Built (9.0.0, Windows) — not yet tried on Windows; each Google account must sign in again once (contacts scope); Mac keeps its suggestions from people seen in mail | [#5](https://github.com/krishnabhunia/Magpie-email-client/issues/5) |
| 10 | Rules / filters | B5 | Built — not yet tried on Windows | [#6](https://github.com/krishnabhunia/Magpie-email-client/issues/6) |
| 11 | Signatures per account + quick replies | B6 | Built — not yet tried on Windows | [#7](https://github.com/krishnabhunia/Magpie-email-client/issues/7) |
| 12 | Gatekeeper + Set aside (key L) | B7 | Built — not yet tried on Windows; set aside / gate are kept on this PC (not synced to phone) | [#8](https://github.com/krishnabhunia/Magpie-email-client/issues/8) |
| 13 | Auto-delete future mail from a sender / domain | AD1–AD4 | Built — not yet tried on Windows (schema v5) | [#9](https://github.com/krishnabhunia/Magpie-email-client/issues/9) |
| 14 | OTP delete — per sender, 24 h after arrival | AD1–AD3 | Built — not yet tried on Windows | [#10](https://github.com/krishnabhunia/Magpie-email-client/issues/10) |
| 15 | Code signing | — | Parked (stay unsigned) | [#11](https://github.com/krishnabhunia/Magpie-email-client/issues/11) |
| 16 | Version number in the main window (title bar) | V1 (below) | Approved 29 Sep 2026 · Built — not yet tried on Windows | [#13](https://github.com/krishnabhunia/Magpie-email-client/issues/13) |
| 17 | Automatic CI + CD: release PR, test versions, release on merge | R1 → E1 (`docs/CI-CD.md`) | R1 built 29 Sep 2026, replaced the same day by E1 (approved 29 Sep 2026: the evict-uninstaller way, no token) · Built | [#14](https://github.com/krishnabhunia/Magpie-email-client/issues/14) |
| 18 | Release zip with only `installer/` and `portable/` folders | Z1 (`docs/CI-CD.md`) | Approved 29 Sep 2026 · Built — not yet tried on Windows | [#15](https://github.com/krishnabhunia/Magpie-email-client/issues/15) |
| 19 | "Auto update": install new versions in the background, check once a day | A1 | Approved 29 Sep 2026 · Built — not yet tried on Windows | [#17](https://github.com/krishnabhunia/Magpie-email-client/issues/17) |
| 20 | Installer updates a running Magpie by itself | I1 | Approved 29 Sep 2026 · Built — not yet tried on Windows | [#18](https://github.com/krishnabhunia/Magpie-email-client/issues/18) |
| 21 | Back up and restore every setting in one password-locked file (reinstall without setting anything up) | EX1 (below) | Design shown 29 Sep 2026 · Built — not yet tried on Windows | [#23](https://github.com/krishnabhunia/Magpie-email-client/issues/23) |
| 22 | Keep the mail in a folder you choose (another / encrypted drive) | DL1 (below) | Design shown 29 Sep 2026 · Encryption option A approved 29 Sep 2026 · Built — not yet tried on Windows | [#24](https://github.com/krishnabhunia/Magpie-email-client/issues/24) |
| 23 | Download 90 days, attachments only when opened; changeable when adding an account and later | DS1 (below) | Design shown 29 Sep 2026 · Built — not yet tried on Windows | [#25](https://github.com/krishnabhunia/Magpie-email-client/issues/25) |
| 24 | Settings: "Apply" next to "Save and close" | (below) | Shown 29 Sep 2026 · Built — not yet tried on Windows | [#27](https://github.com/krishnabhunia/Magpie-email-client/issues/27) |
| 25 | Several AI connections: add, customise, test, delete | AI2 (below) | Shown 29 Sep 2026 · Built — not yet tried on Windows | [#28](https://github.com/krishnabhunia/Magpie-email-client/issues/28) |
| 26 | Folder details card delay: 50 to 1000 ms in steps of 50 | (below) | Built | [#29](https://github.com/krishnabhunia/Magpie-email-client/issues/29) |
| 27 | Better layout for the buttons on email rows | RB1 (below) | RB1 approved 29 Sep 2026 · Built — not yet tried on Windows | [#30](https://github.com/krishnabhunia/Magpie-email-client/issues/30) |
| 28 | Bug: can't type a signature; get the Gmail signature | B6 fix (below) | Built — not yet tried on Windows | [#31](https://github.com/krishnabhunia/Magpie-email-client/issues/31) |
| 29 | Send a test notification | (below) | Built | [#32](https://github.com/krishnabhunia/Magpie-email-client/issues/32) |
| 30 | Bug: emails reload every time they're opened — reader loads from this PC first | RL1 (below) | Built 30 Sep 2026 — not yet tried on Windows | [#33](https://github.com/krishnabhunia/Magpie-email-client/issues/33) |
| 31 | Settings: Apply · Apply and Close · Cancel, enabled only when something changed; Apply is the default | AP1 (below) | Built 30 Sep 2026 — not yet tried on Windows | [#34](https://github.com/krishnabhunia/Magpie-email-client/issues/34) |
| 32 | Collapsible: Sign-in apps, each account card, each template | CL1 (below) | Built 30 Sep 2026 — not yet tried on Windows | [#35](https://github.com/krishnabhunia/Magpie-email-client/issues/35) |
| 33 | "Sign in again" enabled only when the sign-in has expired | (below) | Built 30 Sep 2026 | [#36](https://github.com/krishnabhunia/Magpie-email-client/issues/36) |
| 34 | Your details per account: contact number, job title, company | AC1 (below) | Built 30 Sep 2026 | [#37](https://github.com/krishnabhunia/Magpie-email-client/issues/37) |
| 35 | Default signature: "Thanks and Regards", name, contact number | SG1 (below) | Built 30 Sep 2026 | [#38](https://github.com/krishnabhunia/Magpie-email-client/issues/38) |
| 36 | Version rule: x = feature added / big UI change, y = feature changed, z = fix; a new number with every update | VB1 (below) | Approved 30 Sep 2026 · Built | [#41](https://github.com/krishnabhunia/Magpie-email-client/issues/41) |
| 37 | Settings: "Cancel" becomes "Close" | (below) | Built 30 Sep 2026 | [#44](https://github.com/krishnabhunia/Magpie-email-client/issues/44) |
| 38 | Bug: picking another email still shows the previous one — switch at once (or blank) | (below) | Built 30 Sep 2026 — not yet tried on Windows | [#45](https://github.com/krishnabhunia/Magpie-email-client/issues/45) |
| 39 | Bug: emails still come from the server and open slowly — superfast loading | (below) | Built 30 Sep 2026 — not yet tried on Windows | [#46](https://github.com/krishnabhunia/Magpie-email-client/issues/46) |
| 40 | Check that the chosen days (e.g. 90) really are on this PC | (below) | Built 30 Sep 2026 — tested against a real IMAP server | [#47](https://github.com/krishnabhunia/Magpie-email-client/issues/47) |
| 41 | Row buttons on hover not arranged properly | RB4 (below) | RB4 approved 30 Sep 2026 · Built — not yet tried on Windows | [#43](https://github.com/krishnabhunia/Magpie-email-client/issues/43) |
| 42 | Release workflow closes the issues a release ships | (CI) | Built 30 Sep 2026 — runs first on the next release | [#48](https://github.com/krishnabhunia/Magpie-email-client/issues/48) |
| 43 | Hover menus on email address, subject and attachments in the reading pane | HM1 (HTML) | Approved 30 Sep 2026 (all options) · Released 3.0.0 — tried in a browser, not yet on Windows; E6 (Add to contacts) comes with #9 | [#50](https://github.com/krishnabhunia/Magpie-email-client/issues/50) |
| 44 | Bin / Trash: Empty Trash, move to folder, more options | TB1 (HTML) | Approved 1 Oct 2026 · Built (4.0.0) — server side tested against Dovecot; not yet tried on Windows | [#51](https://github.com/krishnabhunia/Magpie-email-client/issues/51) |
| 45 | Delete options that include past emails | DP1 (HTML) | Approved 1 Oct 2026 · Built (4.0.0) — not yet tried on Windows; folded into the DX1 dialog (#51) | [#52](https://github.com/krishnabhunia/Magpie-email-client/issues/52) |
| 46 | Checkboxes on email rows + select by filter | SL1 (HTML) | Approved 1 Oct 2026 · Built (4.0.0) — not yet tried on Windows | [#53](https://github.com/krishnabhunia/Magpie-email-client/issues/53) |
| 47 | Show when an auto-deleted email will be deleted: on hover, on its row, in the reading pane | DD1 (HTML) | All 10 options built as a trial (Settings → Appearance → Deletion dates) so Krishna can try each in the test version, 7 Oct 2026 — waiting for his pick | [#55](https://github.com/krishnabhunia/Magpie-email-client/issues/55) |
| 48 | Bug: the same auto-delete rule can be added twice | (fix) | Built (4.0.0) — one rule per sender, doubles merged at start | [#55](https://github.com/krishnabhunia/Magpie-email-client/issues/55) |
| 49 | Bug: menus show a vertical cut line (submenus in the Windows look) | (fix) | Built (4.0.0) — not yet tried on Windows | — |
| 50 | Update button at the top-right of the title bar (always visible; replaces the green pill) | UB1 (HTML) | Approved 7 Oct 2026 — UB1-a · Built — not yet tried on Windows | [#59](https://github.com/krishnabhunia/Magpie-email-client/issues/59) |
| 51 | Delete three ways: Shift+Del forever · past emails from a sender/domain keeping the last N · future auto-delete, one dialog | DX1 (HTML) | Approved 7 Oct 2026 — DX1-A + DX1-B1 · Built — not yet tried on Windows | [#60](https://github.com/krishnabhunia/Magpie-email-client/issues/60) |
| 53 | Open an email in its own window: double-click, Enter, right-click → Open in new window, a New window toolbar button; the full toolbar and banners, Previous / Next, one window per email, size and place remembered | OW1 · [canvas](https://claude.ai/artifact/Ak2EzF73BzXtF37dQwzuAD) | Queued 7 Oct 2026 as "reader only" · asked again 23 Nov 2026 ("when I double click on an email it doesn't open in a new window") + designs A (full window) / B (simple window) / C (tabs) shown 23 Nov 2026 · "build under Q53" — **A** (the recommended one) · Built in 21.0.0 (Windows; no Mac window yet) — checked by build, static checks and the CI smoke test only, not yet seen by eye | [#62](https://github.com/krishnabhunia/Magpie-email-client/issues/62) |
| 70 | Superhuman-inspired local productivity workspace | [Workspace design](PRODUCTIVITY-WORKSPACE.md) | Approved 8 Oct 2026 · Implemented in feature PR with automated Windows checks; device smoke test pending | [#83](https://github.com/krishnabhunia/Magpie-email-client/issues/83) |
| 71 | Sign in once on a new PC and every account comes along, added at the same time (like Spark desktop) | SY1 (HTML, below) | Approved 30 Oct 2026 — **A** (hidden "Magpie Sync" folder in the home mailbox) + **SA1** (sign-in apps built into each release) · Built (12.0.0, Windows) — not yet tried on Windows; Mac / Android later | [#85](https://github.com/krishnabhunia/Magpie-email-client/issues/85) |
| 72 | Fix 7.0.0 startup crash from search button styles | Patch regression | Fixed in PR #89; full main-window construction checks pass; device verification pending | [#88](https://github.com/krishnabhunia/Magpie-email-client/issues/88) |
| 73 | Show update button only for a newer GitHub release; label Update to vx.y.z | Requested 9 Oct 2026 | Implemented with native state and binding checks; device verification pending | [#90](https://github.com/krishnabhunia/Magpie-email-client/issues/90) |
| 69 | Add account: sign in with Google first (Continue with Google / Microsoft / Other) | GS1 (HTML) | Design shown 9 Oct 2026 — waiting for approval | [#92](https://github.com/krishnabhunia/Magpie-email-client/issues/92) |
| 74 | Magpie for macOS + repo layout + one Windows/macOS/Android workflow (GitHub Skills rules) | PX1 (plan) | Approved 10 Oct 2026 — PR A (layout, workflow, Magpie_x.y.z.zip, update check at every start) built; PR B (Magpie for Mac first version, 8.0.0: Avalonia 12 / .NET 10, WKWebView reader + editor, accounts, compose, self-update from the .dmg) built — not yet tried on a Mac; PR C (Mac parity) next | [#93](https://github.com/krishnabhunia/Magpie-email-client/issues/93) |
| 75 | AI model drop-down filled by the provider: new Claude (and OpenAI / Ollama) models appear by themselves, "New" pill, built-in fallback, key above model | AM1 | Approved 22 Oct 2026 — built in PR #99 (8.1.0) | [#98](https://github.com/krishnabhunia/Magpie-email-client/issues/98) |
| 76 | New look for Magpie for Windows: type scale, colour tokens, spacing, motion, Light + Dark + Match Windows themes (directions UX1 Clear desk / UX2 Reading room / UX3 Command center) | UX1–UX3 | Design shown 24 Oct 2026 — awaiting approval | [#101](https://github.com/krishnabhunia/Magpie-email-client/issues/101) |
| 80 | Individual font family and text-size settings for all Magpie-owned Windows text roles <!-- ghpr-request: magpie-fonts-ai-replies-20261024-01a16e5a-typography --> | [FR1-r1 / screen 01](designs/FR1-r1-fonts-ai-replies.html) | Implementation authorized 24 Oct 2026 — built in [PR #109](https://github.com/krishnabhunia/Magpie-email-client/pull/109) (10.0.0); review and current-head CI tracked in that PR | [#103](https://github.com/krishnabhunia/Magpie-email-client/issues/103) |
| 81 | Generate an AI draft after clicking Reply or Reply All <!-- ghpr-request: magpie-fonts-ai-replies-20261024-01a16e5a-reply-click --> | [FR1-r1 / screen 03](designs/FR1-r1-fonts-ai-replies.html) | Implementation authorized 24 Oct 2026 — built in [PR #109](https://github.com/krishnabhunia/Magpie-email-client/pull/109) (10.0.0); review and current-head CI tracked in that PR | [#104](https://github.com/krishnabhunia/Magpie-email-client/issues/104) |
| 82 | AI reply switches and customisable tone, purpose and writing defaults <!-- ghpr-request: magpie-fonts-ai-replies-20261024-01a16e5a-reply-preferences --> | [FR1-r1 / screen 02](designs/FR1-r1-fonts-ai-replies.html) | Implementation authorized 24 Oct 2026 — built in [PR #109](https://github.com/krishnabhunia/Magpie-email-client/pull/109) (10.0.0); review and current-head CI tracked in that PR | [#105](https://github.com/krishnabhunia/Magpie-email-client/issues/105) |
| 83 | Gmail labels fold in the sidebar (nested labels under their parent; one Labels group) | [LB1](designs/LB1-gmail-labels.html) · [screens](https://claude.ai/artifact/EuyJW9nfY534gTUYpijG48) | Approved 30 Oct 2026 — **C** with the right-click menu · Built (Windows) — not yet tried on Windows; Mac / Android later | [#110](https://github.com/krishnabhunia/Magpie-email-client/issues/110) |
| 85 | AI note when Forward is clicked | [AW1 / screen 02](designs/AW1-ai-writing.html) | Requested + design shown + approved 30 Oct 2026 · Built in 13.0.0 (Windows) — not yet tried on Windows with a real provider | [#113](https://github.com/krishnabhunia/Magpie-email-client/issues/113) |
| 86 | "What the reply says": change the response type (Yes → No) before the AI writes | [AW1 / screen 01](designs/AW1-ai-writing.html) | Requested + design shown + approved 30 Oct 2026 · Built in 13.0.0 (Windows) — not yet tried on Windows with a real provider | [#114](https://github.com/krishnabhunia/Magpie-email-client/issues/114) |
| 87 | AI writing: tone, formality and culture & etiquette options (+ remember per contact) | [AW1 / screens 01, 03](designs/AW1-ai-writing.html) | Requested + design shown + approved 30 Oct 2026 · Built in 13.0.0 (Windows) — not yet tried on Windows with a real provider | [#115](https://github.com/krishnabhunia/Magpie-email-client/issues/115) |
| 88 | Separate Windows, macOS and Android CI pipelines, with release assembly independent of every platform build | (CI, Krishna 2 Nov 2026) | Approved 2 Nov 2026 — implementation in a separate PR, exact-revision artifacts and CI verification pending | [#120](https://github.com/krishnabhunia/Magpie-email-client/issues/120) |
| 89 | Start-up screen (splash) while Magpie opens | [SP1](designs/SP1-splash.html) · [screens](https://claude.ai/artifact/4hchUo1ZADWhMG15bJXwVr) | Requested + designs shown + approved 3 Nov 2026 — **B** (Start-up steps) · Built in 14.0.0 (Windows) — not yet tried on Windows; Mac later | — (this session could not create issues) |
| 90 | Version picker look: confirm screen (From → To + steps), beta-skips-stable note, Updates / Version history tabs, On this PC marks | VP1 (version picker mock-ups, Evict + Magpie) | Approved 30 Oct 2026 · Built in 14.1.0 (PR #131) · **Reverted** at Krishna's request, 5 Nov 2026 (only PR #131's changes; the version manager, beta tags and release notes from other PRs stay) — still in the queue | [#130](https://github.com/krishnabhunia/Magpie-email-client/issues/130) |
| 91 | Complete compose experience (60 approved features): combine Balanced (A), Focus (B) and Studio (C) | [CW2 hybrid design](designs/CW2-compose-hybrid.md) | Approved 5 Nov 2026. Built on Windows in 15.0.0–16.1.0 (PRs #136, #145, #147). Claude's parallel CW1 build (PR #137, [CW1 design](designs/CW1-compose.html)) was dropped in favour of it (Krishna, 9 Nov 2026: "main wins, port the gaps"); PR #137 now adds only the CW1 pieces main lacked — Settings → General → Writing emails and the per-account Replies go to. Windows not yet tried. | [#132](https://github.com/krishnabhunia/Magpie-email-client/issues/132) |
| 92 | Attach cloud files with recipient access review | CW2 phase 3 | Approved as part of the 60-feature scope; requires provider permissions and separate end-to-end checks. | [#133](https://github.com/krishnabhunia/Magpie-email-client/issues/133) |
| 93 | S/MIME and PGP signing/encryption | CW2 phase 3 | Approved as a capability goal; keys, recipient support and security validation require their own design and tests. | [#134](https://github.com/krishnabhunia/Magpie-email-client/issues/134) |
| 94 | Delivery-status notifications | CW2 phase 3 | Approved as a capability goal; SMTP support is not universal, so the UI must explain supported vs unsupported behaviour. | [#135](https://github.com/krishnabhunia/Magpie-email-client/issues/135) |
| 95 | Short test-version names `x.y.z-betaNNN` reserved in CI, and an Info window (This build · What's implemented · What's new · Under the hood) on Windows and Mac, with `docs/FEATURES.md` | BT1 A · BT2 · IN1 (canvas "Short beta tags + Info panel — Magpie · Evict · Remindly") | Approved 5 Nov 2026 · Short test names already shipped on main (14.2.0, PR #141); the Info window is built for 18.0.0 and replaces the separate What's New button (one ⓘ, Krishna 9 Nov 2026) — Windows and Mac UI not yet run by anyone (cloud session) | [#138](https://github.com/krishnabhunia/Magpie-email-client/issues/138) |
| 96 | Reader: see every To, Cc and Bcc address of an email (Bcc kept for sent emails) | RC1 · [screens](https://claude.ai/artifact/RwNgody6QKpE8g59GD4N5i) | Reported with a screenshot + designs shown + approved 13 Nov 2026 — **B** (Details card) · Built in 19.0.0 (Windows; the card is in the shared reading page, so Mac too) — not yet tried on Windows or a Mac | [#153](https://github.com/krishnabhunia/Magpie-email-client/issues/153) |
| 97 | Every email with one address, received and sent: counts on the address card, "Emails you sent to", a list with one row per email, Search the server too | PE1 · [screens](https://claude.ai/artifact/RwNgody6QKpE8g59GD4N5i) | Reported with a screenshot + designs shown + approved 13 Nov 2026 · Built in 19.0.0 (Windows) — not yet tried on Windows; Mac later | [#154](https://github.com/krishnabhunia/Magpie-email-client/issues/154) |
| 98 | Reader: copy one address, one group (To, Cc, Bcc), or all addresses one per line under To / CC / BCC | CP1 · [screens](https://claude.ai/artifact/Kz5uwANMYaejcZsZa9uWwt) | Asked 14 Nov 2026 + designs A (copy buttons) / B (plus tick boxes) shown + approved 14 Nov 2026 — **A** · Built in 19.0.0 with #96 (the card is in the shared reading page, so Mac too) — not yet tried on Windows or a Mac | [#156](https://github.com/krishnabhunia/Magpie-email-client/issues/156) |
| 99 | Reader: a click outside the Details card (or Esc) closes it | CO1 · [canvas](https://claude.ai/artifact/Vb2TTCN2ZWDme4HMytwFQk) | Asked 14 Nov 2026 + design shown + approved 14 Nov 2026 · Built in 19.0.0 with #96 (page part on Mac too; the click elsewhere in the window is Windows) — not yet tried on Windows or a Mac | [#157](https://github.com/krishnabhunia/Magpie-email-client/issues/157) |
| 100 | Reader: see the email headers | HD1 · [canvas](https://claude.ai/artifact/Vb2TTCN2ZWDme4HMytwFQk) | Asked 14 Nov 2026 + designs A (own window) / B (inside the card) shown + approved 14 Nov 2026 — **A** · Built in 19.0.0 with #96 (Windows; Mac later) — the window was opened by the CI smoke test only, not yet seen by eye | [#158](https://github.com/krishnabhunia/Magpie-email-client/issues/158) |
| 101 | Reader: Email ID and Gmail Conversation ID in the Details card, Copy email reference | ID1 · [canvas](https://claude.ai/artifact/Vb2TTCN2ZWDme4HMytwFQk) | Asked 14 Nov 2026 ("what ID shall I use to refer an email") + design shown + approved 14 Nov 2026 · Built in 19.0.0 with #96 (shared reading page, so Mac too) — not yet tried on Windows or a Mac | [#159](https://github.com/krishnabhunia/Magpie-email-client/issues/159) |
| 102 | Trash: label the emails that auto delete removed, with the date and time; a filter All · Auto-deleted · Deleted by you or elsewhere | AL1 · [canvas](https://claude.ai/artifact/NbohouyHT36WDRzE6Fntqv) | Asked 21 Nov 2026 + designs A (label + banner) / B (small mark + banner) / C (A plus a Trash filter) shown + approved 21 Nov 2026 — **C** · Built in 20.0.0 (Windows; the per-email note is in the shared reading page, the Mac app does not fill it yet) — the row label, filter and banner were checked by the CI smoke test only, not yet seen by eye | [#160](https://github.com/krishnabhunia/Magpie-email-client/issues/160) |
| 103 | Updates: separate Update and Downgrade windows — Update lists only newer versions (All · New Release · Beta Updates), Downgrade only older ones (All Older Version · Old Beta Version · Old Release Version) | UD1 · [canvas](https://claude.ai/artifact/PBsz2ovK6p6D7X8NBLw79S) | Asked 2 Dec 2026 for all his apps + designs shown and approved with the recommendations 2 Dec 2026 · Built in 22.0.0 (Windows; the Mac exact-version manager stays deferred) — checked by the CI smoke test only, not yet seen by eye | [#165](https://github.com/krishnabhunia/Magpie-email-client/issues/165) |
| 104 | Send with Magpie from the File Explorer / Finder right-click menu: separate files, ZIP, 7-Zip, RAR, TAR.GZ, ZIP each, Compress with options…; folders too; compression in the background; temporary archives deleted after a successful send | SM1–SM5 · [canvas](https://claude.ai/artifact/CFfPgjC5ZTAPmu1LyNT87q) | Asked 4 Dec 2026 + designs shown and approved with the recommendation (A) 4 Dec 2026 · Built in 23.0.0 (Windows: Explorer menu under Show more options; Mac: Finder Quick Actions, as a Finder extension needs a signed app) — checked by build, unit tests and static checks only, not yet run on Windows or a Mac | [#167](https://github.com/krishnabhunia/Magpie-email-client/issues/167) |
| 105 | Email the same people again: people you email together are saved as groups; one click starts a new email to the same To / Cc / Bcc with subject and text empty (signature kept); ask before a changed group is saved | RG1–RG5 · [canvas](https://claude.ai/artifact/4NoxrS9zcRr2XZRicmPw3b) | Asked 4 Dec 2026 + designs shown 4 Dec 2026 (A automatic / B manual; C ask at Send / D bar while writing; RG5 = where it is in the main window, added on his request) + approved — **A** (saved by themselves as Recent, last 20, pin + name) + **C** (ask at Send / when closing as a draft) + all five places · Built in 24.0.0 (Windows: all five places; Mac: ▾ next to New message, Message menu ⌥⌘N, Email them again, the question at Send — no Contacts page or toolbar button there) — not yet seen by eye on a PC or a Mac | [#168](https://github.com/krishnabhunia/Magpie-email-client/issues/168) |
| 106 | Groups: an icon for "Save recipients as group…" and the other group lines | RG6 (+ OP1) · [canvas](https://claude.ai/artifact/YNUZMEB3VBgo1oZpBoLmGt) | Asked and designs shown 5–6 Dec 2026 (with the option boards OP1 / OP2) + approved 6 Dec 2026 ("Build": the recommended option is the default, the other options are settings) — **People + pin** is the default icon of saved groups; bookmark and save arrow, and "Icons on every group line" (on), are in Settings → Toolbar & buttons → Group icons · Built in 25.0.0 (Windows; the Mac menus have no icons) — not yet seen by eye on a PC or a Mac | [#171](https://github.com/krishnabhunia/Magpie-email-client/issues/171) |
| 107 | Groups: make a recipient group from a blank start | RG7 (+ OP1) · [canvas](https://claude.ai/artifact/YNUZMEB3VBgo1oZpBoLmGt) | Asked and designs shown 5–6 Dec 2026 (with the option boards OP1 / OP2) + approved 6 Dec 2026 ("Build": the recommended option is the default, the other options are settings) — **A** (New group… window: name, From, To / Cc / Bcc with suggestions and paste) is the default; **B** (tick boxes on the Contacts page → New group from selected) is a setting, off · Built in 25.0.0 (Windows: New message ▾, Contacts → Groups, Ctrl+K; Mac: ▾ next to New message) — not yet seen by eye on a PC or a Mac | [#172](https://github.com/krishnabhunia/Magpie-email-client/issues/172) |
| 108 | Settings: drag to reorder the ordered lists | DR1 (+ OP2) · [canvas](https://claude.ai/artifact/YNUZMEB3VBgo1oZpBoLmGt) | Asked and designs shown 5–6 Dec 2026 (with the option boards OP1 / OP2) + approved 6 Dec 2026 ("Build": the recommended option is the default, the other options are settings) — **grip + ↑ ↓ kept** is the default; drag the whole row (no ↑ ↓) and grip + ↑ ↓ + dragging in the preview are in Settings → Toolbar & buttons → Reordering lists; all lists, no switch per list; Alt+↑ / Alt+↓ always · Built in 25.0.0 (Windows only: the Mac app has no ordered lists yet) — not yet seen by eye on a PC or a Mac | [#173](https://github.com/krishnabhunia/Magpie-email-client/issues/173) |
| 109 | Save an email as a file in a place the user chooses | SE1–SE2 (+ OP2) · [canvas](https://claude.ai/artifact/YNUZMEB3VBgo1oZpBoLmGt) | Asked and designs shown 5–6 Dec 2026 (with the option boards OP1 / OP2) + approved 6 Dec 2026 ("Build": the recommended option is the default, the other options are settings) — **Save to my folder, ▾ has Save as… and my places** is the default; Always ask where and Only save to my folder, the type (.eml default, PDF, web page, text), file name, sub-folders, attachments beside, Open folder, up to 5 places and the drag-out switch (on) are in Settings → General → Saving emails · Built in 25.0.0 (Windows: all of it, PDF through the web view; Mac: File → Save Email As… ⌘S and right-click, .eml or text) — the PDF is checked by the Windows smoke test in CI; the rest not yet seen by eye on a PC or a Mac | [#174](https://github.com/krishnabhunia/Magpie-email-client/issues/174) |
| 110 | Groups: a group of one recipient | RG8 (+ OP1) · [canvas](https://claude.ai/artifact/YNUZMEB3VBgo1oZpBoLmGt) | Asked and designs shown 5–6 Dec 2026 (with the option boards OP1 / OP2) + approved 6 Dec 2026 ("Build": the recommended option is the default, the other options are settings) — a group needs a name and at least one person; **Emails to two or more people** stays the default for what is remembered as a recent group, "Every email, also to one person" is the other choice (Settings → General → Writing emails) · Built in 25.0.0 (Windows and Mac) — not yet seen by eye on a PC or a Mac | [#175](https://github.com/krishnabhunia/Magpie-email-client/issues/175) |

Anything Krishna mentions in conversation is added here automatically (his standing rule); it leaves only when he explicitly rejects it. Every open item also has a GitHub issue (title prefix `[Q<n>]`, labels `1.2.0` / `approved` / `waiting-on-krishna` / `parked`); a new queue item gets an issue too, and the issue is closed when the item ships.

## #53 OW1 — An email in its own window (shown 23 Nov 2026, built as **A**)

Krishna: *"when I double click on an email it doesn't open in a new window, pls show me the designs to open email in a new window."* → designs A / B / C ([canvas](https://claude.ai/artifact/Ak2EzF73BzXtF37dQwzuAD)) → *"build under Q53. Also you didn't suggest your recommendation or preference?"* → recommendation **A** stated, and A built under Q53 (issue #62). He can still say B or C.

**Why it did not open:** the list had no double-click at all. A window for one conversation existed since the subject card (design HM1, line S3 "Open in its own window"), but it was a bare reader: no toolbar, no banners, no way to the next email, and only that one way in.

| Option | What it is | Verdict |
|---|---|---|
| **A — full window** | The reading pane in a window: toolbar, subject card, AI summary, invite, banners, Previous / Next, one window per email | **Built (recommended)**: an email kept open on a second screen has to be answered, filed or deleted from where it is |
| B — simple window | Subject, the email, Reply / Reply all / Forward only | Less to build, but every other action means going back to the main window |
| C — tabs | Emails open as tabs over the reading pane of the main window | Not a new window, which is what was asked; a second screen stays unused |

| Part | What was built (21.0.0) |
|---|---|
| Ways in | Double-click a row (not its tick box, avatar or row buttons) · **Enter** on the picked row · right-click → **Open in new window** (first line, also in Trash and Spam) · toolbar button **New window** (shown by default, also for a toolbar saved before; hide or move it in Settings → Toolbar & buttons) · the subject card's line S3 · Contacts → an email of a person. A draft kept on this PC still opens for writing. |
| The window | `ThreadWindow`: Previous / Next bar ("2 of 42 in Inbox", hidden when the email is not in the list on screen), then `ReaderHeadView` — the same view the reading pane uses — then the page. Own entry on the taskbar, title "subject — Magpie". |
| Shared head | The reading pane's toolbar, subject row, AI summary card, meeting invite, auto-deleted banner (AL1), delete-date banner and chip (DD1) and blocked-pictures bar moved out of `MainWindow.xaml` into `Views/ReaderHeadView.xaml`; `IReaderHost` + `Services/ReaderActions.cs` run the buttons for either host. So the window cannot fall behind the pane again. |
| Previous / Next | The list on screen when the window opened is taken along (conversations, in order). K / J or the buttons show the neighbour in the same window; one that is gone since is stepped over; one that has its own window is brought forward instead of shown twice. |
| One per email | `ThreadWindow.Open` keeps a table by account + conversation; opening again restores and activates the window, and takes it to the email that was opened when the list has one row per email. |
| Size and place | `AppSettings.EmailWindow` (`EmailWindowPlacement`): the last window closed decides. `EmailWindow.Place`: the saved place when it is still on one of the monitors (`Services/Screens.WorkAreas` asks Windows for each monitor, because the rectangle around monitors of different sizes has corners on no monitor), else a little inside the main window, else the middle of the main monitor; the size never larger than that monitor; each further open window 28 px down and right, starting again before it leaves the monitor. Where a window was closed is never a "settings change" (`SettingsChanges.Snapshot`). |
| Keys | Esc / Ctrl+W close · J / K · E archive · Del / Shift+Del · R / Shift+R / A · F · P · U · S snooze · L set aside. |
| Setting | Settings → General → **Double-click opens an email in its own window** (on). Off: double-click and Enter only pick the email. |
| Folder fix | Found while building: a reader's Archive / Delete / Move asked the main window which folders to act on *at that moment*. For a window that stays open that was the wrong folder as soon as the main window moved on. The window now keeps the folders of the list it was opened from (`ThreadViewModel.ActionFolders`, `ThreadWindow.FoldersFor`), and falls back to every folder but Sent / Drafts / All Mail / Starred / Important when the email has no copy there. Not asked for by Krishna; told to him in the PR. |
| Trash and Spam (21.0.1, [#163](https://github.com/krishnabhunia/Magpie-email-client/issues/163)) | Found by the review after #162 was merged: in 21.0.0 the fallback above included Trash and Spam, where Delete removes a copy for good, and a window stayed open when another app moved its email to Trash. Since 21.0.1 Trash and Spam are acted on only by a window opened from Trash or Spam, or on an email that is nowhere else (`EmailWindow.BinScope` / `ActionFolders`); any other window closes when its email is only there (`ClosesWhenBinned`), and Previous / Next step over such an email (`StepsOver`), except in a list that included Trash and Spam on purpose (the "emails with one address" list with Include them). |
| Settings (21.0.1) | The window's reader follows Settings as the reading pane does: AI switched off takes Summarise and a running summary away, a new text size redraws the page, another look for the deletion dates shows at once. In 21.0.0 only the reading pane did. |

**Limits:** the quick-reply and suggested-reply bars under the email stay in the main window only; the window's list for Previous / Next is the list as it was when the window opened (new mail that arrives later is not in it); Windows only, no Mac window yet; nothing here was seen on a real PC — build, XAML check and the CI smoke test (`EmailWindowSmoke.cs`, without the page's browser) only.

**Overlap:** issue #62 was also part of design SW1 (five small wins in one release, shown in another chat on 3 Nov 2026, waiting for approval). Building Q53 here takes it out of that bundle; the other four items of SW1 are untouched.

## #102 AL1 — Trash says which emails auto delete removed (shown and approved 21 Nov 2026: **C**)

Krishna: *"after deletion and when it goes to the bin, it doesn't show it has been deleted by Magpie auto delete. I want you to show label that it got deleted by magpie auto delete and date and time it got deleted."* → designs A / B / C ([canvas](https://claude.ai/artifact/NbohouyHT36WDRzE6Fntqv)) → *"Approved AL1 C"*.

**Why it did not show:** when auto delete moved an email to Trash, Magpie kept the time and the folder it came from (`trash_from`) but not the reason or the rule, and the local row is removed when the move is queued. The Trash copy arrives later by sync, so the note is matched by Message-ID.

| Part | What was built (20.0.0) |
|---|---|
| Record | `trash_from` gets `reason` / `rule_id` / `rule_line` (checked on every start, no schema number change). Written by `RunDueDeletes` (each email's rule as it reads then) and by "Delete emails from…" when the run has a rule. Deleting by hand writes no reason and clears an older one. The note ends when the mail check finds the email gone from Trash (put back or deleted for good in another app), so a later delete by hand of the same email is not shown as auto-deleted. |
| Row label | In Trash: **Auto-deleted · 21 Nov, 18:24** (year added when it is not this year), amber. Pointing at it: title, full date and time, the rule. A conversation with several auto-deleted emails shows the latest and says how many. |
| Banner | Above the open conversation: **Deleted by Magpie auto delete** · "Saturday, 21 November 2026, 18:24" · "Rule: … · Arrived 22 Oct 2026 · Was in Inbox" · **Restore** · **Edit rule** (only while the rule still exists). |
| Per-email note | "🗑 auto-deleted 21 Nov, 18:24" next to the date of each such email in the reading page. |
| Filter (C) | Over the Trash list, only when something auto-deleted is there: **All · n**, **Auto-deleted · n**, **Deleted by you or elsewhere · n**. A conversation counts as auto-deleted when any of its emails in Trash was. Back to All on leaving Trash. |
| Restore keeps it | Found while testing: a restored auto-deleted email got its timer again and went back to Trash at the next pass. `auto_delete_kept` (by Message-ID) now keeps a restored one from every rule. Not asked for by Krishna; told to him in the PR. |

**Limits:** only emails auto-deleted after the update are labelled (the reason was not kept before); the record is on this PC only; an email without a Message-ID cannot be labelled; a mail rule with a Delete action is not "auto delete" and is not labelled; a conversation opened in its own window has the per-email note but not the banner; Mac shows none of it yet.

## #96 RC1 + #97 PE1 — Every recipient, and every email with one address (shown and approved 13 Nov 2026: RC1 **B**, PE1)

Krishna (two screenshots): *"I am unable to see all the To, CC or BCC email ids"* and *"I am unable to search all emails for that particular email id, either received or sent"* → designs RC1 A (opens in place) / RC1 B (details card) and PE1 (address card + result list) → *"Go with RC1B … approved everything"*. He noted the search lines were already in the card (he had missed them) and still wanted the new design.
What the code did before: the To line was one row cut with "…" and Cc ran on in it; Bcc was never saved; the card counted only received emails and had no "sent to" line; results were grouped by conversation and still filtered by Unread and snooze.

| # | Behaviour | Where |
|---|---|---|
| 1 | Bcc kept: `messages.bcc_list` (added on every start when missing, no schema number change; NULL = not read yet), written at insert from the server's envelope; `MessageRow.Bcc` filled by `GetThread` / `GetMessage` (the Sent copy's Bcc also shows on the All Mail copy) and by the person list | `MailStore.People.cs` `EnsureBccColumn`, `MailStore.InsertMessages`, `AccountSync.ToRow` / `BccLine` |
| 2 | Bcc of emails listed earlier: at each full check, up to `BccPerRound` (1,000) ENVELOPE fetches — everything in Sent, elsewhere only what you sent; "" marks "read, none"; an email the server refuses to return (IMAP NO) stays unread and is asked again at the next start (`BccLines`, `_bccRefused`); a folder with nothing left is not looked at again that session | `AccountSync.BackfillBccAsync`, `MailStore.BccUnread` / `SetBcc` |
| 3 | Line under the sender: up to 3 whole names across To, Cc, Bcc, then "+N more", "cc N", "bcc N"; **Details** button always visible | `HtmlRenderer.RecipientLine` |
| 4 | Details card (RC1 B): From, To · n, Cc · n, Bcc · n (one per line, each an address-card target), Reply to when different, Date in full, Subject, Kept in (`RenderMessage.KeptIn`, Windows), Copy all N addresses (page copy + `rdcopy` to the host), Close | `HtmlRenderer.DetailsCard`, page script `rdToggle` / `rdCopy` / `rdNote`, `ReaderHover.CopyAddresses` |
| 5 | No browser tooltip over the address card on Windows (`addressTips: false`) | `HtmlRenderer.BuildConversation` |
| 6 | Address card (PE1): four number tiles (all · received · you sent · copied in), "Last email on …", lines E5 / E4 / **E12** first with their numbers, then two dividers; your own address keeps E1–E5 | `HoverMenus.ForAddress` / `Tiles` / `PersonKindOf`, `ReaderHover.Open` |
| 7 | One exact address, counted once per email across folders (Trash / Spam on request, Drafts never): From = it sent; You sent = from one of `MailEngine.MyAddresses` with it in To / Cc / Bcc; Copied in = someone else sent | `SearchQuery.ForPerson` / `PersonFilter`, `MailStore.GetPersonStats` / `ListPersonEmails`, `MailEngine.PersonStats` / `PersonEmails` |
| 8 | Result list: sits on the Inbox view; Back to (folder, search, selection), title + address, four filters with numbers, Each email / Conversations; rows "From … / To … +N / · cc … / · bcc …" with folder and Bcc marks and a direction badge; opens the conversation at that email (`ReaderPage.Focus`: kept while that conversation stays open, applied once per built page, so the page built again when the text arrives shows the email again and a page shown again stays where the reader left it); Back also returns to Calendar or Contacts when the list was opened from a conversation's own window | `MainViewModel.Person.cs` (`ShowPerson`, `PersonEmailItems`, `PersonQuery`), `PersonView` (all the words), `MainWindow.xaml`, `ThreadViewModel.Show(row, main, focus)` |
| 9 | Each email rows: no tick boxes or row buttons (`ThreadItem.CanTick`, `PersonRowsShown`); Conversations rows behave as any list (`ListQuery.AnySnooze`) | `MainViewModel`, `MainWindow.xaml` |
| 10 | Typing in the search box or picking a folder ends the list (it becomes an ordinary `with:` search, or that folder) | `OnSearchTextChanged`, `Navigate`, `OnCurrentChanged` |
| 11 | Search the server too: per account with older emails left, IMAP SEARCH (FROM / TO / CC / BCC) in the folders still listing (Gmail: All Mail, Sent, Inbox), below the new-mail line, up to `AddressSearchLimit` (3,000) per folder; runs on the sync connection at its next turn; a folder the server would not search is named under the list (`SearchProblem`) instead of "Nothing more on the server" | `AccountSync.FindAddressOnServerAsync` / `AddressSearchFolders`, `MailEngine.FindAddressOnServerAsync` / `OlderEmailsLeft` |

Tests: `common/tests/Magpie.Core.Tests/Release1900Tests.cs` (16) and the end-to-end `IntegrationTests.Bcc_is_kept_and_one_address_is_found_on_the_server` (Dovecot, cloud session). Not verified: anything on a real Windows PC or a Mac (cloud session, no screen) — the look of the card and list, the copy button, the scroll to the opened email, Gmail's answer to the address search.
Rendered from the real reading page in Chrome (cloud session): [Details card](designs/RC1-B-details-card.png) · [address card](designs/PE1-address-card.png) — light and dark, 760 px and 430 px wide, no script errors; the copy button, the Details toggle and the card's numbers worked there.
Left for later: Kept in and the person list on Mac; per-email actions (archive / delete one email of a conversation) in the Each email list.

### #98 CP1 A — Copy one address, one group, or all (shown and approved 14 Nov 2026: **A**)

Krishna: *"I can copy multiple email ids individually, and copy group of To, CC and BCC … when I copy all and paste in a notepad windows, email id must paste in next line one by one, with marking To, CC and BCC"* → designs A (copy buttons) / B (A plus tick boxes and "Copy picked") → *"Approved CP1A design"*.

| # | Behaviour | Where |
|---|---|---|
| 1 | Every address row of the Details card (From, To, Cc, Bcc, Reply to) ends in a copy button: only the address, never the name | `HtmlRenderer.DetailsCard` (`rd-c`) |
| 2 | To / Cc / Bcc with 2 or more addresses have **Copy To** / **Copy Cc** / **Copy Bcc** under the label: that group, one address per line, no heading (with one address the row button does the same) | `rd-g`, `AddressCopy.Group` |
| 3 | **Copy all N addresses** (from 2 addresses): `To` / `CC` / `BCC` headings, one address per line, an empty line between groups; a group without addresses and From / Reply to are left out; an address twice in one group is copied once | `rd-all`, `AddressCopy.All` |
| 4 | Each button carries its text (`data-t`, lines as `&#10;`) and its words (`data-s`); the page copies and tells the host (`rdcopy`); Windows puts the text on the clipboard itself with CR LF line ends so Notepad shows one address per line | page script `rdCopy(ev,id,b)`, `ReaderHover.CopyAddresses`, `AddressCopy.ForClipboard` |
| 5 | After a copy the button shows a tick (group button: "Copied") for 2 seconds and the card says "Copied anita@…" / "Copied 4 Cc addresses" / "Copied 13 addresses"; a refused clipboard says "Could not copy. Try again." | page script `rdSaid(id,t,ok)` |

Tests: 5 more in `Release1900Tests.cs` (21 in all). Rendered from the real reading page in Chrome (cloud session), every button pressed and the clipboard read back, light and dark, 760 px and 430 px: [copy buttons](designs/CP1-A-copy-buttons.png). Not verified: the paste into Windows Notepad itself and anything on a Mac.
Not built (option B, not chosen): tick boxes to pick a few addresses and copy only those.

### #99 CO1 + #100 HD1 A + #101 ID1 — Click outside, headers, and an ID for every email (shown and approved 14 Nov 2026)

Krishna: *"I want to close this pop up window, when clicked outside. Also where can I see email headers. What ID shall I use if I want you to refer an email"* → designs CO1, ID1 and HD1 A (own window) / B (inside the card) → *"approved with your recommendation"* (HD1 **A**).
What the code did before: the card closed only with its Details or Close button; Magpie had no place to see header lines; it kept the Message-ID and Gmail's thread ID but showed neither.

| # | Behaviour | Where |
|---|---|---|
| 1 | CO1: a click in the reading page outside the card closes it (not in the card, on a Details button, or in the address card); the click that closes it does not also fold the email; clicks and Esc inside the email text count too | page script `rdCloseAll(but)`, the capture `click` listener, `hook(f)` |
| 2 | CO1: Esc closes the address card first, the Details card on the next press, and puts the focus back on Details; opening Details on another email closes the first | page script `keydown`, `rdToggle` |
| 3 | CO1: a click elsewhere in the Magpie window closes it (the page tells the app `rdopen`); nothing listens for the window losing focus, so going to Notepad to paste keeps it open | `ReaderHover.PressedIn` / `CloseDetails`, `MainWindow` and `ThreadWindow` `PreviewMouseDown` |
| 4 | ID1: **Email ID** row = the Message-ID between angle brackets (left out when the email has none); **Conversation ID** row = Gmail's thread ID, only when the conversation key is Gmail's own (`gm:`); each with a copy button | `EmailReference.EmailId` / `ConversationId`, `HtmlRenderer.DetailsCard` (`rd-i`, `rd-id`) |
| 5 | ID1: **Copy email reference** = Subject, From, Date (this PC's time with the offset), Email ID, Gmail conversation ID, Kept in — one per line, a line without a value left out | `EmailReference.Text`, `rd-ref` |
| 6 | HD1 A: **Headers** button in the card (only on a page whose app can open the window: `headersButton`, Windows) posts `headers`; the window opens at once with "Getting the headers…" | `HtmlRenderer.BuildConversation(headersButton:)`, `ThreadViewModel.OpenHeaders`, `Views/HeadersWindow.cs` |
| 7 | HD1 A: the lines come from the email's message file on this PC when there is one, else from the server (headers only); an email gone from the server says so; a failed read offers Try again | `AccountSync.FetchHeadersAsync`, `MailEngine.HeadersAsync`, `HeaderView.Lines` |
| 8 | HD1 A: table (name · value, the value can be selected) or plain text ("Name: value"), find box over names and values (Ctrl+F), "3 of 15 header lines", **Copy all headers**, **Save as a text file…** ("Headers - subject.txt", UTF-8, Windows line ends) | `HeaderView.Filter` / `PlainText` / `CountLine` / `FileName` |
| 9 | HD1 A: "Checked by your mail server:" SPF / DKIM / DMARC in words, read only from the topmost Authentication-Results line (lines below it can be made up by the sender); "Passed through 3 servers in 7 seconds" from the Received lines | `HeaderView.Checks` / `HopsLine` / `TravelTime` |

Tests: 9 more in `Release1900Tests.cs` (30 in all), the end-to-end `IntegrationTests.The_header_lines_of_one_email_are_read_from_this_PC_or_the_server` (Dovecot, cloud session) and the Windows smoke stage `CheckHeadersWindow` (the real window, both themes, on the CI runner). Rendered from the real reading page in Chrome (cloud session), every behaviour of rows 1, 2, 4 and 5 exercised, light and dark, 760 px and 430 px: [Details card with the IDs](designs/ID1-CO1-details-card.png). Not verified: the Headers window by eye, row 3 (the click elsewhere in the window) and anything on a Mac.
Left for later: the Headers window on Mac.

## #89 SP1 — Start-up screen (shown 3 Nov 2026, approved 3 Nov 2026: B)

Krishna: *"I want a splash screen for Magpie email client. Pls show me the designs"* → three options (A Quiet mark, B Start-up steps, C Plume + What's new) → *"I like the B"*.
Open questions left unanswered, so the recommended picks apply: default **Every time**; start-up errors shown **on the screen** instead of the message box; **Windows only** in this PR.

| # | Behaviour | Where |
|---|---|---|
| 1 | Own STA thread + Dispatcher, started in `Program.Main` before the App object; built in code (no XAML, no app resources); Topmost, borderless, 560 px card + shadow; follows Light / Dark / Match Windows; centred on the main window's saved place | `windows/Magpie.App/Services/StartupSplash.cs` |
| 2 | Steps: checking the last update → opening your mail folder (`MailFolderStartup` + `MailEngine`) → loading settings, look and fonts (theme, typography, tray, `MainWindow` built) → starting N accounts (until the main window's first `ContentRendered`); times in ms; one `start-up …` line in magpie.log | `App.xaml.cs` `Next` / `OnFirstRender` → `Finish` |
| 3 | At least 0.8 s on screen (`SplashPlan.MinVisible`), 160 ms fade; after 10 s "This is taking longer than usual" + Open log folder; Esc closes it once finished | `SplashPlan`, `SplashWindow` |
| 4 | Failure: the running step turns red, message + Open log folder + Close (+ Go back to the previous version when `UpdateService.CanOfferRollback()`), replaces the message box; Alt+F4 = Close | `StartupSplash.TryReportFailure`, `UpdateService.OfferRollback(ex, confirmed)` |
| 5 | Hidden while a start-up dialog asks (mail folder missing / move, dispatcher-exception message box) | `Suspend()` |
| 6 | "After an update" = the in-app updater, the installer or a replaced portable EXE (`last-started-version.txt` in the settings folder, written once the window has drawn; no record + an existing settings.json counts as updated) · Never with `--tray` (accounts set up), never on a second launch; setting `Appearance.Splash` Always / AfterUpdate / Never + `SplashAccounts`, read early by `SplashPrefs` straight from settings.json | `common/src/Magpie.Core/Settings/StartupScreen.cs` |
| 7 | Settings → General row `RowSplash` (combo + toggle), search keywords "splash start-up startup screen logo loading launch opening steps accounts" | `SettingsWindow.xaml`, `SettingsViewModel.Index` |

Tests: `common/tests/Magpie.Core.Tests/Release1400Tests.cs` (30). Not verified: the look and timing on a real Windows PC (cloud session, no screen).

## Smoke test first (1.1.1 + 1.1.2 have not been tried on the laptop)

| Check | Expect |
|---|---|
| Update | Settings → Updates or the title-bar Update button (5.0.0; the green pill before) → Download → Restart now; About shows the version |
| Old folders | `1_Forever/Godrej Hill Retreat` (kdb3107@gmail.com) shows its 2022 email; status bar "Getting older emails · … · N left" until every folder is listed; All Mail lists everything |
| About Me | Settings → About → click kri.subsc@gmail.com → "Bug found" → compose opens pre-filled |
| Send now | Send a message → green **Send now** next to Undo (and Ctrl+Shift+Enter) |
| Settings search | Type "undo" / "dark" → results → click → page opens, row flashes |
| Sidebar | Drag the edge narrow → icon rail with badges; double-click resets; Ctrl+Shift+B hides |
| Hover card | Point at a folder ~0.6 s → card with unread/total/today/… |
| Row actions | Hover a row → buttons; click a sender's initials → tick → bulk bar → Delete → Undo within 8 s |

Fix anything broken here before 1.2.0 work (queue it as 1.1.3 if it needs a release).


## Build history — steps 1–32 (from the claude.ai design chat, checked against CHANGELOG.md on 29 Sep 2026)

The chat's task list showed some steps as "Not started" / "Stopped" that did ship; the status below is what the CHANGELOG says.

| Step | Task (as named in the chat) | Chat said | Actual | Where |
|---|---|---|---|---|
| 1 | Write S1-Settings-AllOff.dc.html | Not started | Not needed — AI toggles S1–S5 shipped | 1.0.0 |
| 2 | Writing toggle-settings artboards | Stopped | Not needed — same as step 1 | 1.0.0 |
| 3 | Set up toolchain and scaffold Magpie solution | Done | Done | 1.0.0 |
| 4 | Core: accounts, OAuth, IMAP/SMTP sync, SQLite + FTS5 store | Done | Done | 1.0.0 |
| 5 | AI layer with unified toggle settings (S1–S5) | Done | Done | 1.0.0 |
| 6 | WPF UI matching approved designs | Done | Done | 1.0.0 |
| 7 | Test, publish single-file EXE, deliver + project status doc | Done | Done | 1.0.0 |
| 8 | Magpie 1.0.1 — presets, collapsible sidebar, local drafts, undo per send | Stopped | Done | 1.0.1 |
| 9 | Magpie 1.1.0 — Build 2 features + auto-delete | Not started | Build 2 done; **auto-delete not built** → queue #13 / #14 | 1.1.0 |
| 10 | 1.0.1 · AI quick-setup presets (Off/A/B/C/Custom) | Not started | Done | 1.0.1 |
| 11 | 1.0.1 · Collapsible sidebar sections, remembered state | Not started | Done | 1.0.1 |
| 12 | 1.0.1 · Local draft autosave + offline-safe drafts | Not started | Done | 1.0.1 |
| 13 | 1.0.1 · Undo toast per send (stacked) | Not started | Done | 1.0.1 |
| 14 | 1.0.1 · Test, review, push to GitHub, verify CI | Not started | Done (1.0.1 is on `main`) | 1.0.1 |
| 15 | Automatic GitHub releases (CI) | Done | Done | 1.1.0 |
| 16 | Update inside Magpie (U1) | Done | Done | 1.1.0 |
| 17 | Colourful look + icon set (C1, C4) | Done | Done | 1.1.0 |
| 18 | Icon + name buttons and toolbar settings (C3) | Done | Done | 1.1.0 |
| 19 | Folder counts unread / total (C2) | Done | Done | 1.1.0 |
| 20 | Status bar (S1) | Done | Done | 1.1.0 |
| 21 | Loading state when switching emails (R1) | Done | Done | 1.1.0 |
| 22 | Test, review, build, deliver | Done | Done | 1.1.0 |
| 23 | Find why folders miss older mail | Done | Done | 1.1.1 |
| 24 | Sync full headers list, bodies on demand | Done | Done | 1.1.1 |
| 25 | Test, review, queue as 1.1.1 and update project doc | Done | Done | 1.1.1 |
| 26 | A1 About Me block in Settings → About | Done | Done | 1.1.2 |
| 27 | SN1 Send now next to Undo | Done | Done | 1.1.2 |
| 28 | SS1 Search in Settings | Done | Done | 1.1.2 |
| 29 | H1 Sidebar resize + icon rail | Done | Done | 1.1.2 |
| 30 | H2 Folder hover details + settings | Done | Done | 1.1.2 |
| 31 | H3 Row hover actions + multi-select bulk bar + settings | Done | Done | 1.1.2 |
| 32 | Tests, build, review, doc; wait for deploy word | — | Done (1.1.2 is on `main`); on-laptop smoke test still open → queue #5 | 1.1.2 |

Only open work out of steps 1–32: auto-delete (step 9 → #13, #14) and the 1.1.1 / 1.1.2 smoke test. Everything else from here on is the queue above.

---

## V1 — Version in the main window (#16, approved 29 Sep 2026)

- Title bar, right after "Magpie": the version in small muted text, e.g. **Magpie** `1.2.0` (same grey as the view name; pre-releases show their suffix, e.g. `1.2.0-beta`).
- Hover: "Magpie 1.2.0 · released 29 Sep 2026 · click for About". Click opens Settings → About.
- After an update the number changes on restart; the green update pill (U1) still says what's waiting.
- Window title (taskbar / Alt+Tab) stays "Magpie".

---

## B1 — Dark theme (#6)

- Settings → Toolbar & buttons (or a new "Appearance" page): **Match Windows / Light / Dark**. Default: Match Windows (read the `AppsUseLightTheme` registry value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`; react to `SystemEvents.UserPreferenceChanged`).
- Add `windows/Magpie.App/Themes/Dark.xaml` defining **every** key in `Light.xaml` (the XAML check enforces parity — `theme-parity`). Palette from the design: window `#111417`, title bar `#0B0D0F`, sidebar / list `#15191D`, reader `#181C20`, cards `#1E2328` with border `#2C3238`, dividers `#22272C`, text `#E8E6E1`, secondary `#9AA1A8`, tertiary `#7D858C`, selected row `#1B2A2E` with accent bar `#6CC3CF`, nav selected `#22282E`, accent (buttons) `#1F7F8C`, links `#6CC3CF` / hover `#9FE3EC`, AI purple `#6A5BC7`, tag reds/ambers slightly desaturated (`#E0645A`, `#E0A04A`).
- Set `Icons.Dark = true` so icons use their dark colour pair (already in `Icons.All`); `Brush.Update.*` (the UB1 button; `Brush.UpdatePill.*` before 5.0.0) and `Brush.Badge.Local.*` need dark values too.
- Reader (WebView2): mail bodies render dark too (`HtmlRenderer` gets a dark stylesheet: dark page, light text); a message with its own light background stays inside a rounded white "paper" card so it remains readable. Compose editor likewise.
- Switch at run time without restart: swap the merged dictionary, raise `Icons.Changed`, re-render the open message.

## B2 — Calendar (#7)

- New sidebar entry **Calendar** (under Folders) and a title-bar mode; the main body becomes: left rail (New event button, mini month with the visible week highlighted, CALENDARS list with a checkbox + colour per calendar — one per Google account, plus "Holidays in India"), main area with **Today ‹ ›**, the range title ("5 – 11 October 2026"), a Day / Week / Month / Agenda tab strip.
- Week view: 56 px time gutter (09:00…17:00 by default, scrollable 00–24), 7 day columns, today's column tinted `#FBFAF7`, events as rounded blocks in the calendar's colour (`#DFE9E9` fill / `#14606E` bar for the teal calendar; `#FCEBD2`/`#B45309` amber; `#EDE8F7`/`#4B3F86` purple). Unanswered invites drawn with a dashed border ("Invite · not answered").
- Sync: **Google Calendar API** (needs the API enabled in Krishna's Google Cloud project + scope `calendar.events`; re-sign-in). Two-way: create / edit / delete events; local cache in SQLite (new tables `calendars`, `events`) so the view works offline; poll every 5 min + on demand.
- New event dialog: title, date/time or all-day, calendar, attendees (from Contacts), location / Meet link, reminder, repeat (none / daily / weekly / monthly).
- Reminders: notification 10 min before (reuse the reminder/notification pipeline).

## B3 — Meeting invites in threads (#8)

- When a message carries a `text/calendar` part (METHOD:REQUEST), the reader shows an **invite card** above the body: date tile (month band / day number / weekday), title, time range with time zone, location / Meet link, organiser + attendees, a **free/busy line** ("You are free then · after 'Quarterly review' (11:00–13:00)") computed from the local calendar cache, and **Accept / Maybe / Decline** buttons (Accept teal, Decline red text).
- Replying sends the standard iCalendar reply (METHOD:REPLY with PARTSTAT) to the organiser, optionally with a note ("Add a note to my reply" checkbox), and adds the event to the calendar (Google when synced, else local).
- Works for Gmail, Outlook and IMAP accounts; "Open in Calendar" link.
- Updates / cancellations (METHOD:CANCEL, SEQUENCE bump) update or remove the local event and say so in the card.

## B4 — Contacts (#9)

- New sidebar entry **Contacts**. Left list (360 px): search box "Search name, email, company", tabs **All N / Frequent / Groups**, alphabetical sections, rows with coloured initials avatar + name + primary email. Right: header (big avatar, name, title · company; buttons New message / New event / Edit), cards DETAILS (Email, Work, Phone, Groups, Saved in) and NOTES, and a tabbed list Conversations N / Attachments N / Events N.
- Source: **Google People API** (scope `contacts`; needs the API enabled + re-sign-in); two-way (create / edit); local cache in SQLite (`contacts` table). Existing `contacts` learned from Sent mail stay as "Recent" entries.
- Compose: typing in To/Cc suggests contacts ranked by how often Krishna writes to them; unsaved people he mailed appear as "Recent". Replace the current simple suggest popup with this.

## B5 — Rules / filters (#10)

- Settings page **Rules** (nav order: General · Accounts · AI features · Rules · Signatures & replies · Appearance). Left: rule list with a toggle per rule, "New rule", reorder by drag (or ↑/↓); rules run **top to bottom on new mail, on this PC**. Right: editor.
- Editor: Rule name; "WHEN A MESSAGE ARRIVES IN [All accounts ▾] AND [all ▾ / any ▾] OF THESE MATCH" with condition rows `[field ▾] [operator ▾] [value] ✕` + "Add condition"; "THEN" action rows `[action ▾] [target]` + "Add action".
  - Conditions: From · To/Cc · Subject · Body · Has attachment · Category (People / Notifications / Newsletters) · Account. Operators: contains / is / starts with / ends with / doesn't contain.
  - Actions: Move to folder · Tag · Mark as read · Pin · Set aside · Snooze (preset) · Skip notification · Delete (to Trash).
- Footer: "Also apply to the N matching messages already in Inbox" checkbox, **Preview matches**, **Save rule**.
- Engine: run rules in `AccountSync` after new rows are inserted (before the New-mail notification, so "Skip notification" works); store rules in settings.json (`List<Rule>`); actions reuse the existing local-first operations (queued to the server).

## B6 — Signatures per account + quick replies (#11)

- Settings page **Signatures & replies**. Signatures: one tab chip per account; rich editor (B / I / U / Link / Image / Font / Colour) — an image (logo) is **embedded** in the message (cid), so it shows even when the recipient blocks remote pictures; checkboxes "Add to new messages", "Add to replies and forwards (above the quoted text)". Replaces the plain-text `Account.Signature` box under Accounts (migrate existing text).
- Quick replies: list of short texts (default "Thanks!", "Got it, will do.", "Sounds good to me."), Edit / Add. Under a thread they appear as teal outlined chips ("Quick reply · Thanks! · …"); **one click sends the reply straight from the thread**, with the normal Undo window. AI suggested replies (indigo chips) stay separate and only when that switch is on.

## B7 — Gatekeeper + Set aside (#12)

- **Gatekeeper** (off by default; Settings → General): mail from someone Krishna has never written to or received from **waits at the door** instead of landing in the Inbox. A banner at the top of the Inbox: "3 new senders want to reach you · Review". Review list: sender, first subject, count; **Allow** (they go straight in from then on; their waiting mail moves to the Inbox) / **Block** (their mail moves to Spam on the server and keeps doing so; nothing is ever deleted). Known senders = contacts + anyone in Sent + anyone allowed.
- **Set aside**: key **L** (for later) or the "Set aside" action on a conversation: it leaves the Inbox **without a date** (unlike Snooze) into one pile. Sidebar entry **Set aside · N** under Folders; the view shows cards (sender · time, subject, preview) with **Open / Done / Back to Inbox**, and "Clear all". Also in the thread toolbar (toolbar id `setaside`, icon exists in `Icons`), the list's right-click menu, hover row actions, and Rules. Implement as a flag/tag on the conversation (local + a server label/flag where the provider supports it).

## AD1–AD4 — Auto-delete and OTP delete (#13, #14)

Decisions already taken: delete = move to Trash · pinned mail is never auto-deleted · rules apply to future mail; existing mail opt-in (the "Emails already here" tick / `AutoDeleteIncludePast` for the not-yet-due ones) · runs while Magpie runs, overdue deletes happen at the next start · OTP delete is per sender only.

**Since 5.0.0 (design DX1, #51) AD1 and AD2 are superseded** — kept here for the history:

- **AD1 Delete drop-down → DX1 menu**: Delete now (Del) · Delete forever… (Shift+Del) · EMAILS FROM <sender>: "Delete all N already here…", "Keep only the last week, now and later…", "Delete after a set time… (rule only)", "OTP delete — 24 h after arrival" (acts at once) · EMAILS FROM ANYONE AT *@domain: the first two · Keep this one · Manage auto-delete rules. Every "…" item opens the one dialog pre-filled. Same list on the list's right-click menu ("Delete emails from…"), the address hover card (E10) and Settings → Rules → Auto-delete → New / Edit. (Before 5.0.0: the "From <sender> after…" day/month/year submenus, "Delete … older than ▸" and the "Include the N emails already in the Inbox" toggle.)
- **AD2 Rule dialog → DX1-B1 "Delete emails from…"**: FROM (address or `*@xyz.com`, live count "240 emails here from them"); KEEP THE LAST chips 1 day · 3 days · 1 week · 2 weeks · 1 month · 3 months · 6 months · 1 year · Nothing · OTP 24 h · More… (the AD2 grid); ☑ **Emails already here** — "delete the 212 older than 1 week now (oldest 12 Mar 2024). Keeps 28 from the last 1 week, pinned ones, Sent and Drafts."; ☑ **Emails that arrive later** — "delete each one 1 week after it arrives (an auto-delete rule…)"; ACCOUNTS; preview "Next email from X arriving today 14:30 would be deleted on … and carry the tag <tag>". Nothing greys FUTURE, OTP greys PAST. Button: "Delete 212 now" / "Create rule" / "Delete 212 now and keep deleting" (red when deleting). The rule exists at once; the past delete waits 8 s (toast Undo · Edit rule; Undo also removes a rule that run created). Existing-mail timers cover every folder the past delete covers (all but Trash, Spam, Sent, Drafts) — only the emails not yet past the time; those already past it go only with the PAST tick.
- **AD3 Tagged mail**: each matched email gets a delete-date tag on its row: "OTP · deletes in 23 h 54 m", "Deletes 4 Oct 2026", "Deletes tomorrow", "Deletes 20 Sep 2036". Tag colour by time left: **red** under 48 h (and every OTP), **amber** under 30 days, **grey** later; hover shows the rule. In the reader a bar: "Moves to Trash on 4 Oct 2026 at 11:20 (in 6 days). Rule: emails from X · 7 days after arrival. **Keep this one** · Change rule". Keep this one removes the timer from that email only; pinning also keeps it.
- **AD4 Manage**: Settings → Rules → tabs **Filters N / Auto-delete N**; table FROM · DELETE AFTER · ACCOUNTS · WAITING · NEXT DELETE with Edit / Pause / Remove per rule (Paused rules: no new tags, nothing deleted until Resume). Remove asks: keep the timers already on existing emails, or clear them all. Sidebar smart folder **Deleting soon · N** (next 7 days) with "Keep all".
- Engine: `auto_delete_rules` + per-message `delete_at` column (schema v5); a timer pass every minute moves due messages to Trash (queued server op) and refreshes counts; overdue ones on start.

---

## Later ideas (not approved, not scheduled)

| Idea | Notes |
|---|---|
| Auto-delete as a row hover button | Left out of H3 until #13 exists |
| Signed installer | Krishna chose to stay unsigned for now |

## EX1 · DL1 · DS1 — Backup, mail folder, downloads (#21–#23, shown 29 Sep 2026)

Screens: https://claude.ai/artifact/AYSaARGCjHk7ihh5Uao2kr (six artboards).

**EX1 Back up and restore every setting.** Settings → General → *Back up your settings*: **Save a backup…** asks for a
password (8+ characters, typed twice), then where to save `Magpie settings <date>.magpie-backup`. The file is
PBKDF2-SHA256 (600 000 rounds) → AES-256-GCM. In it: settings.json (every setting, all accounts, rules, signatures,
quick replies, templates, tags, Gatekeeper lists, look, layout, updates …), every secret (passwords, Google / Microsoft
sign-ins, AI key) and the mail folder. Not in it: emails. **Restore from a backup…** (also a link in Add account):
file → password → what it holds → *Replace my settings and restart*. The restore is staged (protected with DPAPI) and put
in place at the next start before anything loads; the old settings.json is kept as `settings.json.before-restore`.

**DL1 Where your mail is kept.** Settings → General: folder, size, free space, *Open folder*, *Move…*. Moving restarts
Magpie and copies `mail.db` (+ journal files) and `messages\` with a progress window, checks every file, then removes the
old copy. A folder that already has Magpie mail: *Use the mail that's there* / *Replace it*. A chosen folder that can't be
reached at start: *Try again* / *Choose another folder…* / Cancel (close) — never an empty mailbox in its place.
Settings, sign-ins, log and caches stay in the Windows profile (`mail-folder.txt` there names the mail folder).
Encryption: **A — approved 29 Sep 2026**: keep the mail folder on an encrypted drive (BitLocker / VeraCrypt); Magpie
just uses it and waits for the drive to be unlocked at start. Not chosen: B (Magpie's own password at every start),
C (Windows file encryption, Pro only, tied to the Windows account).

**DS1 Downloading.** Add account and each account in Settings → Accounts: *Download emails from the last* 30 days /
**90 days** / 6 months / 1 year / Everything, and *Attachments*: **Only when I open the email** / Download them too.
Emails inside the window download in the background (150 per check, inbox first, then Sent, then the other folders; not
Trash, Junk or Drafts). "Only when I open": just the text, HTML and any invite are fetched (the server's BODYSTRUCTURE lists
the attachments), and opening such an email fetches the whole email. Older emails stay listed and download when opened.

## Items #24–#29 (asked 29 Sep 2026)

Screens: https://claude.ai/artifact/AYSaARGCjHk7ihh5Uao2kr (rows "Your six new items" and "Signature fix, Apply …").

- **#24 Apply.** Settings bottom bar: Cancel · Apply · Save and close. Apply saves and keeps Settings open ("✓ Saved" for 2.5 s).
- **#25 AI2 Several AI connections.** Settings → AI → AI connections: rows (name, "In use" badge, provider · model, last test
  result) with a radio to pick the one in use, Edit, Delete; "+ Add an AI connection". The form below edits the chosen row
  (name, provider, endpoint, model, API key, Test connection). `AiSettings.Connections` + `ActiveId`; Provider / Endpoint /
  Model mirror the one in use, so everything that used one provider still works. Keys: `SecretVault.AiKeyFor(id)`; the first
  connection (made from older settings, id "main") keeps the old key name.
- **#26** "Appears after": 50, 100, … 1000 ms; other values round to the nearest 50.
- **#27 RB Row buttons — RB1 approved 29 Sep 2026.** RB1 floating bar on the right, centred on the row, 28 px buttons grouped
  Archive · Delete | Snooze · Read | ⋯; date and subject stay visible. RB2 buttons with words on the last line while hovered.
  RB3 a slim column always on the right (3 buttons + ⋯).
- **#28 B6 fix.** Settings → Signatures shows a preview; "Edit signature…" opens `SignatureEditorWindow` (a normal WebView2, like
  compose; plain-text box if WebView2 can't start). "Get my Gmail signature" (Google sign-in accounts) reads Gmail's sendAs
  settings (`GmailSignature`); needs the Gmail API on in the Google Cloud project, and says so if it's off.
- **#29** Settings → Notifications → "Send a test notification": a sample balloon (+ sound if on), from the page's switches.

## Items #30–#35 (asked 30 Sep 2026)

Screens: https://claude.ai/artifact/AYSaARGCjHk7ihh5Uao2kr (row "30 Sep: reader from this PC, Settings buttons, details").

- **#30 RL1 Reader loads from this PC.** Cause: the pictures inside an email were never kept with its text, so every opening
  read the whole email again (server, or the message file) and drew the page twice. Now `MessageBody.Images` (cid → data
  URI, ≤ 4 MB, `bodies.images`, schema v6) is filled when an email is downloaded — text-only accounts fetch the inline
  picture parts too (`SaveTextOnlyAsync`), never attachments; `MimeText.NeedsDownload` is true only for a picture not kept
  yet; `LoadAsync` re-saves a pre-2.2.0 body with its pictures from the message file (`refreshBody`). The reader renders
  once from the store; "Loading…" only when `HasUncachedBody`; a 24-entry page cache keyed by a fingerprint of the rows.
- **#31 AP1 Apply buttons.** `SettingsChanges.cs`: `Snapshot()` builds the settings as Apply would save them (pure twin of
  `SaveCore`, rules via `ProjectRules` on a copy) and compares with the baseline taken at load / after Apply; every property
  and observable list is watched (debounced 200 ms). `HasChanges` enables Apply (IsDefault) and Apply and Close.
- **#32 CL1 Collapsible.** `Expander.Group` for Sign-in apps (closed), each account card (header: dot, address, kind,
  "sign-in expired", Sign in again / Remove; open when it's the only account) and each template (header: its name; a new
  one starts open).
- **#33** `EditableAccount.NeedsSignIn` from `StatusOf(id).State == NeedsSignIn`, kept fresh from `StatusChanged`.
- **#34 AC1** `Account.Phone / JobTitle / Company` (Add account, account card "Your details"; in backups).
- **#35 SG1** `Composer.DefaultSignatureHtml`: "Thanks and Regards", <b>name</b>, job title · company, number. Put in on
  Add account and once by `Normalise` for accounts with no signature (`SignatureDefaultApplied`); never replaces one.

## #36 VB1 — Version rule (approved 30 Sep 2026)

Krishna: *"All software must show their respective version number in home window page. Version number must be changed
as soon as there is an update. x to be updated when there is a major change with UI/UX or when there is an added feature,
y when there is a feature modification and z when there is a bug or error fix."*

- Version in the main window: already there (design V1, title bar); it follows the built version.
- CHANGELOG: `## Next version (not released yet)` with lines under `### New` (x), `### Changed` (y), `### Fixed` (z).
  `release_prep.py apply` works the number out from the newest dated release + the biggest kind.
- CI: `needs-version` fails a PR that changes `src/`, `installer/`, `Directory.Build.props`, `global.json` or `Magpie.sln`
  while its version is already released; `check` fails a number that breaks the rule. Release notes show the kinds as
  **New** / **Changed** / **Fixed**.
- Releases up to 2.2.0 keep their numbers (renumbering would break auto-update). Evict needs the same rule from its own chat.

## Items #37–#41 (asked 30 Sep 2026)

- **#37** Settings footer: Close · Apply · Apply and Close (Close = discard, as Cancel did).
- **#38** `ThreadViewModel.Show` replaces the page body at once (script, no navigation) with the new conversation's subject and
  sender (`LoadingBody(downloading: false)`; "Loading…" only when it must be downloaded). After a conversation is shown,
  `WarmNeighboursAsync` prepares the next three and the one above (`MainViewModel` sets `Reader.Neighbours`): pages built
  into the page cache off the UI thread; emails not here are asked of the sync first (`WantBodies`).
- **#39** Causes and fixes: `MimeText.NeedsDownload` counted any inline part (calendar, signature file) and pictures over the
  4 MB cap, so those emails were read again on every opening — now only a picture the HTML shows (`cid:`), and never once
  `MessageBody.ImagesComplete` (schema v7, `bodies.images_done`) says every picture was looked at; bigger pictures come from
  the message file on this PC only. `MailStore.SaveBody` gives the body to the email's copies in other folders (same
  Message-ID; Gmail Inbox + All Mail), `ShareBodiesWithCopies` for older data; `HasUncachedBody` counts an email as here when
  any copy is. Opening an email not here (`AccountSync.FetchBodyAsync`): the message file, else whole when attachments come
  with emails or it is ≤ 512 KB, else text and pictures only. Text-only downloads keep an invite that came as an .ics file;
  an invite read from the message file is saved with the text.
- **#40** The window was 150 emails per full check (every 5 min), skipped emails ≥ 5 MB and fetched Gmail copies twice. Now
  `PrefetchWindowAsync` runs every round, back to back until the window is complete (`PrefetchPerRound` 200), emails
  ≤ 512 KB (all < 5 MB when attachments come too) are fetched 25 per request (`ImapFolder.GetStreamsAsync`), bigger ones get
  text and pictures; emails the server no longer has are not retried. `MailStore.WindowProgress` (each email once, Trash /
  Spam / Drafts left out) feeds the account card line (`AccountSync.DescribeWindow`) and the status "Downloading emails to
  this PC… N left". Integration test `Download_window_fills_in_batches_and_emails_open_from_this_pc` (Dovecot).
- **#41 RB4 approved** (30 Sep 2026) and built: in `MainWindow.xaml` the first line's date slot holds the date (`RowDate`
  style, hidden) and the buttons (`RowBar`: every chosen action, 26 px, plain coloured icons 16 px, 4 px gaps, ⋯ last,
  negative margins so the row doesn't grow); the full date is a tooltip (`ThreadItem.DateTip`). Replaces RB1's floating
  bar. Designs shown: RB4 (icons take the date's place on the top line), RB5 (centred bar, text fades), RB6 (a column
  kept free, 2 × 2), RB7 (icon + word in place of the preview): https://claude.ai/artifact/AYSaARGCjHk7ihh5Uao2kr

## #71 SY1 — Sign in once, every account comes along (shown 8 Oct 2026, approved 30 Oct 2026: A + SA1)

Krishna: *"Like in Spark desktop email client, when I log in with an account and parallelly all the accounts gets
attached, can we do it for Magpie?"*

Screens: https://claude.ai/artifact/B4af4P9CiwZ9SouwKEhQ8B (SY1·1 – SY1·5).

**Why it needs a design choice.** Spark keeps your account list and every sign-in on Spark's own servers, tied to the
first email you sign in with. Magpie has no server of its own, so the copy has to live somewhere Krishna already owns.

**The flow (SY1·1 – SY1·4).**

| Step | What happens |
|---|---|
| PC 1 — turn it on | Settings → Accounts → **Bring my accounts to other PCs** (off by default). Pick the *home account* (default: the first one), set a **sync password** (10+ characters, typed twice, strength line; Magpie can't recover it), choose what comes along: accounts + sign-ins (always) · settings — rules, signatures, quick replies, templates, tags, Gatekeeper lists, look (ticked) · AI keys (not ticked) · "Add accounts from my other PCs here by themselves" (ticked). Status line: "✓ Copy updated 10:42 · 17 accounts · 46 KB · used by HP-OMEN, NEW-PC"; *Update the copy now* · *Stop and delete the copy*. |
| The copy | One locked file in the EX1 format (PBKDF2-SHA256 600 000 rounds → AES-256-GCM, new format name `magpie-accounts-copy`), refreshed within a minute of any account or setting change. Emails never go into it. |
| New PC — sign in once | First start / Add account → sign in to the home account as usual → Magpie finds the copy → "Your other accounts are in this mailbox — Magpie on HP-OMEN left a locked copy (updated today 10:42): 17 accounts…" → sync password → list, all ticked (accounts already here greyed) → **Add 16 accounts**. *Not now — only this account* keeps it for later (Settings → Accounts). Wrong password: "That password doesn't open this copy", try again. |
| Added at once | One step adds every ticked account (one settings save); each starts its own sync, as today. **First downloads run 4 accounts at a time, Inbox first**, the rest start as one finishes, so the PC and the servers aren't swamped — mail is readable from the first ready account. Window + status bar: "Adding accounts · 9 of 16 ready"; per account ✓ Ready / Getting Inbox · n of N / Waiting / *Type password* (saved password no longer works) / *Sign in again* (Google or Microsoft refused the copied sign-in). One account's problem never stops the others. |
| Staying in step | Added / signed in again / password changed / a setting changed → copy updated; other PCs pick it up at their next mail check. Newest change wins per account and per settings block. **Removing an account never removes it elsewhere by itself** — the other PCs ask (*Remove it here too* / *Keep it*). Removing the home account asks to move the copy or delete it. A new sync password: other PCs ask for it once. |

**Choices (SY1·5) — approved 30 Oct 2026: A and SA1.** Krishna: *"Approved -> A"*, *"Approved -> SA1"*; Windows first, then the other platforms.

| Choice | Options | Recommended |
|---|---|---|
| Where the copy lives | **A** hidden folder "Magpie Sync" in the home account's mailbox (IMAP: Gmail, Microsoft 365, any IMAP; Gmail web shows a "Magpie Sync" label with one email) · **B** Google Drive hidden app folder (invisible; Gmail home account only; Drive API on + `drive.appdata` scope, home account signs in again once) · **C** list only, no sign-ins in the copy (no sync password, but every account still signs in on the new PC — not Spark-like) | **A** |
| Sign-in apps on a brand-new PC | **SA1** Google / Microsoft client IDs built into each release from GitHub secrets (Settings → Sign-in apps still overrides) — one sign-in, like Spark; but anyone installing this public build signs in through Krishna's Google project · **SA2** typed once on each new PC (as today), then everything else comes along | **SA1** |

**Doubts / lacunas to settle before building.**

| # | Point |
|---|---|
| 1 | Google consent screen in *Testing* ends sign-ins after 7 days → copied Gmail sign-ins older than that ask "Sign in again". Publishing the app (`docs/SIGN-IN-SETUP.md` step 7) fixes it. |
| 2 | Security: the home mailbox then holds every account's sign-in, locked with the sync password. Someone needs both the mailbox and the password; the lock can be attacked offline, so the password must be long (10+ characters enforced, strength line). |
| 3 | Work / school Microsoft accounts with device rules (Conditional Access) may refuse a sign-in copied from another PC → that account shows *Sign in again*; the others carry on. |
| 4 | Two PCs changing the same rule or signature within one mail check: the newer change wins; the older is lost (no merge inside one item). |
| 5 | Copy size: signatures with pictures are data URIs; the copy is capped at 10 MB (a bigger one is refused with a plain message). |

**Build notes (after approval).** Core: `src/Magpie.Core/Settings/AccountsCopy.cs` (collect / lock / unlock / merge, reuses
`SettingsBackup.Lock`/`Unlock` with format `magpie-accounts-copy`), `Mail/CopyFolder.cs` (create the hidden folder,
APPEND/replace the one email by header `X-Magpie-Accounts-Copy`, read the newest); `AccountSync` leaves that folder out
of the folder list, counts and search; `MailEngine.AddAccounts(IReadOnlyList<(Account, secrets)>)` — one save, then
staggered first syncs (`SemaphoreSlim(4)`); App: Settings → Accounts card, Add account "found" step, adding window +
status-bar segment, toasts. Settings: `AccountsCopySettings` (Normalise, Snapshot/SaveCore twins, search index row
"sync / other PCs / Spark"). Tests in the release's `Release<ver>Tests.cs` (lock/unlock round trip, merge rules, removal
never propagates, staggering) + one Dovecot integration test (write the copy on account 1, find and unlock it as a
"new PC", add every account). Kind: **New** → x (the release script works the number out).

## #83 LB1 — Gmail labels that fold (shown 30 Oct 2026, approved 30 Oct 2026: C with right-click)

Krishna: *"Approved -> C with Right Click"*. Doubts settled by the design as shown: a closed parent shows its labels' unread total; the group starts open.

Krishna: *"The labels in the Gmail are not collapsible in Magpie view."*

Screens: https://claude.ai/artifact/EuyJW9nfY534gTUYpijG48 (also `docs/designs/LB1-gmail-labels.html`).

**Likely cause (not verified on Krishna's mailbox).** A label made inside another ("Clients/Acme") can come with a parent
Gmail lists as a container only (`\Noselect`). `AccountSync.SyncFolderListAsync` skips `\Noselect` folders, so
`FolderTree.Order` finds no parent: the labels show flat at the top level, named by their last part, with no chevron.

| Option | What | Kind |
|---|---|---|
| **A** | Container parents come back as grey rows (no mail of their own, click = open/close); nested labels fold under them; a closed parent shows its labels' unread total | Fixed → z |
| **B** (recommended) | A + one **Labels** group under Gmail's own folders ("Folders" for other accounts), folded in one click, open/closed remembered per account, closed it shows "13 · 28 unread" | Changed → y |
| **C** | B + labels with no unread mail not opened for 30 days drop into a **More labels** row (right-click → Always show) | Changed → y |

All options: right-click the account or the group → Open all labels / Close all labels / Only show labels with unread
mail (per account); the "[Gmail]" container stays hidden (its folders stay on top); icon rail unchanged.

**Doubts.** (1) Cause read from the code, not from his sidebar; a screenshot would confirm. (2) A closed parent shows its
labels' unread total. Keep that? (3) B/C: group open or closed for newly added accounts?

**Build notes (after approval).** Core: keep `\Noselect` folders as `MailFolder` rows with a `Container` flag (never
synced, selected or counted on their own; schema: a column, or kept in memory from LIST); `FolderTree.Order` unchanged
apart from treating them as parents; Windows: `NavItem.IsContainer`, the group row in the account's folder list
(`AccountNode.LabelsOpen` in `SidebarState`), the context-menu items with Magpie's menu templates. Tests in the
release's `Release<ver>Tests.cs`.

