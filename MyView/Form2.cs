using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using static System.Windows.Forms.DataFormats;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;

// --------------------------------------------------------
// バージョン情報フォーム
// --------------------------------------------------------

namespace MyView
{
    public partial class Form2 : Form
    {

        // TreeViewのホバー中ノード
        private TreeNode? useHoverNode;

        // ========================================================
        // コンストラクタ
        // ========================================================
        public Form2()
        {
            InitializeComponent();

            // Form2でKeyDownを拾えるように
            this.KeyPreview = true;

            this.Width = 700;
            this.Height = 600;
            this.MinimumSize = new Size(300, 300);

            // スパン
            splitContainer1.SplitterDistance = 200;
            splitContainer1.Panel1MinSize = 100;


            // 使い方表示用TextBox
            UseTxtBox.ReadOnly = true;
            UseTxtBox.BorderStyle = BorderStyle.FixedSingle;
            UseTxtBox.BackColor = this.BackColor;
            UseTxtBox.TabStop = false;
            UseTxtBox.Dock = DockStyle.Fill;

            // ツリービュー
            treeView1.Dock = DockStyle.Fill;
            treeView1.BackColor = this.BackColor;
            treeView1.ExpandAll();

            // 自前描画を有効化
            treeView1.DrawMode = TreeViewDrawMode.OwnerDrawText;

            // EnterキーをOKボタンに割り当て
            this.AcceptButton = OkBtn;

            UseTxtBox.Text = "簡単な使い方、サードパーティライセンスの情報を表示します。" + Environment.NewLine +
                "・フォルダー内の画像がサムネイル表示されます。" + Environment.NewLine +
                "・フォルダーをブックマークに登録すると素早くアクセスすることができます。" + Environment.NewLine +
                "・サムネイルをダブルクリックすると画像単体が画像ビューに表示されます。" + Environment.NewLine +
                "・最近開いたフォルダーの履歴(10件)が登録されます。" + Environment.NewLine +
                "・フォルダー内の画像を一覧印刷します。";

            linkLabel1.Tag = "既定のブラウザで " + linkLabel1.Text + " を開きます";

            // TreeViewのちらつき防止(普通は触れないので呪文を唱える感じ)
            // TreeView の「ダブルバッファ」を強制ONにして、描画ちらつきを減らす
            // ダブルバッファとは、画面に直接描かずに、裏画面（メモリ）に描く → 下書きしてから一瞬で貼る感じ
            // TreeViewクラス情報取得しアクセス
            typeof(TreeView).InvokeMember(
                "DoubleBuffered",
                System.Reflection.BindingFlags.NonPublic | // 隠しプロパティも対象に触る
                System.Reflection.BindingFlags.Instance | // TreeView 個体に対して設定
                System.Reflection.BindingFlags.SetProperty, // プロパティへ値を書き込む
                null, // 通常はnullでOK
                treeView1, // 実際に対象となるTreeView
                new object[] { true }); // DoubleBuffered = trueと意味する

        }

        // ============================================================
        // フォームをロードしたとき
        // ============================================================
        private void Form2_Load(object sender, EventArgs e)
        {
            // アセンブリ情報を取得して表示
            var name = Assembly.GetExecutingAssembly().GetName().Name;
            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version?.ToString() ?? "不明";

            TitleTxt.Text = "ともさんの画像一覧帖";
            labelVersion.Text = $"Version: {version}";
            labelCopyright.Text = "Copyright(c) 2026 ともさん";

            // ツールチップ設定(通常コントロール用:Tagに表示させたい内容を書く)
            SetTooltipAll(this);

        }

        // ============================================================
        // OKを押したとき
        // ============================================================
        private void OkBtn_Click(object sender, EventArgs e)
        {
            // 現在のフォームを閉じる
            this.Close();
        }

        // ============================================================
        // ラベルをクリックしてGitHubを開く
        // ============================================================
        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // ブラウザを開くためのURLを指定
            string url = linkLabel1.Text;

            // 既定のブラウザで開く
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        // ============================================================
        // マウスONで説明の実行(通常コントロール) Tagに書いたもの
        // ============================================================
        private void SetTooltipAll(Control parent)
        {
            foreach (Control ctrl in parent.Controls)
            {
                if (ctrl.Tag != null)
                {
                    // ツールチップにヒント
                    toolTip1.SetToolTip(ctrl, ctrl.Tag.ToString());
                }

                // 子コントロールも再帰
                if (ctrl.HasChildren)
                {
                    SetTooltipAll(ctrl);
                }
            }
        }

