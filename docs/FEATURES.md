# What Magpie can do

One row per feature, in plain words. "Since" is the first version in `CHANGELOG.md` that had it. This table is built into the app (Info → What's implemented) and checked by CI (`common/scripts/features_check.py`): a PR with a `### New` line in its CHANGELOG section must add or change a row here.

| SrNo. | Area | What it does | Since | Windows | Mac |
|---|---|---|---|---|---|
| 1 | Accounts | Gmail (Google sign-in or app password), Outlook / Microsoft 365 (Microsoft sign-in) and any IMAP/SMTP mailbox, with server settings found by themselves; passwords and tokens kept encrypted | 1.0.0 | Yes | Yes |
| 2 | Sync | Gets new mail as it arrives where the server allows it, checks regularly, and keeps a copy on this computer so mail opens and searches offline | 1.0.0 | Yes | Yes |
| 3 | Unified inbox | All accounts in one list with a colour dot per account, plus each account's own folders | 1.0.0 | Yes | Yes |
| 4 | Smart inbox | People · Notifications · Newsletters tabs with unread counts; "always put this sender in People" | 1.0.0 | Yes | Not yet |
| 5 | Conversations | Emails grouped into conversations, quoted text folded, emails shown safely with internet pictures blocked until you allow them | 1.0.0 | Yes | Yes |
| 6 | Triage | Archive, delete, pin, mark read or unread and move to a folder, with the next conversation opening by itself | 1.0.0 | Yes | Yes |
| 7 | Snooze, reminders and tags | Snooze a conversation, "remind me if nobody replies by…", and coloured tags | 1.0.0 | Yes | Not yet |
| 8 | Compose | Rich editor, Cc / Bcc, attachments and pasted pictures, templates, Send later and Undo send | 1.0.0 | Yes | Yes |
| 9 | Search | Searches every email on this computer, with words like `from:`, `to:`, `subject:`, `has:attachment`, `is:unread`, `before:`, `after:` | 1.0.0 | Yes | Yes |
| 10 | Views | Inbox, Pinned, Snoozed, Follow up, Scheduled, Sent, Drafts, Archive, Spam, Trash and one view per tag | 1.0.0 | Yes | Not yet |
| 11 | Desktop | Notification-area icon, close to the notification area, start with Windows, new-mail notifications, one copy running, keyboard shortcuts | 1.0.0 | Yes | Not yet |
| 12 | AI features | Optional: summarise a conversation, write a draft from a prompt, rewrite a selection and suggest replies, with OpenAI, Anthropic, a local Ollama model or any compatible server; asks before sending anything | 1.0.0 | Yes | Not yet |
| 13 | Drafts on this computer | A message is saved on this computer a few seconds after each change and uploaded to Drafts when you are back online | 1.0.1 | Yes | Yes |
| 14 | Sidebar | Folders, accounts and tags fold open or closed, subfolders as a tree, width and state remembered | 1.0.1 | Yes | Not yet |
| 15 | Updates | Checks GitHub for a newer version, checks the download's SHA-256 and installs it; test versions only when you ask for them | 1.1.0 | Yes | Yes |
| 16 | Colourful look | A coloured icon for every folder and action, coloured sender initials, tags in their colours | 1.1.0 | Yes | Not yet |
| 17 | Toolbar | Icon and name on every button; show, hide and order them, choose the style | 1.1.0 | Yes | Not yet |
| 18 | Folder numbers | Unread / total conversations where mail arrives (3 / 10), a single count elsewhere, none for Sent | 1.1.0 | Yes | Not yet |
| 19 | Status bar | Online or offline, download progress, what just arrived, sending with Undo, and problems with their fix | 1.1.0 | Yes | Not yet |
| 20 | Dark theme | Light, Dark or the computer's own setting, for the whole app | 1.2.0 | Yes | Yes |
| 21 | Rules | Sort new mail as it arrives: move, tag, mark read, pin, set aside, snooze, skip the notification or delete | 1.2.0 | Yes | Not yet |
| 22 | Signatures and quick replies | A formatted signature per account, and one-click replies under a conversation | 1.2.0 | Yes | Not yet |
| 23 | Gatekeeper and Set aside | New senders wait at the door until you allow them; set a conversation aside without a date | 1.2.0 | Yes | Not yet |
| 24 | Auto-delete | Emails from a sender or domain go to Trash after the time you choose; one-time codes after 24 hours | 1.2.0 | Yes | Not yet |
| 25 | Meeting invites | An invite shows as a card with Accept, Maybe or Decline and a clash warning | 1.2.0 | Yes | Not yet |
| 26 | Settings backup | All your settings and sign-ins in one password-locked file, restored in one step after reinstalling | 2.1.0 | Yes | Not yet |
| 27 | Mail folder | Keep your mail in a folder or drive you choose, for example an encrypted drive | 2.1.0 | Yes | Not yet |
| 28 | Downloads per account | Choose how many days of email to keep on this computer and whether attachments come only when opened | 2.1.0 | Yes | Not yet |
| 29 | Calendar | Google Calendar as Day, Week, Month or Agenda, with event editing, Meet links, invitation answers and reminders | 3.0.0 | Yes | Not yet |
| 30 | Hover cards | Point at an address, the subject or an attachment in an email for a card of what you can do with it | 3.0.0 | Yes | Not yet |
| 31 | Tick boxes and Select | Tick boxes on every row, Select by filter, select every conversation in a folder; Empty Trash and Spam | 4.0.0 | Yes | Not yet |
| 32 | Deletion dates | See when an auto-deleted email will go: on hover, on its row and in the reading pane | 5.0.0 | Yes | Not yet |
| 33 | Delete three ways | Shift+Delete deletes for good; one dialog deletes the emails already here and those arriving later from a sender | 6.0.0 | Yes | Not yet |
| 34 | Commands and saved views | Ctrl+K finds any action, folder or view; Important and Other inbox; saved inbox views and searches | 7.0.0 | Yes | Not yet |
| 35 | Contacts | Google Contacts in Magpie: search, add and edit, with better recipient suggestions | 9.0.0 | Yes | Not yet |
| 36 | Fonts and text | Choose a font and size for each kind of text in the app | 10.0.0 | Yes | Not yet |
| 37 | AI reply drafts | Reply and Reply All can start with an AI draft in the tone, length and language you choose | 10.0.0 | Yes | Not yet |
| 38 | Version manager | Choose an exact stable or test version, see if it works with your mail, confirm the exact version, and roll back | 11.0.0 | Yes | Not yet |
| 39 | Gmail labels fold | Labels inside other labels sit under their parent; quiet labels move into More labels | 11.1.0 | Yes | Not yet |
| 40 | Accounts on a new computer | Sign in once on a new computer and every account (and, if you like, your settings) comes along | 12.0.0 | Yes | Not yet |
| 41 | AI writing | AI note when you forward, "What the reply says" with one-click answers, tone, formality, culture and etiquette | 13.0.0 | Yes | Not yet |
| 42 | Start-up screen | While Magpie opens: its version, the start-up steps with their times and your accounts; a failed start says why | 14.0.0 | Yes | Not yet |
| 43 | Compose window | Balanced, Focus and Studio ways to write: recipient chips, separate Cc / Bcc, a contacts picker, attachment cards with previews, several signatures per account, templates with variables, draft history, find and replace, tables, emoji, Send & Archive, priority and read receipts | 15.0.0 | Yes | Not yet |
| 44 | Cloud file links | Share a file through Google Drive or OneDrive, with a review of who gets View or Edit access before the link goes in | 16.0.0 | Yes | Not yet |
| 45 | Signed and encrypted mail | Sign or encrypt with S/MIME or OpenPGP, and open a protected message on its own to check its signature | 16.0.0 | Yes | Not yet |
| 46 | Delivery notifications | Ask the mail server for a delivered / failed report, separately from a read receipt | 16.0.0 | Yes | Not yet |
| 47 | Send as an alias | Up to 20 sender addresses your provider allows, per account, chosen while writing | 16.0.0 | Yes | Not yet |
| 48 | Translate a selection | Translate the selected text with your AI and see it before it replaces anything | 16.0.0 | Yes | Not yet |
| 49 | Existing cloud files | Browse your own Google Drive or OneDrive files while writing and share one with a review of who gets View or Edit access | 17.0.0 | Yes | Not yet |
| 50 | Info window | ⓘ next to the version (or F1): this build's details, what's implemented, what's new and what it is made of, with Copy build info and the full release notes | 18.0.0 | Yes | Yes |
| 51 | Writing emails and Replies go to | Settings → General → Writing emails sets how new messages start (spelling check, folded quotes, forgotten-attachment check, read receipt, pasted-picture size); each account can have a Replies go to address | 18.2.0 | Yes | Not yet |
| 52 | Every recipient of an email | A Details button under the sender lists every To, Cc and Bcc address with the full date, subject and folder; copy one address, one group, or all of them one per line under To, CC and BCC; the Email ID and Gmail Conversation ID with Copy email reference; a click outside or Esc closes it; Bcc is kept for the emails you sent | 19.0.0 | Yes | Yes |
| 53 | Emails with one address | The address card counts every email with an address and opens a list of them, one row per email: all, from, you sent or copied in, with Back, Trash and Spam on request, and a search on the server while older emails are still arriving | 19.0.0 | Yes | Not yet |
| 54 | Email headers | Headers in an email's Details card opens every header line as a table or plain text, with a find box, the mail server's SPF, DKIM and DMARC results, Copy all headers and Save as a text file | 19.0.0 | Yes | Not yet |
| 55 | Auto-deleted label in Trash | Trash labels each conversation that auto delete moved there with the date and time; a banner above the open email gives the full date and time, the rule, the arrival day and the folder it was in, with Restore and Edit rule; a filter shows All, Auto-deleted or Deleted by you or elsewhere | 20.0.0 | Yes | Not yet |
| 56 | An email in its own window | Double-click an email (or press Enter, right-click → Open in new window, or the New window button) to open it in a window of its own with the full toolbar, the subject card, the AI summary and every banner; Previous and Next step through the list, one window per email, and its size and place are remembered | 21.0.0 | Yes | Not yet |
| 57 | Update and Downgrade windows | Update lists only newer versions with the filters All, New Release and Beta Updates; Downgrade lists only older versions with All Older Version, Old Beta Version and Old Release Version; a beta and every downgrade ask first | 22.0.0 | Yes | Not yet |
| 58 | Send with Magpie | Right-click files or a folder in File Explorer (Show more options on Windows 11) or Finder (Quick Actions) to attach them to a new email as they are, or compressed to ZIP, 7-Zip, RAR, TAR.GZ or TAR.XZ first; the email opens at once while the archive is built, Compress with options… sets the name, level, password and parts, and the temporary archive is deleted once the email is sent | 23.0.0 | Yes | Yes |
| 59 | Email the same people again | People you email together are kept as groups (the last 20, and the ones you pin and name); one click on a group under New message ▾, Same people on an email you sent, Contacts → Groups, Ctrl+K or Email them again starts a new email to the same To, Cc and Bcc with the subject and text empty and your signature kept; Send asks before a changed group is saved | 24.0.0 | Yes | Yes |
| 60 | Save an email as a file | Save (toolbar, right-click, the bar of ticked emails, Ctrl+S) puts a copy of an email in your save folder as an email file (.eml), PDF, web page or text; Save as… and up to five places of your own are under ▾; files are named date – sender – subject, with optional sub-folders by month, account or sender, and an email can be dragged out of the list onto a folder. On the Mac: File → Save Email As… (⌘S), as an email file or text | 25.0.0 | Yes | Yes |
| 61 | New group, and groups of one person | New group… makes a recipient group from a blank start: a name, From and the people, typed or pasted; a group can be one person, and an email to one person can be saved as a group or written to again | 25.0.0 | Yes | Yes |
| 62 | Group icons | Save recipients as group…, New group…, Manage groups… and every group line have an icon; Settings picks the icon of saved groups (pin, bookmark or save arrow) | 25.0.0 | Yes | Not yet |
| 63 | Drag to reorder | Every ordered list in Settings (toolbar, compose toolbar, compose More menu, row buttons, rules, save places) is reordered by dragging a grip, with a line that shows where the row lands; Alt+↑ / Alt+↓ move the focused row; Settings chooses grip + arrows, the whole row, or grip + arrows + dragging in the preview | 25.0.0 | Yes | Not yet |
