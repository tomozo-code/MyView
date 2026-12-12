# <img width="100" height="100" alt="logo" src="https://github.com/user-attachments/assets/eec91054-802b-4b20-a2f1-26fa29d78b80" />ともさんの画像一覧帖（MyView）
「ともさんの画像一覧帖」はC#で作成した画像ファイル表示ツール(サムネイルビューワ)です。

フォルダ内の画像ファイルを一覧表示することを目的としています。

---

## ✨ 概要
表示可能な画像形式は、jpg、jpeg、png、bmp、gif、tif、tiff、ico、wmf、emf です。

フォルダ内の画像をサムネイル表示します。

サムネイル画像をダブルクリックすると、画像単体が表示されます。

---

## 🖥 動作環境
- 日本語 Windows11（64bit）

---

## 💻 開発環境
- 言語：C#
- IDE：Visual Studio
- フレームワーク：.NET

---

## 🎯 主な機能
- 📖 画像ファイルのサムネイル表示(表示形式:jpg、jpeg、png、bmp、gif、tif、tiff、ico、wmf、emf)
- 🎴 サムネイルを選択し、数字キーに割り当てられた各種コマンド(クリップボードへのコピー)の実行
- 🔖 フォルダーをブックマーク登録し、素早くアクセス
- 🖼 画像ファイルの単体表示(画像ビュー)
- 🎞️ 画像ビューは、名前を付けて保存、コピー、貼り付け、拡大縮小、前画像、次画像、90°回転、上下左右反転、画像補正 が可能
- 🖨️ 画像印刷及びフォルダ内の画像を一覧印刷

---

## 🖼 スクリーンショット
### 📖 サムネイル表示
<img width="986" height="693" alt="image001" src="https://github.com/user-attachments/assets/025f3f7f-0cb8-484e-b56e-273f8c064c27" />

---

### 🖼 画像ビュー
<img width="786" height="623" alt="image002" src="https://github.com/user-attachments/assets/e3e4ea0e-95d2-46c3-9bce-220a6cba3039" />

---

### 🖨️ 画像印刷
<img width="986" height="693" alt="image003" src="https://github.com/user-attachments/assets/080a6dfa-dbf6-4aa4-814f-ec627879297c" />

---

### 🖨️ 一覧印刷
<img width="986" height="693" alt="image004" src="https://github.com/user-attachments/assets/4e0defa2-cf03-4cab-8d3f-a6414fe38865" />

---

## 🚀 使い方
1. アプリ（MyView.exe）を起動
2. サムネイル表示したフォルダを選択
3. サムネイル画像を選択し、キーボード上段の数字キー及びテンキーに割り当てられた各種コマンドを実行
4. サムネイル画像をダブルクリックすると、画像ファイルの単体表示(画像ビュー)
5. 画像印刷及び一覧印刷

---

## 📦 ビルド方法
1. リポジトリをクローン
2. Visual Studioで 'MyView.slnx' 開く
3. ビルド（Ctrl + shift + B）
4. 実行

---

## 📌 ソフトウェアの使用
- 本ソフトウェアはフリーウェアです。
- どなたでも無料で使用できます。
- 商用・非商用を問わず無料で使用できます。

---

## 🔄 転載・再配布
- 転載および配布は自由です。

---

## 💡 サポート
- 本ソフトウェアは無保証で提供されます。
- 不具合の修正や機能追加などの対応について作者は義務を負いません。

---

## ⚠️ 注意事項
- 本ソフトウェアは、終了時に開いていたフォルダパス、印刷設定、フォルダ履歴、サムネイル表示サイズを以下のフォルダに保存します。

   C:\Users\ユーザー名\AppData\Local\MyView\

   ファイル名は LastFolder.txt、 PrintSettings.txt、 PrintSettings2.txt、RecentFolder.txt、ThumbnailSize.txt、Bookmark.json です。

- AppDataフォルダは、標準の設定では隠し属性を付与して非表示となっています。

- アンインストールする場合は、MyViewフォルダを削除して下さい。

---

## ⚠️ セキュリティソフトの警告
- 本ソフトウェアはユーザーのデータを保存するため一部のセキュリティソフト（Norton、Microsoft Defender など）の
ランサムウェア保護機能により「ファイルを保護しました」などの警告が表示される場合があります。
その場合は 本ソフトウェア(MyView.exe) を「許可されたアプリ」に追加してください。
- 本ソフトウェアはインターネット通信や外部送信は行いません。

---

## ©️ 著作権
- 本ソフトウェアの著作権は作者に帰属します。

---

## ⚖️ 免責事項
- 本ソフトウェアの使用によって生じた損害について作者は責任を負いません。

---

## 📚 サードパーティライセンス
本ソフトウェアは以下のライブラリを使用しています。
### PhotoSauce.MagicScaler(MITライセンス)
https://www.nuget.org/packages/PhotoSauce.MagicScaler

### メニューアイコン
メニューアイコンは、 Material Symbols & Icons - Google Fonts にて公開されているアイコンを使用しています。

Material Symbols & Icons - Google Fonts：https://fonts.google.com/icons

(Apache License 2.0)

---

## 📥 ダウンロード
👉 [最新版はこちら](https://github.com/tomozo-code/MyView/releases)

ソースコード公開先：
https://github.com/tomozo-code/MyView

---

## 🔮 今後の予定
- UI改善
- 処理速度の最適化

---

## 👤 作者
ともさん
