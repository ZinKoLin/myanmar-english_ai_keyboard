package com.zrok.myanmaraikeyboard.data

import android.content.Context
import android.media.AudioFormat
import android.media.AudioRecord
import android.media.MediaRecorder
import ai.onnxruntime.*
import com.chaquo.python.Python
import com.chaquo.python.android.AndroidPlatform
import kotlinx.coroutines.*
import kotlinx.coroutines.channels.Channel
import java.io.File
import java.net.URL
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.nio.FloatBuffer
import java.security.MessageDigest
import kotlin.math.sqrt

/** Nara SAR acoustic inference with its original, unmodified final Python decoder.
 * Audio is held only in bounded RAM buffers, never written to disk or uploaded. */
object NaraModels {
    const val revision = "d3c838894d9be4f4e8195a7abccaf00ebeb407ef"
    val hashes = linkedMapOf(
        "onnx/acoustic.onnx" to "f16c6e4bc3274699004bef99af18bb4be08add6ec7d8b0a036fa48210cdab058",
        "language.lm" to "a3d35159009285b32973acbfea40ebc1dd03df71032b83119217f255d4ce3558",
        "sar.json" to "2ccd3f72f3db378ec2a2749d99ed8e28e532a356d8ed0ab634c2962f75852571"
    )
    fun folder(context: Context) = File(context.noBackupFilesDir, "nara-sar")
    fun ready(context: Context) = hashes.keys.all { File(folder(context), it).isFile } &&
        File(folder(context), "verified").isFile
    fun verify(context: Context) {
        val dir = folder(context)
        hashes.forEach { (name, expected) ->
            val digest = MessageDigest.getInstance("SHA-256")
            File(dir, name).inputStream().use { input ->
                val buffer = ByteArray(65536)
                while (true) { val n = input.read(buffer); if (n < 0) break; digest.update(buffer, 0, n) }
            }
            check(digest.digest().joinToString("") { "%02x".format(it) } == expected) { "Model checksum: $name" }
        }
        File(dir, "verified").writeText(revision)
    }
    fun download(context: Context, progress: (String) -> Unit) {
        val dir = folder(context).apply { mkdirs() }
        if (runCatching { verify(context) }.isSuccess) return
        File(dir, "verified").delete()
        hashes.keys.forEach { name ->
            val dest = File(dir, name).apply { parentFile!!.mkdirs() }
            val temp = File(dest.path + ".part")
            try {
                val connection = URL("https://huggingface.co/YeeNyunn/nara-sar/resolve/$revision/$name").openConnection()
                connection.connectTimeout = 20000; connection.readTimeout = 30000
                connection.getInputStream().use { input -> temp.outputStream().use { out ->
                    val buffer = ByteArray(65536); var total = 0L
                    while (true) {
                        val n = input.read(buffer); if (n < 0) break
                        out.write(buffer, 0, n); total += n
                        progress("$name: ${total / 1048576} MB")
                    }
                } }
                check(temp.renameTo(dest)) { "Model save failed" }
            } finally { temp.delete() }
        }
        verify(context)
    }
}

class NaraSpeech(private val context: Context) {
    @Volatile private var listening = false
    @Volatile private var recorder: AudioRecord? = null
    fun stop() { listening = false; runCatching { recorder?.stop() } }

