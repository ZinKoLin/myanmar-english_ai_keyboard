package com.zrok.myanmaraikeyboard

import android.Manifest
import android.app.Activity
import android.app.AlertDialog
import android.content.pm.PackageManager
import android.os.Bundle
import android.widget.*
import com.zrok.myanmaraikeyboard.data.NaraModels
import kotlinx.coroutines.*

class SpeechSetupActivity : Activity() {
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.Main)
    private lateinit var status: TextView
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val density = resources.displayMetrics.density
        fun dp(value: Int) = (value * density).toInt()
        val pageColor = android.graphics.Color.rgb(20, 25, 34)
        val ink = android.graphics.Color.rgb(232, 234, 238)
        val mint = android.graphics.Color.rgb(117, 240, 194)
        window.statusBarColor = pageColor
        window.navigationBarColor = pageColor
        val layout = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL; setPadding(32, 48, 32, 32) }
        layout.addView(TextView(this).apply { text = "မြန်မာအသံ → စာ\nPowered by Nara SAR"; textSize = 22f })
        layout.addView(TextView(this).apply {
            text = "Model ကို တစ်ကြိမ် 450 MB ခန့် download လုပ်ရပါမယ်။ ထို့နောက် ဖုန်းပေါ်မှာ offline စာပြောင်းပေးပါတယ်။ အသံနဲ့စာကို server ဆီ မပို့ပါ။ ယာယီအသံဖိုင် မသိမ်းပါ။\nအသံအပိုင်းတိုတို ပြောပြီး စာပေါ်သည်အထိ ခဏစောင့်ပါ။ ဒီ model က streaming မဟုတ်လို့ စာပေါ်ဖို့ စက္ကန့်အနည်းငယ် ကြာနိုင်ပါတယ်။"
        })
        status = TextView(this).apply { text = if (NaraModels.ready(this@SpeechSetupActivity)) "Model အဆင်သင့်" else "Model မထည့်ရသေးပါ" }
        layout.addView(status)
        layout.addView(Button(this).apply {
            text = "Microphone ခွင့်ပြုမယ်"
            setOnClickListener { requestPermissions(arrayOf(Manifest.permission.RECORD_AUDIO), 71) }
        })
        layout.addView(Button(this).apply {
            text = "Nara SAR model ထည့်မယ် (450 MB)"
            setOnClickListener {
                isEnabled = false
                scope.launch {
                    try {
                        withContext(Dispatchers.IO) { NaraModels.download(this@SpeechSetupActivity) { message ->
                            runOnUiThread { status.text = message }
                        } }
                        status.text = "Model အဆင်သင့် · Keyboard မိုက်ခလုတ်ကို နှိပ်ပါ"
                    } catch (e: Exception) { status.text = "Model ထည့်မရပါ။ ${e.message}" }
                    finally { isEnabled = true }
                }
            }
        })
        layout.addView(Button(this).apply { text = "Model စစ်မယ်"; setOnClickListener {
            scope.launch {
                try { withContext(Dispatchers.IO) { NaraModels.verify(this@SpeechSetupActivity) }; status.text = "Model အဆင်သင့်" }
                catch (e: Exception) { status.text = "Model မပြည့်စုံပါ။ ပြန်ထည့်ပါ။" }
            }
        } })
        layout.addView(Button(this).apply { text = "License / Credits"; setOnClickListener {
            val notices = listOf("LICENSE", "NOTICE", "ATTRIBUTION.md").joinToString("\n\n") { name ->
                assets.open("nara-sar-licenses/$name").bufferedReader().use { it.readText() }
            }
            AlertDialog.Builder(this@SpeechSetupActivity).setTitle("Nara SAR / Meta omniASR")
                .setMessage(notices).setPositiveButton("Close", null).show()
        } })
        layout.addView(Button(this).apply { text = "Keyboard ပြန်သွားမယ်"; setOnClickListener { finish() } })
        layout.setPadding(dp(22), dp(28), dp(22), dp(28))
        for (index in 0 until layout.childCount) {
            val child = layout.getChildAt(index)
            if (child is TextView) {
                child.setTextColor(ink)
                child.setLineSpacing(dp(4).toFloat(), 1f)
                child.setPadding(0, dp(8), 0, dp(12))
                if (child !is Button) child.textSize = if (index == 0) 25f else 15f
            }
            if (child is Button) {
                child.isAllCaps = false
                child.textSize = 15f
                child.minHeight = dp(54)
                child.setPadding(dp(16), dp(10), dp(16), dp(10))
                child.backgroundTintList = android.content.res.ColorStateList.valueOf(android.graphics.Color.rgb(43, 52, 67))
                child.layoutParams = LinearLayout.LayoutParams(-1, -2).apply { topMargin = dp(8) }
                if (child.text.toString().contains("Microphone") || child.text.toString().contains("ပြန်သွား")) {
                    child.backgroundTintList = android.content.res.ColorStateList.valueOf(mint)
                    child.setTextColor(pageColor)
                }
                if (child.text.toString().contains("450 MB") && NaraModels.ready(this)) child.visibility = android.view.View.GONE
            }
        }
        status.setTextColor(mint)
        status.background = android.graphics.drawable.GradientDrawable().apply {
            setColor(android.graphics.Color.rgb(31, 44, 48)); cornerRadius = dp(14).toFloat()
        }
        status.setPadding(dp(14), dp(16), dp(14), dp(16))
        setContentView(ScrollView(this).apply { setBackgroundColor(pageColor); isFillViewport = true; addView(layout) })
        if (!NaraModels.ready(this)) scope.launch {
            val verified = withContext(Dispatchers.IO) { runCatching { NaraModels.verify(this@SpeechSetupActivity) }.isSuccess }
            if (verified) status.text = "Model အဆင်သင့် · Download ပြန်လုပ်စရာမလိုပါ"
        }
    }
    override fun onDestroy() { scope.cancel(); super.onDestroy() }
}
