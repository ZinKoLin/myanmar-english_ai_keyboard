# Brain Keyboard — Production submission draft

Status: Production release and 12 changes submitted for review on 2026-11-27.
Console shows "Changes in review"; quick checks are still running and the changes
will proceed to Google review once those checks succeed. Not publicly live yet.
Managed publishing is off: approved changes are set to publish automatically.

Console app: `4974701132228017548` (developer `4953198869609779431`).
Production draft release: `1`, track `4697985490979917514`.
Privacy policy: <https://gist.github.com/ZinKoLin/22e4f4dd39f5a49a13499ec3031cb33a>.
Public support email: `shootking94@gmail.com`.
Countries/regions: all 178 available, including Rest of World.
Financial, health, ads, government, category/contact and non-trader declarations saved.
Description, 512 px icon and 1024 × 500 feature graphic saved in listing draft.
Reviewer access instructions and 18+ age targeting are saved. The owner entered
the review credential manually; its validity has not been tested.
Content rating was corrected for bundled dictionary/emoji content and saved:
North America Mature 17+ (Strong Language), Brazil 14+, Germany/rest of world 12+,
Europe Parental guidance. Alcohol is a rare reference (beer/wine emoji), not use,
promotion or sale. App audience remains 18+.
Data safety was corrected and saved on 2026-11-27: optional collection of User IDs
(configured provider credentials) and other user-generated content; optional
sharing of other user-generated content for app functionality; encrypted transit.
Provider processing is not declared ephemeral. No app account creation or login.
Store listing was saved successfully and showed "Ready to send for review".
Model integrity, native inference and decoder checks passed after the ONNX update
(2094 ms test run). Owner confirmed actual microphone typing produces Myanmar text.
After the owner enabled/selected Brain Keyboard, the real-device layout probe passed:
Myanmar/English, Shift, Space, Enter, number/emoji hold, Delete and held Delete.
Fresh 1080x1920 English/Myanmar screenshots were captured, inspected and uploaded
to the store listing. Sources: branding/play-store-{english,myanmar}.png.
Temporary display size was reset to physical defaults.
The owner explicitly approved AI labels for the logo and banner. Labels were
applied only to brain-keyboard-icon-512.png and brain-keyboard-play-feature.png;
actual phone screenshots were left unlabeled. The prior automatic approval block
was resolved with that specific owner confirmation.
Release review showed no blocking errors, only missing deobfuscation/native symbol
warnings. Saved Production release 1.0.1 (code 4), then confirmed "Send changes for
review" for all 12 changes. Publishing overview is the authoritative status page:
https://play.google.com/console/u/0/developers/4953198869609779431/app/4974701132228017548/publishing

## Proposed release

- App: Brain Keyboard
- Package: `com.zrok.myanmaraikeyboard`
- Version: 1.0.1 / code 4 (uploaded and accepted into the draft)
- Target: Android 16 / API 36; minimum Android 8 / API 26
- Track requested by owner: Production
- Use the owner's existing `key` signing alias. Confirm the upload certificate matches
  the Console app before uploading; never replace an existing app signing identity.

## Listing text — review before submitting

Short description:

Myanmar and English keyboard with offline voice typing and translation tools.

Full description:

Brain Keyboard lets you type Myanmar and English, dictate short phrases offline,
and translate text using your configured translation provider.

Features include Myanmar/English layouts, globe language switching, English word
suggestions, emoji, imported stickers, adjustable key sounds and vibration, and
Go/Search actions in supported text fields.

Voice typing is powered by Nara SAR, derived from Meta omniASR-CTC-300M. It requires
a one-time model download of approximately 450 MB. Audio is processed locally in
short chunks. Results may take several seconds and should be checked for errors.
It is not a word-by-word streaming recognizer. Temporary audio is not saved to files;
dictation buffers and decoder caches are released when the session ends.

Cloud translation requires your own configured API key and an Internet connection.
Text submitted for translation is sent to the configured provider. Optional online
English suggestions send the current word fragment to Datamuse. These network
features have different privacy behavior from offline voice typing.

Microphone permission is used only for voice typing. Enable Brain Keyboard in
Android's keyboard settings and select it as the active keyboard to start.

Release notes:

- Offline Myanmar/English voice typing, powered by Nara SAR.
- Refreshed microphone and setup interface.
- Go and Search actions for browser and search fields.
- Translation settings improvements.

## Required owner/Console information

- Existing developer account and app entry, and available Production access.
- Public support email and a public privacy-policy URL.
- Store screenshots without private chats or unrelated personal information.
- Feature graphic (1024 × 500), existing 512 × 512 app icon.
- Countries, pricing, audience/age choices and content rating answers.
- Account-specific verification/testing gates shown by Console.
- Review app-content and Data safety forms against actual enabled network features;
  do not claim that all typed text always stays on-device.

## Release gates

- API 36 release build, unit tests and lint.
- Native ELF PT_LOAD alignment >= 16 KB for every packaged ABI, plus APK alignment.
- Signed release AAB verification; package/version/certificate checks.
- Re-test Nara inference after the ONNX Runtime upgrade and actual microphone typing.
- Verify permission disclosures and release UI on a phone.
- Owner reviews final listing/declarations and release summary before publication.

The initial origin-review block was resolved after the owner supplied the exact
official developer Console URL. A public-Gist publishing block and government
declaration block were resolved only after explicit owner confirmation.

Validation: 30 release tests passed; release lint completed without errors
(79 warnings, 5 hints on the first API-36 build); all 22 native libraries in the
packaged ABIs have ELF load alignment >=16 KB. Signed APK/AAB verification passed.
ONNX Runtime changed from 1.20.0 to 1.23.2 to fix JNI alignment. Re-run real-device
Nara inference and microphone checks before submitting the production release.
