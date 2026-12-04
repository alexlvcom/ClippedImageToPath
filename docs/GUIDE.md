# Clipped Image to Path — user guide

- [Install and first run](#install-and-first-run)
- [What it does](#what-it-does)
- [Typical workflow](#typical-workflow)
- [The tray menu](#the-tray-menu)
- [Settings](#settings)
- [Remote upload](#remote-upload)
- [Where your data lives](#where-your-data-lives)
- [Notes](#notes)
- [Troubleshooting](#troubleshooting)

## Install and first run

Download **[ClippedImageToPath-Setup.exe](https://github.com/alexlvcom/ClippedImageToPath/releases/latest/download/ClippedImageToPath-Setup.exe)**
from the [releases page](https://github.com/alexlvcom/ClippedImageToPath/releases/latest).
Run the installer. No .NET runtime install is needed. The default installation
folder is `%LOCALAPPDATA%\Programs\Clipped Image to Path` for your account.
This does not require administrator approval. You can choose an all-users install
in Program Files instead, which requires administrator approval.

The installer adds a Start menu shortcut; a desktop shortcut is optional. **Start with
Windows** is a switch in Settings → Saved images, and setup offers the same switch. It
uses the current-user Run key, not a Startup-folder shortcut, and upgrades keep your
choice. Start the app from the Start menu; it runs in the system tray.
Setup closes the running app automatically before upgrading and restarts the
installed copy afterward. If you used an older portable EXE,
stop that copy and remove old shortcuts. Your existing settings in
`%APPDATA%\ClippedImageToPath` stay available.

Uninstall through Windows Settings → Apps. The uninstaller exits the app automatically.
Uninstalling keeps your settings and
saved images.

### Windows SmartScreen

The exe is **unsigned** (there is no paid code-signing certificate for a free hobby
tool), so Windows may show **"Windows protected your PC."** This is *not* a virus
warning — it only means the file is new and has not built up download reputation
yet. Click **More info → Run anyway**.

Prefer to be sure? The source is right here — see [Development](DEVELOPMENT.md)
and build it yourself.

### Verifying the download

Each release lists the SHA-256 of the installer in `SHA256SUMS.txt`:

```powershell
Get-FileHash .\ClippedImageToPath-Setup.exe -Algorithm SHA256
```

Compare it against the hash on that version's
[release page](https://github.com/alexlvcom/ClippedImageToPath/releases/latest).

## Updates

The app checks for a newer stable GitHub release immediately on startup, then
once a day by default. In Settings → **Check for updates**, choose **Once an hour**,
**Once a day (default)**, **Once a week**, **Once a month**, or **Never**. Monthly
means the same date next month (or its last day). Never disables startup and
scheduled checks; manual checks remain available. Saving the setting applies the
new interval immediately, with the next scheduled check one interval after saving. An **Update** / **Later** dialog appears when a newer
installer is available. **Update** downloads the installer, checks its SHA-256,
and opens setup. Nothing installs without your approval. Setup closes the running
app and restarts the installed copy after the upgrade.

**Later** suppresses repeat prompts for that version until you restart the app.
The Settings button **Check for updates** checks immediately and can reopen a dismissed
update. The offer window doesn't block Settings, and a later check brings an open offer
forward. Background network failures stay quiet; a manual check shows errors.
After an upgrade, What’s New lists the main changes of every release since the version
you had, newest first; a fresh installation shows only the installed release.
Drafts, prereleases, and older releases that only contain a portable EXE are ignored.
Downloaded installers are kept under `%LOCALAPPDATA%\ClippedImageToPath\Updates`.

## What it does

- Watches clipboard updates in the background.
- Detects image content — screenshots, snips, browser images and so on.
- Saves the image as a PNG with a timestamped name:
  `clipboard_yyyy-MM-dd_HH-mm-ss_fff.png`.
- Keeps the image on the clipboard, so Teams, Gmail and other GUI apps still get a
  normal `Ctrl+V` paste.
- On `Shift+Insert`, temporarily supplies the quoted path text instead:
  - Windows mode: `"C:\...\clipboard_....png"`
  - WSL mode: `"/mnt/c/.../clipboard_....png"`
- Optionally uploads the PNG to a remote server after saving, over SFTP (SSH), FTP
  or FTPS (explicit or implicit TLS).
- Optionally reminds you with a Windows notification while remote upload is
  enabled, at a configurable interval (30 minutes by default).
- Leaves normal text clipboard entries unchanged.
- Includes loop prevention, debounce, retry logic and dedupe hashing.

## Typical workflow

1. Copy an image — Snipping Tool, a browser, any screenshot tool.
2. The app saves the PNG.
3. Use `Ctrl+V` to paste the real image into GUI apps, or `Shift+Insert` to paste
   the quoted path into a terminal.

## The tray menu

Double-click the tray icon to turn remote upload on or off without opening the menu.
Turning it on from the tray shows a notification naming the server uploads will go to.

| Item | Behaviour |
|---|---|
| **Enable remote upload** | Checkable; turns remote upload on or off. The menu stays open so you can see the checkbox change |
| **Active server** | Which server profile uploads use. Disabled while remote upload is off |
| **Settings…** | Opens Settings, including the About and Diagnostics tabs |
| **Exit** | |

The menu follows the app theme (light or dark).

## Settings

Settings has **Saved images**, **Clipboard**, **Remote upload**, **Updates**,
**Appearance**, **About**, and **Diagnostics** tabs, each fitting the window without
scrolling. Save and Cancel stay in the footer on every tab, with a count of unsaved
changes. Nothing changes until you click Save; an empty folder or an invalid reminder
interval is shown under its field, and if saving fails, Settings shows the error and
stays open. Cancel, Esc, or closing the window discards unsaved edits.
**Open folder** sits beside Browse in Saved images and opens the selected folder.

- **Updates** shows when the last check ran and checks on demand.
- **Appearance → Theme** offers System (default), Light, and Dark. System follows the
  Windows app mode and switches live; a new choice previews at once and Cancel restores
  the saved theme.
- **About** shows the version, build date, and the release notes for the running version.
- **Diagnostics** shows the executable, settings, and log paths with Open buttons, and
  **Copy details** copies them with the version for a bug report.

![Settings dialog](../ClippedImageToPath-Settings.png)

Hover over any option to see a short description of what it does.

| Setting | What it controls |
|---|---|
| **Output folder** | Where saved PNG files go |
| **Convert clipboard path to WSL format** | Pastes `/mnt/c/...` instead of `C:\...` |
| **Paste path with `Shift+Insert`** | Turns the path paste on or off |
| **Remote upload enabled** | Uploads each saved PNG to the active server |
| **Remote upload notifications** | Reminder toggle plus the interval in minutes (30 by default) |
| **Manage servers…** | Add, edit, remove and pick the active server profile. Changes apply when you click Save in that window; Cancel discards them |

## Remote upload

Each server profile stores its protocol (SFTP / FTP / FTPS explicit / FTPS
implicit), host, port, user, password, remote directory and passive mode. A
per-profile **test connection** button verifies both login and remote directory
access before you rely on it. The editor shows each problem under its field, and
passive mode is greyed out for SFTP, where it does not apply.

Switch the active server quickly from the tray menu's **Active server** submenu;
uploads always use the active profile.

Server passwords are **encrypted with Windows DPAPI (per-user scope)** — they can
only be decrypted by the same Windows user account on the same machine, and are
never stored as plain text. Configs from older versions that stored passwords as
plain base64 are upgraded automatically on first launch.

The reminder notifications exist because remote upload is easy to leave on by
accident; they nudge you to disable it once you no longer need it.

## Where your data lives

| Path | Contents |
|---|---|
| `%APPDATA%\ClippedImageToPath\settings.json` | All settings and server profiles |
| `<OutputFolder>\bridge.log` | Runtime log |

## Notes

- Works standalone; no clipboard manager is required.
- Clipboard managers such as Ditto are optional and can be used alongside it.
- If the output path has spaces, the quoted clipboard text prevents CLI parsing
  issues.
- In a clipboard manager you may see two entries for one screenshot: the original
  image clip from your screenshot tool, and the temporary path clip written for a
  terminal paste. To hide the second, add `ClippedImageToPath.exe` to the
  manager's ignore-app list.
- With path paste turned on, the path is never added to the clipboard on its own; a
  path entry appears in clipboard history only after you press `Shift+Insert`.
- Copying a screenshot that was already saved again, or picking it from clipboard
  history, reuses its existing file, so `Shift+Insert` pastes the original path.
- `Shift+Insert` always requests the saved path, so it also works in terminals
  hosted inside editors and other applications.

## Troubleshooting

| Symptom | What to check |
|---|---|
| Nothing happens | Confirm the app is running in the tray, then check `<OutputFolder>\bridge.log` |
| Clipboard seems busy | The app retries clipboard access automatically |
| Path format is unexpected | Check the WSL conversion toggle in **Settings** |
| Uploads fail | Use the per-profile **test connection** button; the log records the error |