        // ============================================================
        // ツリービュー
        // ============================================================
        private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
        {

            switch (e.Node?.Text)
            {
                case "簡単な使い方":
                    UseTxtBox.Text = "簡単な使い方、サードパーティライセンスの情報を表示します。" + Environment.NewLine +
                        "・フォルダー内の画像がサムネイル表示されます。" + Environment.NewLine +
                        "・フォルダーをブックマークに登録すると素早くアクセスすることができます。" + Environment.NewLine +
                        "・サムネイルをダブルクリックすると画像単体が画像ビューに表示されます。" + Environment.NewLine +
                        "・最近開いたフォルダーの履歴(10件)が登録されます。" + Environment.NewLine +
                        "・フォルダー内の画像を一覧印刷します。";
                    break;

                case "サムネイル":
                    UseTxtBox.Text = "画像を選択し数字キーを押すとクリップボードにコピーされます。" + Environment.NewLine +
                        "・１キー：フルパス（例：C:\\Pictures\\旅行\\IMG_001.jpg）" + Environment.NewLine +
                        "・２キー：ファイル名（例：IMG_001.jpg）" + Environment.NewLine +
                        "・３キー：フォルダーパス（例：C:\\Pictures\\旅行）" + Environment.NewLine +
                        "・４キー：画像そのもの" + Environment.NewLine +
                        "・５キー：拡張子（例：.jpg）" + Environment.NewLine +
                        "・６キー：ファイルサイズ（例：3.25 MB）" + Environment.NewLine +
                        "・７キー：画像サイズ（例：4032 × 3024）" + Environment.NewLine +
                        "・８キー：更新日時（例：2026/09/09 15:32:10）" + Environment.NewLine +
                        "・９キー：作成日時（例：2026/08/08 10:15:22）" + Environment.NewLine +
                        "・画像一覧を印刷(Ctrl＋P)" + Environment.NewLine +
                        "・画像ビュー：サムネイル画像をダブルクリック" + Environment.NewLine +
                        "・表示サイズ拡大：Ctrl＋ホイール上スクロール" + Environment.NewLine +
                        "・表示サイズ縮小：Ctrl＋ホイール下スクロール" + Environment.NewLine +
                        "・フォルダーツリーの表示、非表示(Ctrl+F)" + Environment.NewLine +
                        "・情報ボックスの表示、非表示(Ctrl+I)" + Environment.NewLine +
                        "・ブックマークに登録(Ctrl+B)" + Environment.NewLine +
                        "・ブックマークの整理(Ctrl+E)";
                    break;

                case "画像ビュー":
                    UseTxtBox.Text = "サムネイルをダブルクリックすると画像単体が画像ビューに表示されます。" + Environment.NewLine +
                        "・前画像：ホイール上スクロール、↑キー、←キー、PageUpキー、backSpaceキー" + Environment.NewLine +
                        "・次画像：ホイール下スクロール、↓キー、→キー、PageDownキー、Spaceキー" + Environment.NewLine +
                        "・拡大：Ctrl＋ホイール上スクロール、＋キー" + Environment.NewLine +
                        "・縮小：Ctrl＋ホイール下スクロール、－キー" + Environment.NewLine +
                        "・画像内移動：右ドラッグ、Ctrl＋矢印キー(1pxずつ)、Ctrl＋Shift＋矢印キー(10pxずつ)" + Environment.NewLine +
                        "・左ドラッグで枠描画：" + Environment.NewLine +
                        "　　枠内クリックで拡大" + Environment.NewLine +
                        "　　枠線の四隅と上下左右のハンドルをドラッグすると枠サイズ変更" + Environment.NewLine +
                        "　　コピーもしくは Ctrl＋Cで枠内画像をコピー" + Environment.NewLine +
                        "・画像を印刷(Ctrl＋P)" + Environment.NewLine +
                        "・画像に名前を付けて保存(Ctrl＋S)" + Environment.NewLine +
                        "・画像をコピー(Ctrl＋C)" + Environment.NewLine +
                        "・クリップボードの画像を貼り付け(Ctrl＋V)" + Environment.NewLine +
                        "・画像補正(Ctrl＋I)" + Environment.NewLine +
                        "・左へ90°回転(L)" + Environment.NewLine +
                        "・右へ90°回転(R)" + Environment.NewLine +
                        "・上下反転(V)" + Environment.NewLine +
                        "・左右反転(H)" + Environment.NewLine +
                        "・サムネイルと同様に１～９キーの機能を利用できます";
                    break;

                case "画像一覧印刷":
                    UseTxtBox.Text = "選択中のフォルダー内の画像を一覧印刷(印刷プレビュー)します。" + Environment.NewLine +
                        "・メインウィンドウ(サムネイル)にてフォルダーを選択し、「ファイル(F) - 一覧印刷(P)...」をクリックします。" + Environment.NewLine +
                        "・前ページ：ホイール上スクロール" + Environment.NewLine +
                        "・次ページ：ホイール下スクロール" + Environment.NewLine +
                        "・拡大：Ctrl＋ホイール上スクロール" + Environment.NewLine +
                        "・縮小：Ctrl＋ホイール下スクロール" + Environment.NewLine +
                        "・印刷プレビュー内移動：右ドラッグ";
                    break;

                case "画像印刷":
                    UseTxtBox.Text = "画像ビューに表示されている画像を印刷(印刷プレビュー)します。" + Environment.NewLine +
                        "・画像ビューで画像を表示させ「印刷(P)...」をクリックします。" + Environment.NewLine +
                        "・画像印刷ウィンドウが表示され、印刷設定を行い印刷します。" + Environment.NewLine +
                        "・拡大：Ctrl＋ホイール上スクロール" + Environment.NewLine +
                        "・縮小：Ctrl＋ホイール下スクロール" + Environment.NewLine +
                        "・印刷プレビュー内移動：右ドラッグ";
                    break;

                case "サードパーティライセンス":
                    UseTxtBox.Text = "本ソフトウェアは以下のオープンソースソフトウェアを使用しています：" + Environment.NewLine +
                        "・PhotoSauce.MagicScaler(MITライセンス)" + Environment.NewLine +
                        "　https://www.nuget.org/packages/PhotoSauce.MagicScaler" + Environment.NewLine + Environment.NewLine +
                        "本ソフトウェアのメニューアイコンは以下サイトの画像を使用しています：" + Environment.NewLine +
                        "・Material Symbols & Icons - Google Fonts" + Environment.NewLine +
                        "　https://fonts.google.com/icons" + Environment.NewLine +
                        "　(Apache License 2.0)";
                    break;

                default:
                    UseTxtBox.Text = "簡単な使い方、サードパーティライセンスの情報を表示します。" + Environment.NewLine +
                        "・フォルダー内の画像がサムネイル表示されます。" + Environment.NewLine +
                        "・フォルダーをブックマークに登録すると素早くアクセスすることができます。" + Environment.NewLine +
                        "・サムネイルをダブルクリックすると画像単体が画像ビューに表示されます。" + Environment.NewLine +
                        "・最近開いたフォルダーの履歴(10件)が登録されます。" + Environment.NewLine +
                        "・フォルダー内の画像を一覧印刷します。";
                    break;
            }

        }