    @android.annotation.SuppressLint("MissingPermission") // The IME checks permission before starting.
    suspend fun listen(onStatus: (String) -> Unit, onText: (String) -> Unit) = withContext(Dispatchers.IO) {
        check(NaraModels.ready(context)) { "Nara SAR model ကို အရင်ထည့်ပါ" }
        listening = true
        var session: OrtSession? = null
        var decoder: com.chaquo.python.PyObject? = null
        var capture: Job? = null
        val chunks = Channel<ShortArray>(2)
        val samples = ShortArray(64000) // bounded 4 seconds at 16 kHz
        try {
            withContext(Dispatchers.Main) { onStatus("Nara SAR ဖွင့်နေသည်…") }
            if (!Python.isStarted()) Python.start(AndroidPlatform(context.applicationContext))
            decoder = Python.getInstance().getModule("sar_decoder")
            val options = OrtSession.SessionOptions().apply { setIntraOpNumThreads(2); setInterOpNumThreads(1) }
            session = options.use { OrtEnvironment.getEnvironment().createSession(
                File(NaraModels.folder(context), "onnx/acoustic.onnx").path, it) }
            val minimum = AudioRecord.getMinBufferSize(16000, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT)
            check(minimum > 0) { "Microphone format unavailable" }
            val audio = AudioRecord(MediaRecorder.AudioSource.VOICE_RECOGNITION, 16000,
                AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT, maxOf(minimum * 2, 128000))
            recorder = audio
            check(audio.state == AudioRecord.STATE_INITIALIZED) { "Microphone unavailable" }
            if (!listening) return@withContext
            audio.startRecording()
            withContext(Dispatchers.Main) { onStatus("မြန်မာလို ပြောနိုင်ပါပြီ · Stop နှိပ်ရင် ရပ်မယ်") }
            capture = launch(Dispatchers.IO) {
              try {
               while (listening && currentCoroutineContext().isActive) {
                var count = 0; var quiet = 0
                while (listening && count < samples.size) {
                    val n = audio.read(samples, count, minOf(1600, samples.size - count))
                    if (n < 0) { if (!listening) break else error("Microphone read failed: $n") }
                    if (n == 0) continue
                    var energy = 0.0
                    for (i in count until count + n) energy += samples[i].toDouble() * samples[i]
                    quiet = if (sqrt(energy / n) < 180) quiet + n else 0
                    count += n
                    if (count >= 16000 && quiet >= 8000) break
                }
                if (count >= 4000) {
                    val block = samples.copyOf(count)
                    if (!chunks.trySend(block).isSuccess) {
                        block.fill(0)
                        error("ဖုန်းက စာပြောင်းတာ မမီပါ။ အသံအပိုင်းတိုတိုနဲ့ ပြန်ပြောပါ။")
                    }
                }
                samples.fill(0)
               }
               chunks.close()
              } catch (e: Throwable) { chunks.close(e) }
            }
            for (block in chunks) {
                currentCoroutineContext().ensureActive()
                val count = block.size
                val values = FloatArray(count)
                var mean = 0.0; var energy = 0.0
                for (i in 0 until count) { mean += block[i]; energy += block[i].toDouble() * block[i] }
                if (sqrt(energy / count) < 180) { block.fill(0); continue }
                mean /= count
                var variance = 0.0
                for (i in 0 until count) { val v = block[i] / 32768.0 - mean / 32768.0; variance += v * v }
                val scale = sqrt(variance / count + 1e-5)
                for (i in values.indices) values[i] = ((block[i] / 32768.0 - mean / 32768.0) / scale).toFloat()
                block.fill(0)
                withContext(Dispatchers.Main) { onStatus("အသံကို စာပြောင်းနေသည်…") }
                val packed: ByteArray
                var frames = 0
                try {
                    OnnxTensor.createTensor(OrtEnvironment.getEnvironment(), FloatBuffer.wrap(values), longArrayOf(1, count.toLong())).use { tensor ->
                        session.run(mapOf("audio" to tensor)).use { result ->
                            val output = result[0] as OnnxTensor
                            val shape = output.info.shape
                            check(shape.size == 3 && shape[2] == 9865L) { "Unexpected Nara SAR output" }
                            frames = shape[1].toInt()
                            val logits = output.floatBuffer
                            val bytes = ByteBuffer.allocate(frames * 10 * 8).order(ByteOrder.LITTLE_ENDIAN)
                            repeat(frames) {
                                val ids = IntArray(10) { -1 }; val scores = FloatArray(10) { Float.NEGATIVE_INFINITY }
                                repeat(9865) { id ->
                                    val score = logits.get()
                                    if (score > scores[9]) {
                                        var p = 9
                                        while (p > 0 && score > scores[p - 1]) { scores[p] = scores[p - 1]; ids[p] = ids[p - 1]; p-- }
                                        scores[p] = score; ids[p] = id
                                    }
                                }
                                repeat(10) { k -> bytes.putInt(ids[k]); bytes.putFloat(scores[k]) }
                            }
                            packed = bytes.array()
                        }
                    }
                } finally { values.fill(0f) }
                val text = try {
                    decoder.callAttr("decode_topk", NaraModels.folder(context).path,
                        android.util.Base64.encodeToString(packed, android.util.Base64.NO_WRAP), frames).toString().trim()
                } finally { packed.fill(0) }
                currentCoroutineContext().ensureActive()
                if (text.isNotBlank()) withContext(Dispatchers.Main) { onText(text) }
                if (listening) withContext(Dispatchers.Main) { onStatus("မြန်မာလို ဆက်ပြောနိုင်ပါပြီ") }
            }
        } finally {
            listening = false
            runCatching { recorder?.stop() }
            capture?.cancel()
            withContext(NonCancellable) { capture?.join() }
            samples.fill(0)
            while (true) { val pending = chunks.tryReceive().getOrNull() ?: break; pending.fill(0) }
            chunks.cancel()
            recorder?.release(); recorder = null
            session?.close()
            decoder?.callAttr("unload") // clears LM and text caches after every dictation
            if (Python.isStarted()) Python.getInstance().getModule("gc").callAttr("collect")
        }
    }
}
