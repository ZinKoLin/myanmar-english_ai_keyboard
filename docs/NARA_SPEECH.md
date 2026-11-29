# Myanmar voice typing · Powered by Nara SAR

The keyboard microphone uses [YeeNyunn/nara-sar](https://huggingface.co/YeeNyunn/nara-sar),
revision `d3c838894d9be4f4e8195a7abccaf00ebeb407ef`, locally on Android.
This is Nara's fine-tune of Meta omniASR-CTC-300M, not a model trained by Brain Keyboard.

## Use

Tap the keyboard microphone. The setup screen requests Android microphone permission
and offers a one-time model download (about 450 MB; Wi-Fi recommended).
Hold the microphone to open setup and the license/credits screen again.
After download, voice typing works without a server or API key.
Speak in short phrases. Text is inserted into the active editor after each phrase;
the translation panel accepts dictated text too. Tap Stop to finish the last phrase.
Clear, changing editors, hiding the keyboard, and closing the service cancel dictation.
Password fields are excluded.

## Behavior and limitations

Nara SAR is a completed-audio CTC model, **not a streaming recognizer**. The Android
adapter collects mono 16 kHz PCM into chunks of up to four seconds, splitting after
silence where possible. Inference and microphone capture run independently, with
at most two queued chunks. If the device cannot keep up, it reports an error rather
than silently discarding chunks. Results appear after inference, not at every spoken
syllable. Accuracy and latency depend on the device, noise, pronunciation, and chunk
boundaries; no Burmese accuracy benchmark is claimed.

ONNX Runtime runs the original INT8 acoustic graph with two CPU threads.
Each chunk is normalized to zero mean/unit variance (epsilon 1e-5).
Top 10 logits are passed to the **unchanged upstream Python decoder** using
Chaquopy. The decoder retains beam 16, alpha .6, blank 0, the bilingual character
language model, and Burmese structural constraints. Only chunking/capture and the
Android adapter differ from the upstream runner. No greedy-decoder substitution.

## Storage and privacy

Microphone audio stays in bounded memory; no WAV, recording, transcript history,
or network audio upload is created. PCM arrays and pending queues are cleared;
ONNX sessions and microphone resources close at the end of a session. The upstream
decoder unloads its language-model caches, and Python GC runs after unload.
Text already inserted into another app is managed by that app.
The verified model files remain in app-private `no_backup/nara-sar/` so subsequent
sessions work offline. Download `.part` files are removed on failure/completion.
Downloads are pinned to the revision above and all three files require SHA-256
verification before use. Model files are not bundled into the APK.

## Attribution

The model and decoder are Apache-2.0. Original source files are copied unmodified
from the local VideoTools model installation into `app/src/main/python/`.
Full Nara/Meta NOTICE, Apache license, attribution and fairseq2 MIT notices ship
in `app/src/main/assets/nara-sar-licenses/`. ONNX Runtime and Chaquopy retain their
respective licenses. See the setup screen's License / Credits button.

## Verification

The instrumentation `speech` action verifies model hashes, the original decoder
with a controlled Burmese CTC sequence, and finite ONNX acoustic outputs for a
one-second 16 kHz input on the device. This is a functional smoke test, not an
accuracy or real-time benchmark. Live microphone quality requires speaking into
the physical phone.