        // ============================================================
        // キー操作
        // ============================================================
        private void Form2_KeyDown(object sender, KeyEventArgs e)
        {
            // EscキーでForm2を閉じる
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
        }

        // ============================================================
        // TreeView1の自前描画
        // ============================================================
        private void treeView1_DrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            //e.DrawDefault = true;

            // 標準描画を停止
            e.DrawDefault = false;

            // 描画用の Graphics オブジェクトを取り出す
            Graphics g = e.Graphics;

            // null対策
            if (e.Node == null) return;

            // --- 選択・ホバー状態に応じた背景を描画 -----------------------
            // 選択状態
            bool isSelected = (treeView1.SelectedNode == e.Node);

            // 背景色
            Color backColor;

            // 行全体の描画範囲
            // x座標、Y座標、幅、高さ を指定
            Rectangle rowRect = new Rectangle(
                0, // x座標(左端から塗る)
                e.Bounds.Top, // y座標(今描画しているフォルダーの上端)
                treeView1.Width - 1, // 幅(TreeViewの全幅)
                treeView1.ItemHeight - 1 // 高さ(TreeViewの全高)
            );

            // 選択中？
            if (isSelected)
            {
                // 選択中だったら背景を 指定色で塗る
                backColor = Color.LightSkyBlue;
                // Windows標準選択色
                //backColor = SystemColors.Highlight;
            }

