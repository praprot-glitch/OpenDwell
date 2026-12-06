# Changelog

## 1.0.8 — toolbar placement, dwell movement and release preparation

- Vertical corner/side presets, horizontal top/bottom center, and taskbar-aware bottom placement.
- Dwell-operated toolbar dragging with a saved final position.
- Dark/White appearance, mouse-operated exit confirmation and late application shutdown handling.
- Standard-user UIAccess source build and verification, with no forced administrator launch in that variant.
- Installer startup/launch choices and a free EULA preserving MIT rights.
- Current SignPath application status and guarded signing preparation; no publicly signed release is claimed.

## Unreleased — Microsoft Store preparation

- Separate standard-user Store build and experimental UIAccess package candidate; the administrator installer remains the desktop edition.
- Package-local settings and diagnostics, Windows-managed opt-in startup, and isolated UI-preview data.
- Shared single-instance protection; Store native system-cursor changes remain disabled pending packaged recovery validation.
- MSIX packaging, payload verification, listing/reviewer drafts and explicit remaining Store-identity, certification and runtime checks.

## 1.0.0 — first unsigned installer and signing preparation

- Initial source distribution prepared for public review and a SignPath Foundation application.
- Compact mouse-operated toolbar, click modes and locks, settings, remembered position, and Windows OSK shortcut.
- OSK progress uses one native cursor animation per countdown with cursor recovery.
- Source-controlled Windows builds, explicit product/version metadata, and optional UIAccess release manifest.
- Separate unsigned CI checks and manually requested signing workflow.
- Reject unknown/incomplete command-line options instead of allowing an extra live clicker instance.
- Short, locally generated click sound instead of the Windows alert sound; enabled for new preferences and switchable in Settings. Existing saved preferences are preserved.
- Offline Windows installer with Program Files installation, shortcuts, normal uninstall and retained preferences.

This preparation is not a signed release and has not been approved by SignPath Foundation.
