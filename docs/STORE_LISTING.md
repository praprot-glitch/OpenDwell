# Microsoft Store listing draft

For owner review after real package identity and installed-runtime validation. Proposed display names must be reserved in Partner Center. These are draft listing fields, not an already published Store entry.

**Proposed name:** Open Dwell

**Short description:** Free mouse-operated dwell clicking for Windows: hold the pointer still to select a click.

## Description

Open Dwell helps people who can move a pointer but find repeated physical mouse-button presses difficult. Hold the pointer still for the time you choose to trigger a mouse action. Its compact toolbar and settings can be operated with the pointer.

Choose left click, right click, double click or drag. Use a mode once or lock it until you choose Left. Adjust the dwell time in seconds, movement tolerance, circle colour and click sound. Move the toolbar through Settings and keep its position for the next launch.

Clicking starts OFF. Use the green ON and red OFF control whenever you need to pause. One click per dwell is the default, with an optional repeat setting. The toolbar also includes a shortcut to Windows On-Screen Keyboard.

Open Dwell is free and open source under the MIT licence. It has no account, subscription, built-in advertising or telemetry. Preferences are stored on your device.

Compatibility depends on the target app. The standard-user edition does not promise control of administrator/protected windows or every game. The progress overlay can be obscured by other windows; opening Windows On-Screen Keyboard is separate from permission to send input to its keys.

## Listing fields to verify

- Category proposal: Productivity; choose the appropriate available category in Partner Center.
- Supported device: Windows desktop; x64; Windows 10 build 19041 or newer is the candidate's declared minimum, not a completed OS test matrix.
- Privacy: https://github.com/praprot-glitch/OpenDwell/blob/main/PRIVACY.md . Publish the reviewed Store privacy update before using that URL for submission.
- Support: https://github.com/praprot-glitch/OpenDwell/issues . The owner supplies any required contact email privately in Partner Center.
- Source: https://github.com/praprot-glitch/OpenDwell .
- Age/content rating and markets: owner completes the actual questionnaire; no age rating or worldwide availability is claimed by this draft.
- Price proposal: Free; no in-app purchases.
- Screenshots: use real captures of the final installed Store variant, at the required desktop size, with personal content excluded. Preparation previews are not proof of installed-package compatibility.

## Reviewer notes

The app launches with clicking OFF. Close other dwell-clicking tools before testing. Enable Left and ON, then dwell on a harmless ordinary desktop test button. Move the pointer to rearm. Settings controls dwell time in seconds and the sound toggle. Select Right once to exercise one-use return to Left; select it twice to lock, and choose Left to unlock.

Use the capability justification matching the selected manifest. Describe experimental UIAccess separately and attach actual signed/installed results before claiming that it works.