            // マウスホバー中？
            else if (e.Node == useHoverNode)
            {
                // ホバー色(グレー)
                backColor = Color.DimGray;
                //backColor = Color.FromArgb(200, 200, 200);

            }
            // 選択もホバーもしてない
            else
            {
                // TreeView通常背景色を使う
                backColor = treeView1.BackColor;
            }

            // 背景塗り
            using (Brush backBrush = new SolidBrush(backColor))
            {
                // 塗り潰し
                g.FillRectangle(backBrush, rowRect);

            }

            // 選択中の場合は枠線を描画
            if (isSelected)
            {
                using (Pen borderPen = new Pen(Color.DodgerBlue, 1))
                {
                    // 枠線
                    g.DrawRectangle(borderPen, rowRect);
                }
            }

            // --- ツリー線描画 ----------------
            // 線色(選択、未選択ともにダークブルー)
            Color lineColor =
                isSelected
                ? Color.DarkBlue  //White
                : Color.DarkBlue;   //Black;


            // 線を描くための Pen 作成
            using (Pen linePen = new Pen(lineColor))
            {
                // 使える線種
                // DashStyle.Solid       実線
                // DashStyle.Dot         点線 ← Explorer風
                // DashStyle.Dash        長い破線
                // DashStyle.DashDot     一点鎖線
                // DashStyle.DashDotDot  二点鎖線
                //linePen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dot;
                linePen.DashStyle = System.Drawing.Drawing2D.DashStyle.Solid;
                // 線幅
                linePen.Width = 1;
                // 線を線幅の真ん中に書く
                linePen.Alignment = System.Drawing.Drawing2D.PenAlignment.Center;

                // ノード中央Y座標計算
                int midY = e.Bounds.Top + treeView1.ItemHeight / 2;

                // +ボックス中央X
                int glyphX = e.Bounds.X - 25;

                // 横線（+からアイコン方向）
                // ルート以外だけ横線
                if (e.Node.Level > 0)
                {
                    // 子ノードなので横線を描画
                    g.DrawLine(
                    linePen, // 使うPen
                    glyphX + 0, // 開始x座標
                    midY, // 開始y座標
                    glyphX + 30, // 終了x座標
                    midY // 終了y座標
                    );
                }

                // 縦線（自ノード）
                // 末っ子なら中央まで
                int bottomY;

                // 次兄弟がいない？
                if (e.Node.NextNode == null)
                {
                    // └ (末っ子なので中央で縦線を止める)
                    bottomY = midY;
                }
                else
                {
                    // ├ (兄弟おるんで、縦線を下まで伸ばす)
                    bottomY = e.Bounds.Bottom;
                }
                // 縦線描画
                g.DrawLine(
                    linePen, // 使うPen
                    glyphX + 0, // 開始x座標
                    e.Bounds.Top, // 開始y座標
                    glyphX + 0, // 終了x座標
                    bottomY // 終了y座標
                );

                // 親階層の縦線(親ノード取得)
                TreeNode? parent = e.Node.Parent;

                //int parentX = glyphX - 20;

                // 親が存在する限り上へ辿る
                while (parent != null)
                {
                    // 親階層のXを計算(縦線が揃うように計算)
                    int x = (e.Bounds.X - 25) - ((e.Node.Level - parent.Level) * 19);

                    // 次兄弟があるなら縦線継続
                    if (parent.NextNode != null)
                    {
                        g.DrawLine(
                            linePen, // 使うPen
                            x + 0, // 開始x座標
                            e.Bounds.Top, // 開始y座標
                            x + 0, // 終了x座標
                            e.Bounds.Bottom // 終了y座標
                        );
                    }
                    // さらに上の親へ移動
                    parent = parent.Parent;
                }
            }

