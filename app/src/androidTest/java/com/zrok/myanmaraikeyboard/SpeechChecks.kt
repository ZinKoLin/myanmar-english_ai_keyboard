package com.zrok.myanmaraikeyboard

import android.content.Context
import ai.onnxruntime.*
import com.chaquo.python.Python
import com.chaquo.python.android.AndroidPlatform
import com.zrok.myanmaraikeyboard.data.NaraModels
import org.json.JSONObject
import java.io.File
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.nio.FloatBuffer

object SpeechChecks {
    @JvmStatic fun run(context: Context): String {
        NaraModels.verify(context)
        if (!Python.isStarted()) Python.start(AndroidPlatform(context))
        val decoder = Python.getInstance().getModule("sar_decoder")
        val mapping = JSONObject(File(NaraModels.folder(context), "sar.json").readText()).getJSONObject("id2char")
        val ka = mapping.keys().asSequence().first { mapping.getString(it) == "က" }.toInt()
        val rows = ByteBuffer.allocate(3 * 10 * 8).order(ByteOrder.LITTLE_ENDIAN)
        for (winner in listOf(ka, ka, 0)) {
            rows.putInt(winner).putFloat(0f)
            repeat(9) { rows.putInt(if (it == 0 && winner != 0) 0 else ka).putFloat(-100f) }
        }
        try {
            val decoded = decoder.callAttr("decode_topk", NaraModels.folder(context).path,
                android.util.Base64.encodeToString(rows.array(), android.util.Base64.NO_WRAP), 3).toString()
            check(decoded == "က") { "Decoder output mismatch: $decoded" }
            val before = android.os.SystemClock.elapsedRealtime()
            val options = OrtSession.SessionOptions().apply { setIntraOpNumThreads(2); setInterOpNumThreads(1) }
            options.use { config ->
                OrtEnvironment.getEnvironment().createSession(File(NaraModels.folder(context), "onnx/acoustic.onnx").path, config).use { session ->
                    OnnxTensor.createTensor(OrtEnvironment.getEnvironment(), FloatBuffer.wrap(FloatArray(16000)), longArrayOf(1,16000)).use { input ->
                        session.run(mapOf("audio" to input)).use { result ->
                            val output = result[0] as OnnxTensor
                            check(output.info.shape.last() == 9865L)
                            val buffer = output.floatBuffer
                            while (buffer.hasRemaining()) check(buffer.get().isFinite())
                        }
                    }
                }
            }
            return "PASS: model SHA-256, original decoder Burmese က, ONNX 16kHz inference finite output; load+inference ${android.os.SystemClock.elapsedRealtime() - before} ms. Audio accuracy not measured."
        } finally { decoder.callAttr("unload"); Python.getInstance().getModule("gc").callAttr("collect") }
    }
}
