# 共同開発を始める方へ

Phantom Walk は座位でのVR歩行における視聴覚刺激と主観的身体負荷感を検討するための試作です。対象機材は Meta Quest 3、Unity 2022.3.62f2、OpenXR。下肢運動、足底振動、外部機器は不要という設計です。研究成果や実機動作は未検証です。

1. Unity Hub で 2022.3.62f2（Android Build Support、SDK/NDK、OpenJDK を含む）をインストール。
2. `unity/` をプロジェクトとして追加。既存プロジェクトを使う場合は `Assets/PhantomWalk` を .meta ファイルごとコピーし、別シーンで利用してください。
3. コンパイル完了後、メニュー `Phantom Walk > Create or Open Lab Scene`。まず Play で動作確認。PC版の Enter、矢印キー、数字 1〜7、Esc を使う場合は Active Input Handling を Both に設定。
4. Android に切り替え、既存の動作確認済み OpenXR 設定を適用。Meta Quest Support、ARM64 / IL2CPP、Vulkan、Project Validation を確認して Build And Run。パッケージの暫定バージョンは OpenXR 1.9.1 / XR Management 4.4.0。
5. 安定した椅子に座り、START を1秒注視して開始。上を向き続けると中止。違和感があればすぐに停止すること。各評価の間はいったん選択肢から視線を外す。正式な被験者実験の前に倫理審査等を確認。

## 分担案
- VR側：アバター・姿勢校正・歩行アニメーション・描画と音声の同期・実機評価
- 音声側：周波数処理、Shepard tone の設計、音量・自然さの校正、実験条件と分析
- 共同：関連研究の精査、研究仮説、倫理・安全、デモとREADME

音声データは生成済みです。`audio_engine/generate.py` で再生成可能です。実機確認後、Unity が生成したシーン・ProjectSettings・Packages/packages-lock.json と .meta ファイルをGitにコミットしてください。Library、Temp、個人データ、APKは除外します。音声は独自の合成刺激であり、先行研究の刺激を再現したものではありません。
