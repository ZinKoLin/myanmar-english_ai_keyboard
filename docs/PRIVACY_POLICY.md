# Brain Keyboard Privacy Policy

Effective date: November 27, 2026

Brain Keyboard is an Android keyboard provided by AnyWay Technology. For privacy
questions or data requests, contact **shootking94@gmail.com**.

## What the keyboard processes

To type and edit text, Brain Keyboard processes the text in the active input field,
keyboard drafts, and the words needed for suggestions. Text you insert into another
app is then handled by that app. Brain Keyboard does not operate a developer-run
server for collecting keyboard history, microphone recordings, or transcripts.
The release does not include advertising or developer analytics SDKs.

**Offline voice typing.** Voice typing uses the microphone only after you start it
and grant Android microphone permission. Nara SAR processes short audio chunks on
your device. Brain Keyboard does not upload microphone audio and does not create
saved audio recordings or a transcript-history database. Temporary audio buffers,
queued chunks, and decoder caches are released when dictation finishes or is
cancelled. Text inserted into an editor is retained according to that editor's
behavior. The voice model remains stored on your device for future offline use.

**Cloud translation.** When you request translation, the text submitted for
translation, target language, and relevant translation settings are sent over HTTPS
to your configured provider using your API key. Depending on your settings and
release configuration, providers can include Google Gemini or Microsoft Azure
Translator. OpenRouter settings may also be present; the current release disables
its translation fallback. Do not submit information you do not want the selected
provider to process. Providers apply their own retention and data-use terms; Brain
Keyboard does not promise that submitted text is deleted immediately by a provider.
Provider-operated services receive ordinary connection information, such as your
IP address, as part of network communication.

**English word suggestions.** When online English suggestions are enabled, the
current eligible English word fragment is sent over HTTPS to Datamuse to retrieve
suggestions. This is not an upload of the entire document or chat. You can disable
online suggestions in settings. Brain Keyboard excludes recognized password,
email-address, URL, and no-suggestions input fields from these suggestion requests.
Android's selected spell-checking service may also receive a word fragment for
spelling suggestions. Its processing depends on the service you selected.

**Model download.** Installing the Nara SAR model downloads model files from
Hugging Face over HTTPS. The download host receives normal network request
information. This download does not contain your microphone audio or typed text.

**Stickers.** If you import an image or sticker, a copy is saved in app-private
storage. When you explicitly insert a sticker, the receiving app is granted access
to that image for the insertion. Brain Keyboard does not upload your sticker
collection to a developer server.

## Local storage and controls

API keys and preferences are stored using Android encrypted preferences and
Android's key storage facilities. Voice models and imported stickers are stored
in app-private storage. Suggestions, draft/undo state, and translation results can
be held temporarily in memory to support editing and responsiveness.

The keyboard's Clear action cancels pending keyboard translation work and clears
the active draft, translation preview, and associated in-memory editing caches.
It is not a command to erase another app's database, an external provider's records,
your saved settings, or the reusable voice model. You can remove API keys in
settings, revoke microphone permission in Android settings, delete imported
stickers, or clear the app's storage/uninstall it to remove its local data.
Android app backup is disabled for this release. Ordinary runtime and model files
may remain while the app is installed; these are not saved audio recordings.

## Third-party services

Network features send data to the selected service to perform the requested
translation or suggestion. The developer does not sell keyboard text or microphone
audio and does not use them for advertising. Review the providers' current terms
before using their optional network features:

- Google: <https://policies.google.com/privacy>
- Gemini API terms: <https://ai.google.dev/gemini-api/terms>
- Microsoft: <https://privacy.microsoft.com/privacystatement>
- Datamuse: <https://www.datamuse.com/api/>
- Hugging Face: <https://huggingface.co/privacy>
- OpenRouter, if enabled in a future configuration: <https://openrouter.ai/privacy>
- The privacy policy of your selected Android spell-checking service.

Provider processing can take place outside your country. Brain Keyboard's local
Clear action cannot delete information already submitted to those services. For
provider-held records, use the provider's applicable account and privacy controls.

## Audience, security, and changes

Brain Keyboard is intended for adults aged 18 and over and is not directed to
children. No app account is required for basic keyboard or local voice typing;
optional cloud translation requires a provider API key.

We use app-private storage, encrypted preference storage, and HTTPS for the network
features described above. No software or storage system can guarantee absolute
security. Keep your device and API keys secure and review sensitive text before
submitting it for cloud translation.

This policy may be updated when features or data handling change. The effective
date above identifies the current version. Contact **shootking94@gmail.com** for
questions about this policy. Do not email passwords, API keys, or sensitive keyboard
content with a support request.