            // ---  + - ボタン描画  --------------------------
            if (e.Node.Nodes.Count > 0)
            {
                // 四角領域を作成
                Rectangle glyphRect = new Rectangle(
                    e.Bounds.X - 10,
                    e.Bounds.Y + (treeView1.ItemHeight - 10) / 2,
                    10,
                    10
                );

                // 枠(枠はグレー、塗り潰しは白)
                g.FillRectangle(Brushes.White, glyphRect);
                g.DrawRectangle(Pens.Gray, glyphRect);

                // 横線(-)
                g.DrawLine(
                    Pens.Black,
                    glyphRect.Left + 2,
                    glyphRect.Top + 5,
                    glyphRect.Right - 2,
                    glyphRect.Top + 5
                );

                // 閉じてる時だけ縦線（＋）
                if (!e.Node.IsExpanded)
                {
                    g.DrawLine(
                        Pens.Black,
                        glyphRect.Left + 5,
                        glyphRect.Top + 2,
                        glyphRect.Left + 5,
                        glyphRect.Bottom - 2
                    );
                }

            }

            // --- ノードごとの文字設定 ----------------
            // ノード文字色(選択時の文字の色)
            //Color foreColor = (e.State & TreeNodeStates.Selected) != 0 ? Color.Black : e.Node.ForeColor;

            // ノード文字色
            Color foreColor;

            if (isSelected)
            {
                // 選択中
                foreColor = Color.Black;
            }
            else if (e.Node == useHoverNode)
            {
                // マウスホバー中
                foreColor = Color.White;
            }
            else
            {
                // 通常時
                foreColor = e.Node.ForeColor;
            }


            // ベースフォント
            Font baseFont = e.Node.NodeFont ?? treeView1.Font;

            // 選択中なら太字、それ以外は通常
            FontStyle fontStyle = isSelected
                ? baseFont.Style | FontStyle.Bold
                : baseFont.Style;

            // 描画位置
            int textX = e.Bounds.X + 5;

            // 文字描画範囲(上下中央用Rect)
            Rectangle textRect = new Rectangle(
                //e.Bounds.X + 20,
                textX,
                e.Bounds.Y,
                //e.Bounds.Width + e.Bounds.X,
                treeView1.Width - textX - 4,
                treeView1.ItemHeight
            );

            // 描画用フォントを作成
            using (Font nodeFont = new Font(baseFont, fontStyle))
            {
                // 文字描画
                TextRenderer.DrawText(
                    g, // 描画先の Graphics オブジェクト
                    e.Node.Text, // 描画する文字列
                    nodeFont, // フォント
                    textRect, // フォルダー名を書く範囲
                    foreColor, // 色
                    TextFormatFlags.VerticalCenter | // 縦方向中央揃え
                    TextFormatFlags.Left | // 左寄せ
                    TextFormatFlags.NoPrefix // &を特殊記号として扱わない
                );
            }
        }

        // ============================================================
        // TreeView1の余白部分をクリックしても行を選択
        // ============================================================
        private void treeView1_MouseDown(object sender, MouseEventArgs e)
        {
            TreeNode? node = treeView1.GetNodeAt(e.Location);

            if (node == null)
                return;

            if (e.Button != MouseButtons.Left)
                return;

            // クリック前に選択されていたノードを取得
            bool isAlreadySelected = (treeView1.SelectedNode == node);

            // 対象ノードを選択
            treeView1.SelectedNode = node;

            // 子ノードがない場合は終了
            if (node.Nodes.Count == 0)
                return;

            // 選択中のノードを再クリックした場合
            if (isAlreadySelected)
            {
                // 展開・折りたたみを切り替える
                if (node.IsExpanded)
                    // たたむ
                    node.Collapse();
                else
                    // 展開
                    node.Expand();
            }
            else
            {
                // 新しく選択したノードは展開する
                node.Expand();
            }

        }

        // ============================================================
        // TreeView1のマウスホバー
        // ============================================================
        private void treeView1_MouseMove(object sender, MouseEventArgs e)
        {
            var node = treeView1.GetNodeAt(e.Location);

            // マウスホバーで薄く塗る
            if (useHoverNode != node)
            {
                useHoverNode = node;
                treeView1.Invalidate();
            }
        }

        // ============================================================
        // TreeViewからマウスが離れたとき
        // ============================================================
        private void treeView1_MouseLeave(object sender, EventArgs e)
        {
            // ホバー状態を解除
            if (useHoverNode != null)
            {
                useHoverNode = null;

                // 再描画
                treeView1.Invalidate();
            }
        }
    }
}
