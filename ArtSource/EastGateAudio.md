# 东堤应急广播与现场音

六段东堤广播采用本作原创中文台词。录制时使用 MyShell 的 MeloTTS 中文模型和 sherpa-onnx 做本地语音合成。游戏包内仅包含已经剪辑、混音的 Ogg 音轨，离线可以播放。[MeloTTS](https://github.com/myshell-ai/MeloTTS) · [中文模型与 MIT 许可](https://huggingface.co/myshell-ai/MeloTTS-Chinese) · [sherpa-onnx 中文模型出处](https://k2-fsa.github.io/sherpa/onnx/tts/pretrained_models/vits.html)

| 音轨 | 场内触发 |
| --- | --- |
| east-pa-intake | 样芯接入值守台。播报东闸失电。 |
| east-pa-feedback | 切换应急供电。回送信号沿街传播。 |
| east-pa-evacuate | 冲击抵达值守台后，广播要求撤离。 |
| east-pa-radiation | 西侧监测探头失联。破音落在词间，保留关键数字。 |
| east-pa-rollcall | 第二波潮返者出现，广播收到来自一九八七年的夜班回执。 |
| east-pa-gate | 守闸人开启东廊。 |

人声经过窄带均衡、削波、短时断续和对岸反射处理。奶娃的吸气、撞击和摔落声由噪声滤波、低音与短反射原创合成。尘浪及楼板撞地分别使用独立的声源并按场内位置混音。

街区另有八段原创拟音，由 `Tools/bake_brine_district_foley.py` 合成。照相馆的夹丝玻璃从框上裂开，碎片落地后，玩家踩进窗下才会触发短促的碎裂声。水文站断开接头后，漏水声从破口持续传来。东闸备件亭的卷帘、室内落物和泄洪廊开闸的绞盘各有独立音色。游戏根据听者与声源之间的墙和楼层调整音量与高频。

监测哨的回放机带有两段原创音频。按下放像键时能听到磁带穿过导柱，人在哨里时能听到主导轴转动，走出房间后声音衰减。声源由 `Tools/bake_monitor_transport.py` 生成。推开东廊逃生门时，横杆、门铰链和门闩依次响动。门合上后，里面有人敲了三下。开门后，堤脚的水声和风穿过铁丝的哨音逐渐浮出来。门和堤脚分别有自己的空间声源。这些声音由 `Tools/bake_brine_district_foley.py` 生成。
