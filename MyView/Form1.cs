using PhotoSauce.MagicScaler;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
//using static System.Windows.Forms.VisualStyles.VisualStyleElement;

// --------------------------------------------------------
// メインフォーム
// --------------------------------------------------------

// 画像を選択し数字キーで各種情報を取得
// 1 → フルパス
// 2 → ファイル名
// 3 → フォルダーパス
// 4 → 画像そのもの
// 5 → 拡張子
// 6 → ファイルサイズ
// 7 → 画像サイズ
// 8 → 更新日時
// 9 → 作成日時

// --------------------------------------------------------
// 使用ライブラリ
// --------------------------------------------------------
// PhotoSauce.MagicScaler
// 高性能画像処理

// --------------------------------------------------------
// フォーム
// --------------------------------------------------------
// Form1:メインフォーム
// Form2:バージョン情報フォーム
// Form3:画像ビューフォーム(サムネイルをダブルクリックで開く)
// Form4:一覧印刷フォーム(Form1から呼ばれる)
// Form5:画像印刷フォーム(Form3から呼ばれる)
// Form6:色彩補正フォーム(Form3から呼ばれる)
// Form7:ブックマークに登録、編集フォーム(Form1、Form8から呼ばれる)
// Form8:ブックマークを整理するフォーム(Form1から呼ばれる)

// --------------------------------------------------------
// クラス
// --------------------------------------------------------
// NaturalStringComparer.cs:ファイル名ソート用クラス
// ClickThroughMenuStrip.cs:form1が非アクティブでもメニューをクリックしたら展開するクラス
// ClickThroughToolStrip.cs:form3が非アクティブでもツールバーをクリックしたら発火するクラス
// BookmarkItem.cs:ブックマークの項目を保持するためのクラス

// --------------------------------------------------------
// ユーザーコントロール
// --------------------------------------------------------
// imageThumbnailViewer.cs:サムネイル表示用 Form1に配置
// printPreviewViewer.cs:印刷プレビュー用 Form4・Form5に配置

namespace MyView
{
    public partial class Form1 : Form
    {
        // 画像拡張子
        private readonly string[] _validExtensions =
        {".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".ico", ".wmf", ".emf"
        };

        // 現在表示している画像ファイル
        private List<string> _imageFiles = new List<string>();

        // 現在の読み込み処理
        private CancellationTokenSource? _cts;

        // 読み込み処理の世代番号
        // フォルダー変更やサムネイルサイズ変更のたびに増やす。
        // 古い処理が新しい画面へ画像を追加しないようにする。
        private int _loadGeneration = 0;

        // 配置解除前のウィンドウ位置・サイズ・状態を保存
        private Rectangle form1OriginalBounds;
        private Rectangle form3OriginalBounds;

        private FormWindowState form1OriginalWindowState;
        private FormWindowState form3OriginalWindowState;

        private bool layoutSaved = false;

        // 画像プレビュー用Form3
        private Form3? _previewForm;

        // 終了時フラグ
        private bool _isClosing;

        // 前回終了時のフォルダー保存
        // C:\Users\ユーザー名\AppData\Local\MyView\LastFolder.txt
        private string LastFolderFilePath =>
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "MyView",
                "LastFolder.txt");

        // 最近開いたフォルダーの保存先
        // C:\Users\ユーザー名\AppData\Local\MyView\RecentFolder.txt
        private string RecentFolderFilePath =>
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "MyView",
                "RecentFolder.txt");

        // サムネイルサイズ設定ファイル
        // C:\Users\ユーザー名\AppData\Local\MyView\ThumbnailSize.txt
        private readonly string ThumbnailSizeFilePath =
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MyView",
                "ThumbnailSize.txt");


        // ブックマーク管理
        // ブックマークデータ
        private BookmarkData _bookmarkData = new BookmarkData();

        // ブックマーク保存ファイル
        // C:\Users\ユーザー名\AppData\Local\MyView\Bookmark.json
        private readonly string BookmarkFilePath =
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MyView",
                "Bookmark.json");


        // 最近開いたフォルダーの一覧
        private readonly List<string> _recentFolders = new List<string>();

        // 履歴の最大保存件数
        private const int MaxRecentFolders = 10;

        // スクロール位置を先頭に戻す
        private void ResetThumbnailScroll()
        {
            if (imageThumbnailViewer1.IsDisposed || !imageThumbnailViewer1.IsHandleCreated)
            {
                return;
            }

            imageThumbnailViewer1.ResetScroll();
        }

        // フラグ: pathTxtにてフォーカスを得た最初のクリックで全選択するかどうか
        private bool pathTxtselectAllOnClick = true;

        // 起動時にフォルダーを設定するとき、TreeViewの再読み込みを抑止する
        private bool _suppressTreeSelectionLoad;

        // treeViewFoldersホバー中ノード
        private TreeNode? hoverNode = null;

        // 右クリックしたフォルダー
        private TreeNode? contextMenuNode;

        // コンテキストメニュー用ブックマーク
        private ToolStripMenuItem? conMenu1BookmarkMenu;
        private ToolStripMenuItem? conMenu2BookmarkMenu;

        // ============================================================
        // コンストラクタ
        // ============================================================
        public Form1()
        {
            InitializeComponent();

            // フォームサイズ
            this.Width = 1000;
            this.Height = 700;
            this.MinimumSize = new Size(400, 400);
            this.Text = "ともさんの画像一覧帖";

            // Form1でKeyDownを拾えるように
            this.KeyPreview = true;

            // ログ
            logTxt.Dock = DockStyle.Fill;
            logTxt.ReadOnly = true;
            logTxt.BorderStyle = BorderStyle.None;
            logTxt.TabStop = false;
            logTxt.Height = 50;

            // パス表示
            pathTxt.Dock = DockStyle.Top;

            // レイアウト
            splitContainer1.Dock = DockStyle.Fill;
            treeViewFolders.Dock = DockStyle.Fill;

            // サムネイル表示サイズの初期値
            numThumbnailSize.Value = 256;

            // 新しいサムネイル表示コントロール
            imageThumbnailViewer1.Dock = DockStyle.Fill;
            imageThumbnailViewer1.ThumbnailSize = (int)numThumbnailSize.Value;

            // ListViewの上に表示
            imageThumbnailViewer1.BringToFront();

            splitContainer1.SplitterDistance = 200;
            splitContainer1.Panel1MinSize = 100;

            splitContainer2.Dock = DockStyle.Fill;

            splitContainer2.SplitterDistance = splitContainer2.Height - 150;
            splitContainer2.Panel1MinSize = 50;


            // 背景色(明るいグレー)
            treeViewFolders.BackColor = Color.Gainsboro;
            logTxt.BackColor = Color.Gainsboro;
            pathTxt.BackColor = Color.Gainsboro;


            // imageThumbnailViewer のダブルクリックイベント
            imageThumbnailViewer1.ImageDoubleClicked -= ImageThumbnailViewer1_ImageDoubleClicked;
            imageThumbnailViewer1.ImageDoubleClicked += ImageThumbnailViewer1_ImageDoubleClicked;

            // Ctrl + ホイールによるサムネイルサイズ変更
            imageThumbnailViewer1.ThumbnailSizeChangeRequested += size =>
            {
                numThumbnailSize.Value = size;
            };

            // imageThumbnailViewer のドロップイベント
            imageThumbnailViewer1.FileDropped -= ImageThumbnailViewer1_FileDropped;
            imageThumbnailViewer1.FileDropped += ImageThumbnailViewer1_FileDropped;


            // ステータス
            StatusLabel1.Text = "画像ファイルはありません。";

            // 初期設定
            SetupComponents();


            // TreeViewを自前描画にする
            treeViewFolders.DrawMode = TreeViewDrawMode.OwnerDrawText;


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
                treeViewFolders, // 実際に対象となるTreeView
                new object[] { true }); // DoubleBuffered = trueと意味する

            // ドライブ一覧
            LoadDriveNodes();
        }

        // ============================================================
        // 初期設定
        // ============================================================
        private void SetupComponents()
        {
            int size = (int)numThumbnailSize.Value;

            // --------------------------------------------------------
            // imageThumbnailViewer
            // --------------------------------------------------------
            imageThumbnailViewer1.Dock = DockStyle.Fill;
            imageThumbnailViewer1.ThumbnailSize = size;
            imageThumbnailViewer1.BringToFront();

        }

        // ============================================================
        // フォームロード時
        // ============================================================
        private async void Form1_Load(object? sender, EventArgs e)
        {

            // F5でフォルダー更新(ショートカットキー)
            folderUpdate.ShortcutKeys = Keys.F5;
            // Ctrl+P 一覧印刷(ショートカットキー)
            printMenu.ShortcutKeys = Keys.Control | Keys.P;
            // フォルダーツリー表示・非表示(ショートカットキー)
            foldertreeMenu.ShortcutKeys = Keys.Control | Keys.F;
            // 情報ボックス表示・非表示(ショートカットキー)
            infoboxMenu.ShortcutKeys = Keys.Control | Keys.I;
            // ブックマークに登録　表示・非表示(ショートカットキー)
            addBookMarkMenu.ShortcutKeys = Keys.Control | Keys.B;
            // ブックマークの整理　表示・非表示(ショートカットキー)
            bookMarkOrganizeMenu.ShortcutKeys = Keys.Control | Keys.E;

            // ブックマークメニューを開いたとき
            bookMarkMenu.DropDownOpening += bookMarkMenu_DropDownOpening;

            // 最近開いたフォルダーの履歴を読み込む
            LoadRecentFolders();

            // ブックマークを読み込む
            LoadBookmarkData();

            // ブックマークメニューを作成
            RefreshBookmarkMenu();

            // コンテキストメニューにブックマークを追加
            InitializeBookmarkContextMenus();

            // サムネイルサイズ設定を読み込む
            LoadThumbnailSizeSetting();

            // エクスプローラーから渡されたファイルパスを取得
            string[] args = Environment.GetCommandLineArgs();

            if (args.Length > 1 && File.Exists(args[1]))
            {
                await OpenImageFromExplorerAsync(args[1]);
                return;
            }

            // 起動時に前回のフォルダーを復元
            await RestoreLastFolderAsync();
        }

        // ============================================================
        // フォルダーアイコン取得
        // ============================================================
        private Image GetFolderTreeIcon(string path, string nodeType)
        {
            switch (nodeType)
            {
                case "Desktop":
                    return Properties.Resources.desktop;

                case "Documents":
                    return Properties.Resources.document;

                case "Downloads":
                    return Properties.Resources.download2;

                case "Pictures":
                    return Properties.Resources.picture;

                case "Drive":
                    return Properties.Resources.harddrive;

                default:
                    return Properties.Resources.folder2;
            }
        }

        // ============================================================
        // エクスプローラーから指定された画像を開く
        // ============================================================
        private async Task OpenImageFromExplorerAsync(string imagePath)
        {
            try
            {
                imagePath = Path.GetFullPath(imagePath);

                if (!File.Exists(imagePath))
                {
                    await RestoreLastFolderAsync();
                    return;
                }

                string? folderPath = Path.GetDirectoryName(imagePath);

                if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
                {
                    await RestoreLastFolderAsync();
                    return;
                }

                // 先にフォルダーツリーを目的のフォルダーへ移動
                TreeNode? node = FindAndExpandTreeNode(folderPath);

                if (node == null)
                {
                    StatusLabel1.Text =
                        "フォルダーツリーで対象フォルダーを見つけられませんでした。";

                    // ツリーで見つからなくても画像フォルダーの読み込みは行う
                    pathTxt.Text = folderPath;
                    await LoadFolderAsync(folderPath);
                }
                else
                {
                    _suppressTreeSelectionLoad = true;

                    try
                    {
                        treeViewFolders.SelectedNode = node;
                        node.EnsureVisible();
                        pathTxt.Text = folderPath;
                    }
                    finally
                    {
                        _suppressTreeSelectionLoad = false;
                    }

                    // 選択状態を設定した後に読み込む
                    await LoadFolderAsync(folderPath);
                }

                // 指定画像を一覧から探す
                int index = _imageFiles.FindIndex(file =>
                    string.Equals(
                        Path.GetFullPath(file),
                        imagePath,
                        StringComparison.OrdinalIgnoreCase));

                if (index < 0 || index >= imageThumbnailViewer1.ImageCount)
                {
                    StatusLabel1.Text =
                        "指定された画像が一覧に見つかりませんでした。";
                    return;
                }

                // 指定画像を選択して表示位置へ移動
                imageThumbnailViewer1.SelectImage(index, true);

                // 画像情報を表示
                ShowImageInfo(imagePath);

                // Form3で画像を表示
                OpenImageInPreview(imagePath);

            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"画像を開けませんでした。\r\n\r\n{ex.Message}",
                    "画像を開くエラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }


        // ============================================================
        // 前回のフォルダーを復元
        // ============================================================
        private async Task RestoreLastFolderAsync()
        {
            try
            {
                if (!File.Exists(LastFolderFilePath))
                    return;

                string lastFolder = File.ReadAllText(LastFolderFilePath).Trim();

                if (string.IsNullOrEmpty(lastFolder))
                    return;

                if (!Directory.Exists(lastFolder))
                    return;

                pathTxt.Text = lastFolder;

                TreeNode? node = FindAndExpandTreeNode(lastFolder);

                if (node != null)
                {
                    treeViewFolders.SelectedNode = node;

                    node.EnsureVisible();
                }
                else
                {
                    await LoadFolderAsync(lastFolder);
                }
            }
            catch
            {
                // 起動時の復元失敗では
                // アプリを終了させない
            }
        }

        // ============================================================
        // サムネイルサイズ設定の読み込み
        // ============================================================
        private void LoadThumbnailSizeSetting()
        {
            try
            {
                if (!File.Exists(ThumbnailSizeFilePath))
                    return;

                string text = File.ReadAllText(ThumbnailSizeFilePath);

                if (int.TryParse(text.Trim(), out int size))
                {
                    // 最小値・最大値の範囲に収める
                    size = Math.Max(
                        (int)numThumbnailSize.Minimum,
                        Math.Min((int)numThumbnailSize.Maximum, size));

                    // 32刻みに補正（基準は最小値64）
                    int increment = (int)numThumbnailSize.Increment;

                    size =
                        (int)numThumbnailSize.Minimum +
                        (int)Math.Round(
                            (double)(size - (int)numThumbnailSize.Minimum) / increment,
                            MidpointRounding.AwayFromZero) * increment;

                    // 念のため再度範囲内に収める
                    size = Math.Max(
                        (int)numThumbnailSize.Minimum,
                        Math.Min((int)numThumbnailSize.Maximum, size));

                    // ValueChangedイベントによる再読み込みを一時停止
                    numThumbnailSize.ValueChanged -= NumThumbnailSize_ValueChanged;

                    numThumbnailSize.Value = size;
                    imageThumbnailViewer1.ThumbnailSize = size;

                    // イベントを再登録
                    numThumbnailSize.ValueChanged += NumThumbnailSize_ValueChanged;
                }
            }
            catch
            {
                // 設定ファイルの読み込み失敗は無視
            }
        }

        // ============================================================
        // サムネイルサイズ設定の保存
        // ============================================================
        private void SaveThumbnailSizeSetting()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ThumbnailSizeFilePath)!);

                File.WriteAllText(ThumbnailSizeFilePath, numThumbnailSize.Value.ToString());
            }
            catch
            {
                // 設定ファイルの保存失敗は無視
            }
        }

        // ============================================================
        // ブックマーク読み込み
        // ============================================================
        private void LoadBookmarkData()
        {
            try
            {
                if (!File.Exists(BookmarkFilePath))
                {
                    _bookmarkData = new BookmarkData();
                    return;
                }

                string json = File.ReadAllText(BookmarkFilePath);

                BookmarkData? data = JsonSerializer.Deserialize<BookmarkData>(json);

                _bookmarkData = data ?? new BookmarkData();

                // グループのChildrenがnullの場合に備える
                foreach (BookmarkItem item in _bookmarkData.Items)
                {
                    if (item.Type == BookmarkItemType.Group)
                    {
                        item.Children ??= new List<BookmarkItem>();
                    }
                }
            }
            catch
            {
                // 読み込み失敗時は空のデータにする
                _bookmarkData = new BookmarkData();
            }
        }


        // ============================================================
        // ブックマーク保存（現在のデータ）
        // ============================================================
        private void SaveBookmarkData()
        {
            // ブックマーク保存（指定されたデータ）
            SaveBookmarkData(_bookmarkData);
        }

        // ============================================================
        // ブックマーク保存（指定されたデータ）
        // ============================================================
        private bool SaveBookmarkData(BookmarkData data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BookmarkFilePath)!);

                JsonSerializerOptions options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder
                        .UnsafeRelaxedJsonEscaping
                };

                string json = JsonSerializer.Serialize(data, options);

                File.WriteAllText(
                    BookmarkFilePath,
                    json,
                    new System.Text.UTF8Encoding(false));

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"ブックマークの保存に失敗しました。\n\n{ex.Message}",
                    "ブックマーク保存",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }
        }

        // ============================================================
        // ブックマークメニューを更新
        // ============================================================
        private void RefreshBookmarkMenu()
        {
            // 既存メニューをクリア
            bookMarkMenu.DropDownItems.Clear();

            // 登録項目を順番に追加
            foreach (BookmarkItem item in _bookmarkData.Items)
            {
                ToolStripItem? menuItem = CreateBookmarkMenuItem(item);

                if (menuItem != null)
                {
                    bookMarkMenu.DropDownItems.Add(menuItem);
                }
            }

            // ブックマークが1件以上ある場合だけ区切り線を追加
            if (bookMarkMenu.DropDownItems.Count > 0)
            {
                bookMarkMenu.DropDownItems.Add(new ToolStripSeparator());
            }

            // 固定メニューを末尾に配置
            bookMarkMenu.DropDownItems.Add(addBookMarkMenu);
            bookMarkMenu.DropDownItems.Add(bookMarkOrganizeMenu);
        }


        // ============================================================
        // ブックマークメニュー項目を作成
        // ============================================================
        private ToolStripItem? CreateBookmarkMenuItem(BookmarkItem item)
        {
            switch (item.Type)
            {
                // ----------------------------------------------------
                // グループ
                // ----------------------------------------------------
                case BookmarkItemType.Group:
                    {
                        //ToolStripMenuItem groupMenu = new ToolStripMenuItem("📁 " + item.Name);

                        ToolStripMenuItem groupMenu = new ToolStripMenuItem(item.Name);

                        groupMenu.Image = Properties.Resources.folder;
                        groupMenu.ImageScaling = ToolStripItemImageScaling.None;

                        // グループを識別するためのタグ
                        groupMenu.Tag = item;

                        // ブックマークメニューの右クリイベント
                        groupMenu.MouseUp += BookmarkMenuItem_MouseUp;

                        // 空のグループ
                        if (item.Children == null || item.Children.Count == 0)
                        {
                            ToolStripMenuItem emptyMenu =
                                new ToolStripMenuItem("（ブックマークなし）");

                            emptyMenu.Enabled = false;

                            groupMenu.DropDownItems.Add(emptyMenu);

                        }
                        else
                        {
                            // グループ内のブックマークを追加
                            foreach (BookmarkItem child in item.Children)
                            {
                                ToolStripItem? childMenu = CreateBookmarkMenuItem(child);

                                if (childMenu != null)
                                {
                                    groupMenu.DropDownItems.Add(childMenu);
                                }
                            }
                        }

                        return groupMenu;
                    }

                // ----------------------------------------------------
                // ブックマーク
                // ----------------------------------------------------
                case BookmarkItemType.Bookmark:
                    {
                        bool folderExists = Directory.Exists(item.Path);

                        /*
                        string menuText = folderExists
                            ? "🔖 " + item.Name
                            : "🔖 " + item.Name + "（フォルダーなし）";
                        */

                        string menuText = folderExists
                            ? item.Name
                            : item.Name + "（フォルダーなし）";

                        ToolStripMenuItem bookmarkMenu = new ToolStripMenuItem(menuText);

                        bookmarkMenu.Image = Properties.Resources.bookmark_star;
                        bookmarkMenu.ImageScaling = ToolStripItemImageScaling.None;

                        // ブックマークメニューの右クリイベント
                        bookmarkMenu.MouseUp += BookmarkMenuItem_MouseUp;

                        // 元のブックマークデータを保持
                        bookmarkMenu.Tag = item;

                        // フォルダーの場所をツールチップに表示
                        bookmarkMenu.ToolTipText = item.Path;

                        // 存在しないフォルダーは選択不可
                        bookmarkMenu.Enabled = folderExists;

                        // クリックイベント
                        bookmarkMenu.Click += BookmarkMenuItem_Click;

                        return bookmarkMenu;
                    }

                // ----------------------------------------------------
                // セパレーター
                // ----------------------------------------------------
                case BookmarkItemType.Separator:
                    {
                        return new ToolStripSeparator();
                    }

                default:
                    return null;
            }
        }


        // ============================================================
        // ドライブ一覧
        // ============================================================
        private void LoadDriveNodes()
        {
            treeViewFolders.Nodes.Clear();

            // 特殊フォルダー
            AddSpecialFolderNode("デスクトップ", Environment.SpecialFolder.Desktop);
            AddSpecialFolderNode("ドキュメント", Environment.SpecialFolder.MyDocuments);
            AddSpecialFolderNode("ピクチャ", Environment.SpecialFolder.MyPictures);
            AddSpecialFolderNode("ダウンロード", Environment.SpecialFolder.UserProfile, "Downloads");

            // ドライブ
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
            {
                var node = new TreeNode(drive.Name)
                {
                    Tag = drive.RootDirectory.FullName,
                    Name = "Drive"
                };

                node.Nodes.Add("...");
                treeViewFolders.Nodes.Add(node);
            }
        }

        // ============================================================
        // 特殊フォルダーをTreeViewへ追加
        // ============================================================
        private void AddSpecialFolderNode(string displayName, Environment.SpecialFolder specialFolder)
        {
            string path = Environment.GetFolderPath(specialFolder);

            if (string.IsNullOrEmpty(path))
                return;

            if (!Directory.Exists(path))
                return;

            var node = new TreeNode(displayName)
            {
                Tag = path,
                Name = displayName switch
                {
                    "デスクトップ" => "Desktop",
                    "ドキュメント" => "Documents",
                    "ピクチャ" => "Pictures",
                    _ => "Folder"
                }
            };

            node.Nodes.Add("...");

            treeViewFolders.Nodes.Add(node);
        }

        // ============================================================
        // ユーザープロファイル配下のフォルダーを追加
        // ============================================================
        private void AddSpecialFolderNode(string displayName, Environment.SpecialFolder specialFolder, string subFolder)
        {
            string basePath = Environment.GetFolderPath(specialFolder);

            if (string.IsNullOrEmpty(basePath))
                return;

            string path = Path.Combine(basePath, subFolder);

            if (!Directory.Exists(path))
                return;

            var node = new TreeNode(displayName)
            {
                Tag = path,
                Name = "Downloads"
            };

            node.Nodes.Add("...");
            treeViewFolders.Nodes.Add(node);
        }

        // ============================================================
        // フォルダー展開
        // ============================================================
        private void TreeViewFolders_BeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            TreeNode? node = e.Node;

            if (node == null)
                return;

            if (node.Nodes.Count != 1 || node.Nodes[0].Text != "...")
            {
                return;
            }

            node.Nodes.Clear();

            string? path = node.Tag?.ToString();

            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                var dirInfo = new DirectoryInfo(path);

                // 画像のファイル名ソート用クラスを利用してフォルダーをソート
                foreach (var dir in dirInfo.GetDirectories()
                    .Where(d => (d.Attributes & FileAttributes.Hidden) == 0)
                    .OrderBy(d => d.Name, new NaturalStringComparer()))
                {
                    var childNode = new TreeNode(dir.Name)
                    {
                        Tag = dir.FullName,
                        Name = "Folder"
                    };

                    childNode.Nodes.Add("...");

                    node.Nodes.Add(childNode);
                }
            }
            catch (UnauthorizedAccessException)
            {
                // アクセスできないフォルダーは無視
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "フォルダー取得エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ============================================================
        // 最近開いたフォルダーの履歴を読み込む
        // ============================================================
        private void LoadRecentFolders()
        {
            _recentFolders.Clear();

            try
            {
                if (!File.Exists(RecentFolderFilePath))
                {
                    UpdateRecentFolderMenu();
                    return;
                }

                foreach (string line in File.ReadAllLines(RecentFolderFilePath))
                {
                    string folderPath = line.Trim();

                    if (string.IsNullOrWhiteSpace(folderPath))
                        continue;

                    // フォルダーが存在しない場合は除外
                    if (!Directory.Exists(folderPath))
                        continue;

                    // 画像ファイルがないフォルダーは除外
                    try
                    {
                        bool hasImage = Directory.EnumerateFiles(folderPath)
                            .Any(file =>
                                _validExtensions.Contains(
                                    Path.GetExtension(file).ToLowerInvariant()));

                        if (!hasImage)
                            continue;
                    }
                    catch
                    {
                        // アクセスできないフォルダーは除外
                        continue;
                    }

                    // 重複登録を防止
                    if (_recentFolders.Any(path =>
                        string.Equals(
                            path,
                            folderPath,
                            StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    _recentFolders.Add(folderPath);

                    if (_recentFolders.Count >= MaxRecentFolders)
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("最近開いたフォルダーの読み込みエラー: " + ex.Message);
            }

            // 不要な履歴を整理して保存
            SaveRecentFolders();

            UpdateRecentFolderMenu();
        }

        // ============================================================
        // 最近開いたフォルダーの履歴を保存
        // ============================================================
        private void SaveRecentFolders()
        {
            try
            {
                string? directory = Path.GetDirectoryName(RecentFolderFilePath);

                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllLines(RecentFolderFilePath, _recentFolders.Take(MaxRecentFolders));
            }
            catch (Exception ex)
            {
                Debug.WriteLine("最近開いたフォルダーの保存エラー: " + ex.Message);
            }
        }

        // ============================================================
        // 最近開いたフォルダーに追加
        // ============================================================
        private void AddRecentFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                return;

            if (!Directory.Exists(folderPath))
                return;

            try
            {
                folderPath = Path.GetFullPath(folderPath);
            }
            catch
            {
                return;
            }

            // すでに登録されている場合は削除
            _recentFolders.RemoveAll(path =>
                string.Equals(
                    path,
                    folderPath,
                    StringComparison.OrdinalIgnoreCase));

            // 先頭に追加
            _recentFolders.Insert(0, folderPath);

            // 最大10件に制限
            if (_recentFolders.Count > MaxRecentFolders)
            {
                _recentFolders.RemoveRange(
                    MaxRecentFolders,
                    _recentFolders.Count - MaxRecentFolders);
            }

            SaveRecentFolders();

            UpdateRecentFolderMenu();
        }

        // ============================================================
        // 最近開いたフォルダーのメニューを更新
        // ============================================================
        private void UpdateRecentFolderMenu()
        {
            recentfolderMenu.DropDownItems.Clear();

            // 存在するフォルダーだけ残す
            _recentFolders.RemoveAll(path => !Directory.Exists(path));

            // 履歴がない場合
            if (_recentFolders.Count == 0)
            {
                var emptyItem = new ToolStripMenuItem("履歴はありません")
                {
                    Enabled = false
                };

                recentfolderMenu.DropDownItems.Add(emptyItem);
                return;
            }

            // パスの表示文字数
            const int maxPathLength = 40;

            // 履歴をメニューに追加
            for (int i = 0; i < _recentFolders.Count; i++)
            {
                string folderPath = _recentFolders[i];

                // 表示用パスを作成
                string displayPath = folderPath;

                if (displayPath.Length > maxPathLength)
                {
                    // 先頭と末尾を残して中央を省略
                    int startLength = 25;
                    int endLength = maxPathLength - startLength - 3;

                    displayPath =
                        displayPath.Substring(0, startLength)
                        + "..."
                        + displayPath.Substring(
                            displayPath.Length - endLength);
                }

                // 番号を付ける
                string menuText = $"{i + 1}. {displayPath}";

                var item = new ToolStripMenuItem(menuText)
                {
                    Tag = folderPath,

                    // マウスを乗せたときに完全なパスを表示
                    ToolTipText = folderPath,
                    AutoToolTip = true
                };

                item.Click += RecentFolderMenuItem_Click;

                recentfolderMenu.DropDownItems.Add(item);
            }

            // 区切り線
            recentfolderMenu.DropDownItems.Add(new ToolStripSeparator());

            // 履歴をすべてクリア
            var clearItem = new ToolStripMenuItem("履歴をすべてクリア");

            clearItem.Click += (sender, e) =>
            {
                ClearRecentFolder();
            };

            recentfolderMenu.DropDownItems.Add(clearItem);

            // 整理した履歴を保存
            SaveRecentFolders();
        }

        // ============================================================
        // 最近開いたフォルダーのメニューをクリック
        // ============================================================
        private async void RecentFolderMenuItem_Click(object? sender, EventArgs e)
        {
            if (sender is not ToolStripMenuItem item)
                return;

            string? folderPath = item.Tag?.ToString();

            if (string.IsNullOrWhiteSpace(folderPath))
                return;

            if (!Directory.Exists(folderPath))
            {
                MessageBox.Show(
                    "指定されたフォルダーは存在しません。",
                    "フォルダーが見つかりません",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                LoadRecentFolders();
                return;
            }

            // フォルダーツリーで対象フォルダーを探す
            TreeNode? node = FindAndExpandTreeNode(folderPath);

            if (node != null)
            {
                // TreeViewの選択変更による二重読み込みを防止
                _suppressTreeSelectionLoad = true;

                try
                {
                    treeViewFolders.SelectedNode = node;
                    node.EnsureVisible();
                    pathTxt.Text = folderPath;
                }
                finally
                {
                    _suppressTreeSelectionLoad = false;
                }
            }
            else
            {
                pathTxt.Text = folderPath;
            }

            // フォルダーの画像一覧を読み込む
            await LoadFolderAsync(folderPath);
        }

        // ============================================================
        // 履歴をすべてクリア
        // ============================================================
        private void ClearRecentFolder()
        {
            var result = MessageBox.Show(
                "最近開いたフォルダーの履歴をすべて削除しますか？",
                "履歴のクリア",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
                return;

            try
            {
                // メモリ上の履歴をクリア
                _recentFolders.Clear();

                // 保存している履歴ファイルを削除
                if (File.Exists(RecentFolderFilePath))
                {
                    File.Delete(RecentFolderFilePath);
                }

                // メニューを更新
                UpdateRecentFolderMenu();

                /*
                MessageBox.Show(
                    "最近開いたフォルダーの履歴を削除しました。",
                    "履歴のクリア",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                */
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"履歴の削除中にエラーが発生しました。\n\n{ex.Message}",
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

        }

        // ============================================================
        // フォルダー選択
        // ============================================================
        private async void TreeViewFolders_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (_suppressTreeSelectionLoad)
                return;

            if (e.Node?.Tag == null)
                return;

            string? selectedPath = e.Node.Tag.ToString();

            if (string.IsNullOrEmpty(selectedPath))
                return;

            pathTxt.Text = selectedPath;

            await LoadFolderAsync(selectedPath);
        }

        // ============================================================
        // フォルダー読み込み
        // ============================================================
        private async Task LoadFolderAsync(string folderPath)
        {
            // 前回の読み込みをキャンセル
            _cts?.Cancel();
            int generation = Interlocked.Increment(ref _loadGeneration);
            var newCts = new CancellationTokenSource();
            _cts = newCts;
            CancellationToken token = newCts.Token;

            // 画面をクリア
            ClearImages();

            if (!Directory.Exists(folderPath))
            {
                StatusLabel1.Text = "フォルダーが存在しません。";
                printMenu.Enabled = false;
                return;
            }

            StatusLabel1.Text = "画像ファイルを検索中...";

            // 画像ファイルを検索
            List<string> files;

            try
            {
                files =
                    await Task.Run(
                        () =>
                            Directory.GetFiles(folderPath)
                                .Where(
                                    file =>
                                        _validExtensions
                                            .Contains(Path.GetExtension(file)
                                            .ToLowerInvariant()))
                                .OrderBy(
                                    file =>
                                        Path.GetFileName(file),
                                    new NaturalStringComparer())
                                .ToList(),
                        token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "画像検索エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }

            if (!IsCurrentGeneration(generation) || token.IsCancellationRequested)
            {
                return;
            }

            // 画像一覧を設定
            _imageFiles = files;

            // サムネイル一覧をクリア
            imageThumbnailViewer1.ClearImages();

            // スクロール位置を先頭へ戻す
            ResetThumbnailScroll();

            // 画像がない
            if (_imageFiles.Count == 0)
            {
                StatusLabel1.Text = "画像ファイルはありません。";
                printMenu.Enabled = false;
                return;
            }

            // 画像が1枚以上ある場合だけ履歴に追加
            AddRecentFolder(folderPath);

            // サムネイル作成開始
            StatusLabel1.Text = $"{_imageFiles.Count:N0} 枚の画像を読み込み中...";
            printMenu.Enabled = true;

            // ユーザーコントロールのレイアウトが終わってから開始
            try
            {
                BeginInvoke(
                    new Action(
                        () =>
                        {
                            if (IsDisposed ||
                                !IsHandleCreated ||
                                token.IsCancellationRequested ||
                                !IsCurrentGeneration(generation))
                            {
                                return;
                            }

                            _ = GenerateAllThumbnailsAsync(generation, token);
                        }));
            }
            catch (InvalidOperationException)
            {
                return;
            }
        }

        // ============================================================
        // 全サムネイル作成
        //
        // 今回は複雑なスクロール優先処理を使わず、
        // MagicScalerで全部高速生成する。
        // ============================================================
        private async Task GenerateAllThumbnailsAsync(int generation, CancellationToken token)
        {
            try
            {
                int count = _imageFiles.Count;
                int thumbnailSize = (int)numThumbnailSize.Value;
                const int batchSize = 32;

                for (int batchStart = 0; batchStart < count; batchStart += batchSize)
                {
                    if (token.IsCancellationRequested || !IsCurrentGeneration(generation) || _isClosing)
                    {
                        return;
                    }

                    int batchEnd = Math.Min(batchStart + batchSize, count);

                    int batchCount = batchEnd - batchStart;

                    // ------------------------------------------------
                    // 配列の各要素は画像番号と対応する。
                    // 並列処理でも安全。
                    // ------------------------------------------------

                    Image?[] generatedImages = new Image?[batchCount];

                    await Task.Run(
                        () =>
                        {
                            Parallel.For(0, batchCount, new ParallelOptions
                            {
                                MaxDegreeOfParallelism = GetMaxParallel(),
                                CancellationToken = token
                            },
                                i =>
                                {
                                    int imageIndex = batchStart + i;
                                    if (token.IsCancellationRequested)
                                        return;

                                    if (imageIndex < 0 || imageIndex >= _imageFiles.Count)
                                    {
                                        return;
                                    }

                                    string filePath = _imageFiles[imageIndex];
                                    Image? thumbnail = CreateThumbnail(filePath, thumbnailSize, thumbnailSize);
                                    generatedImages[i] = thumbnail;
                                });
                        },
                        token);

                    // ------------------------------------------------
                    // UIへ追加するデータを作成
                    // ------------------------------------------------
                    var thumbnails = new List<ThumbnailData>();
                    for (int i = 0; i < batchCount; i++)
                    {
                        Image? thumbnail = generatedImages[i];
                        if (thumbnail == null)
                            continue;
                        thumbnails.Add(new ThumbnailData(batchStart + i, thumbnail));
                    }

                    // ------------------------------------------------
                    // ImageListへ追加
                    // ------------------------------------------------
                    await AddThumbnailBatchAsync(thumbnails, generation, token);

                    // ------------------------------------------------
                    // UIが最新状態なら表示を更新
                    // ------------------------------------------------
                    if (token.IsCancellationRequested || !IsCurrentGeneration(generation))
                    {
                        return;
                    }
                }

                if (!token.IsCancellationRequested && IsCurrentGeneration(generation))
                {
                    StatusLabel1.Text = $"サムネイル読み込み完了　{count:N0} 枚";

                    // サムネイル表示を更新
                    imageThumbnailViewer1.Invalidate();
                    imageThumbnailViewer1.Update();

                }
            }
            catch (OperationCanceledException)
            {
                // フォルダー変更などによるキャンセルは正常
            }
            catch (Exception ex)
            {
                if (!IsDisposed && IsHandleCreated && !token.IsCancellationRequested)
                {
                    try
                    {
                        BeginInvoke(
                            new Action(
                                () =>
                                {
                                    MessageBox.Show(
                                        ex.Message,
                                        "サムネイル作成エラー",
                                        MessageBoxButtons.OK,
                                        MessageBoxIcon.Error);
                                }));
                    }
                    catch
                    {
                        // 終了処理中は無視
                    }
                }
            }
        }

        // ============================================================
        // サムネイルを一括追加
        // ============================================================
        private async Task AddThumbnailBatchAsync(
            List<ThumbnailData> thumbnails,
            int generation,
            CancellationToken token)
        {
            if (thumbnails.Count == 0)
                return;

            if (token.IsCancellationRequested ||
                !IsCurrentGeneration(generation) ||
                IsDisposed ||
                !IsHandleCreated)
            {
                DisposeThumbnails(thumbnails);
                return;
            }

            bool ownershipTransferred = false;

            try
            {
                await InvokeAsync(
                    () =>
                    {
                        if (IsDisposed ||
                            !IsCurrentGeneration(generation) ||
                            token.IsCancellationRequested)
                        {
                            return;
                        }

                        // ------------------------------------------------
                        // imageThumbnailViewerへ直接追加
                        // ------------------------------------------------
                        foreach (ThumbnailData data in thumbnails)
                        {
                            if (data.Index < 0 ||
                                data.Index >= _imageFiles.Count)
                            {
                                continue;
                            }

                            imageThumbnailViewer1.AddImage(
                                data.Thumbnail,
                                _imageFiles[data.Index]);
                        }

                        // 画像の所有権をimageThumbnailViewerへ移譲
                        ownershipTransferred = true;

                        // ------------------------------------------------
                        // 読み込み状況を表示
                        // ------------------------------------------------
                        int processed = imageThumbnailViewer1.ImageCount;

                        StatusLabel1.Text =
                            $"サムネイル読み込み中... " +
                            $"{processed:N0} / " +
                            $"{_imageFiles.Count:N0} 枚";

                        // 表示を更新
                        imageThumbnailViewer1.Invalidate();
                        imageThumbnailViewer1.Update();
                    });
            }
            catch
            {
                // フォーム終了などによる反映失敗は無視
            }
            finally
            {
                if (!ownershipTransferred)
                {
                    DisposeThumbnails(thumbnails);
                }
            }
        }


        // ============================================================
        // InvokeAsync
        // UIスレッドで処理を実行する。
        // ============================================================

        private Task InvokeAsync(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return Task.CompletedTask;
            }

            var tcs = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);

            try
            {
                BeginInvoke(
                    new Action(
                        () =>
                        {
                            try
                            {
                                if (!IsDisposed)
                                {
                                    action();
                                }

                                tcs.TrySetResult(null);
                            }
                            catch (Exception ex)
                            {
                                tcs.TrySetException(ex);
                            }
                        }));
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }

            return tcs.Task;
        }

        // ============================================================
        // ThumbnailData
        // ============================================================

        private sealed class ThumbnailData
        {
            // 元画像の番号
            public int Index { get; }

            // サムネイル
            public Image Thumbnail { get; }

            public ThumbnailData(int index, Image thumbnail)
            {
                Index = index;
                Thumbnail = thumbnail;
            }
        }

        // ============================================================
        // サムネイル破棄
        // ============================================================

        private void DisposeThumbnails(IEnumerable<ThumbnailData> thumbnails)
        {
            foreach (ThumbnailData data in thumbnails)
            {
                try
                {
                    data.Thumbnail.Dispose();
                }
                catch
                {
                    // 破棄時の例外は無視
                }
            }
        }

        // ============================================================
        // 並列数
        // ============================================================

        private int GetMaxParallel()
        {
            return Math.Min(Environment.ProcessorCount, 8);
        }

        // ============================================================
        // 現在の世代かどうか
        // ============================================================

        private bool IsCurrentGeneration(int generation)
        {
            return generation == Volatile.Read(ref _loadGeneration);
        }

        // ============================================================
        // サムネイル作成本体
        // MagicScalerを使用して高速に画像を縮小する
        // ============================================================
        private Image? CreateThumbnail(string filePath, int width, int height)
        {
            Bitmap? bitmap = null;

            try
            {
                using var inputStream = new FileStream(
                    filePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read);

                using var outputStream = new MemoryStream();

                var settings = new ProcessImageSettings
                {
                    Width = width,
                    Height = height,
                    ResizeMode = CropScaleMode.Max
                };

                MagicImageProcessor.ProcessImage(
                    inputStream,
                    outputStream,
                    settings);

                outputStream.Position = 0;

                using var resizedImage = Image.FromStream(outputStream, false, false);

                // アルファチャンネル付きBitmapを作成
                bitmap = new Bitmap(
                    width,
                    height,
                    System.Drawing.Imaging.PixelFormat.Format32bppArgb);

                using (var g = Graphics.FromImage(bitmap))
                {
                    // 背景を透明にする
                    g.Clear(Color.Transparent);

                    float scale = Math.Min(
                        (float)width / resizedImage.Width,
                        (float)height / resizedImage.Height);

                    int drawWidth = (int)(resizedImage.Width * scale);
                    int drawHeight = (int)(resizedImage.Height * scale);

                    int x = (width - drawWidth) / 2;
                    int y = (height - drawHeight) / 2;

                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;

                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    g.DrawImage(
                        resizedImage,
                        new Rectangle(x, y, drawWidth, drawHeight));
                }

                return bitmap;
            }
            catch
            {
                bitmap?.Dispose();
                return null;
            }
        }

        // ============================================================
        // 画像表示をクリア
        // ============================================================
        private void ClearImages()
        {
            // サムネイルをクリア
            imageThumbnailViewer1.ClearImages();

            // 画像ファイル一覧をクリア
            _imageFiles.Clear();
        }

        // ============================================================
        // サムネイルサイズ変更
        // ============================================================

        private async void NumThumbnailSize_ValueChanged(object? sender, EventArgs e)
        {
            int newSize = (int)numThumbnailSize.Value;

            // 現在の読み込みをキャンセル
            _cts?.Cancel();

            // サイズ変更
            imageThumbnailViewer1.ThumbnailSize = newSize;

            // 一旦クリア
            ClearImages();

            // 現在のフォルダー
            string? selectedPath = treeViewFolders.SelectedNode?.Tag?.ToString();

            if (string.IsNullOrEmpty(selectedPath))
            {
                return;
            }

            await LoadFolderAsync(selectedPath);
        }

        // ============================================================
        // パス入力欄でEnter
        // ============================================================

        private void PathTxt_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
                return;

            e.SuppressKeyPress = true;

            string path = pathTxt.Text.Trim();

            if (string.IsNullOrEmpty(path))
                return;

            if (!Directory.Exists(path))
            {
                MessageBox.Show(
                    "指定されたフォルダーが存在しません。",
                    "フォルダーが見つかりません",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            TreeNode? node = FindAndExpandTreeNode(path);

            if (node == null)
            {
                MessageBox.Show(
                    "指定されたフォルダーをTreeViewで表示できません。",
                    "フォルダーが見つかりません",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            treeViewFolders.SelectedNode = node;

            node.EnsureVisible();
        }

        // ============================================================
        // 指定されたパスまでTreeViewを展開して探す
        // ============================================================
        private TreeNode? FindAndExpandTreeNode(string targetPath)
        {
            string fullPath;

            try
            {
                fullPath = Path.GetFullPath(targetPath).TrimEnd(Path.DirectorySeparatorChar);
            }
            catch
            {
                return null;
            }

            string root = Path.GetPathRoot(fullPath) ?? "";

            if (string.IsNullOrEmpty(root))
                return null;

            TreeNode? currentNode = null;

            foreach (TreeNode node in treeViewFolders.Nodes)
            {
                string? nodePath = node.Tag?.ToString();

                if (string.Equals(
                    nodePath,
                    root,
                    StringComparison.OrdinalIgnoreCase))
                {
                    currentNode = node;
                    break;
                }
            }

            if (currentNode == null)
                return null;

            if (string.Equals(fullPath.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                return currentNode;
            }

            string relativePath = fullPath.Substring(root.Length);

            string[] parts =
                relativePath.Split(
                    Path.DirectorySeparatorChar,
                    StringSplitOptions
                        .RemoveEmptyEntries);

            foreach (string part in parts)
            {
                currentNode.Expand();

                TreeNode? nextNode = null;

                foreach (TreeNode child in currentNode.Nodes)
                {
                    string? childPath = child.Tag?.ToString();

                    if (string.Equals(
                        childPath,
                        Path.Combine(
                            currentNode.Tag?
                                .ToString() ?? "",
                            part),
                        StringComparison
                            .OrdinalIgnoreCase))
                    {
                        nextNode = child;
                        break;
                    }
                }

                if (nextNode == null)
                    return null;

                currentNode = nextNode;
            }

            return currentNode;
        }

        // ============================================================
        // Form3から数字キーの情報取得を依頼されたとき
        // ============================================================
        public void ExecuteImageInfoKey(int number)
        {
            CopyImageInfo(number);
        }

        // ============================================================
        // 数字キーに対応した処理
        // ============================================================
        private void CopyImageInfo(int number)
        {
            // imageThumbnailViewer の選択番号を取得
            int selectedIndex = imageThumbnailViewer1.SelectedIndex;

            if (selectedIndex < 0 ||
                selectedIndex >= _imageFiles.Count)
            {
                return;
            }

            if (selectedIndex < 0 || selectedIndex >= _imageFiles.Count)
            {
                return;
            }

            string fullPath = _imageFiles[selectedIndex];

            if (string.IsNullOrEmpty(fullPath))
                return;

            try
            {
                switch (number)
                {
                    case 1: // フルパス
                        {
                            Clipboard.SetText(fullPath);
                            logTxt.Text =
                                "フルパスをコピーしました:" +
                                Environment.NewLine +
                                fullPath;
                            break;
                        }

                    case 2: // ファイル名
                        {
                            string fileName = Path.GetFileName(fullPath);
                            Clipboard.SetText(fileName);
                            logTxt.Text =
                                "ファイル名をコピーしました:" +
                                Environment.NewLine +
                                fileName;
                            break;
                        }

                    case 3: // フォルダーパス
                        {
                            string folderPath = Path.GetDirectoryName(fullPath) ?? "";
                            Clipboard.SetText(folderPath);
                            logTxt.Text =
                                "フォルダーパスをコピーしました:" +
                                Environment.NewLine +
                                folderPath;
                            break;
                        }

                    case 4: // 画像
                        {
                            using (Image sourceImage = Image.FromFile(fullPath))
                            {
                                using (Bitmap bitmap = new Bitmap(sourceImage))
                                {
                                    Clipboard.SetImage(new Bitmap(bitmap));
                                }
                            }
                            logTxt.Text =
                                "画像をコピーしました:" +
                                Environment.NewLine +
                                fullPath;
                            break;
                        }

                    case 5: // 拡張子
                        {
                            string extension = Path.GetExtension(fullPath);
                            Clipboard.SetText(extension);
                            logTxt.Text =
                                "拡張子をコピーしました:" +
                                Environment.NewLine +
                                extension;
                            break;
                        }

                    case 6: // ファイルサイズ
                        {
                            FileInfo fileInfo = new FileInfo(fullPath);
                            string fileSize = FormatFileSize(fileInfo.Length);
                            Clipboard.SetText(fileSize);
                            logTxt.Text =
                                "ファイルサイズをコピーしました:" +
                                Environment.NewLine +
                                fileSize;
                            break;
                        }

                    case 7: // 画像サイズ
                        {
                            using (Image image = Image.FromFile(fullPath))
                            {
                                string imageSize = $"{image.Width} × {image.Height}";
                                Clipboard.SetText(imageSize);
                                logTxt.Text =
                                    "画像サイズをコピーしました:" +
                                    Environment.NewLine +
                                    imageSize;
                            }
                            break;
                        }

                    case 8: // 更新日時
                        {
                            FileInfo updateInfo = new FileInfo(fullPath);
                            string updateDate = updateInfo.LastWriteTime.ToString("yyyy/MM/dd HH:mm:ss");
                            Clipboard.SetText(updateDate);
                            logTxt.Text =
                                "更新日時をコピーしました:" +
                                Environment.NewLine +
                                updateDate;
                            break;
                        }

                    case 9: // 作成日時
                        {
                            FileInfo createInfo = new FileInfo(fullPath);
                            string createDate = createInfo.CreationTime.ToString("yyyy/MM/dd HH:mm:ss");
                            Clipboard.SetText(createDate);
                            logTxt.Text =
                                "作成日時をコピーしました:" +
                                Environment.NewLine +
                                createDate;
                            break;
                        }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "クリップボードエラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ============================================================
        // ファイルサイズ取得
        // ============================================================

        private string FormatFileSize(long bytes)
        {
            if (bytes < 1024)
                return $"{bytes:N0} bytes";

            if (bytes < 1024 * 1024)
            {
                return
                    $"{bytes / 1024.0:N2} KB";
            }

            if (bytes < 1024L * 1024L * 1024L)
            {
                return
                    $"{bytes / (1024.0 * 1024.0):N2} MB";
            }

            return
                $"{bytes / (1024.0 * 1024.0 * 1024.0):N2} GB";
        }

        // ============================================================
        // サムネイル画像クリックで画像情報をlogTxtに表示
        // ============================================================
        private void ShowImageInfo(string filePath)
        {
            if (!File.Exists(filePath))
            {
                logTxt.Text = "ファイルが見つかりません。";
                return;
            }

            FileInfo fileInfo = new FileInfo(filePath);

            string imageSize = "";

            try
            {
                using Image image = Image.FromFile(filePath);

                imageSize =
                    $"{image.Width} × {image.Height}";
            }
            catch
            {
                imageSize = "取得できません";
            }

            logTxt.Text =
                $"【ファイル情報】\r\n" +
                $"ファイル名：{fileInfo.Name}\r\n" +
                $"場所：{fileInfo.FullName}\r\n" +
                $"ファイルサイズ：{FormatFileSize(fileInfo.Length)}\r\n" +
                $"画像サイズ：{imageSize}\r\n" +
                $"作成日時：{fileInfo.CreationTime:yyyy/MM/dd HH:mm:ss}\r\n" +
                $"更新日時：{fileInfo.LastWriteTime:yyyy/MM/dd HH:mm:ss}";
        }

        // ============================================================
        // コンテキストメニュー表示前
        // ============================================================
        private void ConMenu1_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            // マウス位置をimageThumbnailViewerの座標に変換
            Point point = imageThumbnailViewer1.PointToClient(Cursor.Position);

            // マウス位置のサムネイル番号を取得
            int index = imageThumbnailViewer1.GetThumbnailIndexAt(point);

            // 画像がない場所ならメニューを表示しない
            if (index < 0)
            {
                e.Cancel = true;
                return;
            }

            // 右クリックした画像を選択
            imageThumbnailViewer1.SelectImage(index, false);
        }

        // ============================================================
        // コンテキストメニューから画像情報を取得
        //
        // number
        //   1 = フルパス
        //   2 = ファイル名
        //   3 = パス
        //   4 = 画像そのもの
        //   5 = 拡張子
        //   6 = ファイルサイズ
        //   7 = 画像サイズ
        //   8 = 更新日時
        //   9 = 作成日時
        // ============================================================

        // 1 = フルパス
        private void ConTxtMenu1_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(1);
        }

        // 2 = ファイル名
        private void ConTxtMenu2_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(2);
        }

        // 3 = パス
        private void ConTxtMenu3_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(3);
        }

        // 4 = 画像そのもの
        private void ConTxtMenu4_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(4);
        }

        // 5 = 拡張子
        private void ConTxtMenu5_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(5);
        }

        // 6 = ファイルサイズ
        private void ConTxtMenu6_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(6);
        }

        // 7 = 画像サイズ
        private void ConTxtMenu7_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(7);
        }

        // 8 = 更新日時
        private void ConTxtMenu8_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(8);
        }

        // 9 = 作成日時
        private void ConTxtMenu9_Click(object? sender, EventArgs e)
        {
            CopyImageInfo(9);
        }

        // ============================================================
        // Form3が閉じられた
        // ============================================================
        private void PreviewForm_FormClosed(object? sender, FormClosedEventArgs e)
        {
            _previewForm = null;
        }

        // ============================================================
        // フォーム終了時
        // ============================================================
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            // 最後に表示していたフォルダーを保存
            try
            {
                string? selectedPath = treeViewFolders.SelectedNode?.Tag?.ToString();

                if (!string.IsNullOrEmpty(selectedPath) && Directory.Exists(selectedPath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(LastFolderFilePath)!);

                    File.WriteAllText(LastFolderFilePath, selectedPath);
                }

                // サムネイルサイズを保存
                SaveThumbnailSizeSetting();
            }
            catch
            {
                // 終了時の保存失敗は無視
            }

            // 終了処理
            _isClosing = true;
            Interlocked.Increment(ref _loadGeneration);
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            base.OnFormClosed(e);
        }

        // ============================================================
        // 終了
        // ============================================================
        private void exitMenu_Click(object sender, EventArgs e)
        {
            Close();
        }

        // ============================================================
        // バージョン情報
        // ============================================================
        private void verMenu_Click(object sender, EventArgs e)
        {
            using (var aboutform = new Form2())
            {
                aboutform.ShowDialog(this);
            }
        }

        // ============================================================
        // フォルダーパスのテキストボックスをクリックすると全選択
        // 全選択中に再クリックしたら、全選択を解除
        // ============================================================
        private void pathTxt_Click(object sender, EventArgs e)
        {

            if (pathTxtselectAllOnClick)
            {
                pathTxt.SelectAll();
                pathTxtselectAllOnClick = false;
            }
        }

        // ============================================================
        // パス(pathTxt)からフォーカスが離れたとき
        // ============================================================
        private void pathTxt_Leave(object sender, EventArgs e)
        {
            pathTxtselectAllOnClick = true;
        }

        // ============================================================
        // 設定ファイル保存フォルダーを開く
        // ============================================================
        private void SettingFolderMenu_Click(object sender, EventArgs e)
        {
            try
            {
                // 設定ファイルの保存フォルダーを取得
                string? folderPath = Path.GetDirectoryName(LastFolderFilePath);

                if (string.IsNullOrEmpty(folderPath))
                    return;

                // フォルダーが存在するか確認
                if (!Directory.Exists(folderPath))
                {
                    MessageBox.Show(
                        "設定フォルダーが見つかりません。",
                        "確認",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    return;
                }

                // エクスプローラーで開く
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{folderPath}\"",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"設定フォルダーを開けませんでした。\r\n\r\n{ex.Message}",
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ============================================================
        // フォルダーツリーを更新
        // ============================================================
        private void RefreshFolderTree()
        {
            // 現在選択しているフォルダーのパスを保存
            string? currentPath = treeViewFolders.SelectedNode?.Tag?.ToString();

            // フォルダーツリーを再構築
            LoadDriveNodes();

            // 現在のフォルダーを復元
            if (!string.IsNullOrEmpty(currentPath))
            {
                TreeNode? restoredNode = FindAndExpandTreeNode(currentPath);

                // フォルダーがまだ存在している
                if (restoredNode != null)
                {
                    treeViewFolders.SelectedNode = restoredNode;

                    restoredNode.EnsureVisible();

                    pathTxt.Text = currentPath;

                    _ = LoadFolderAsync(currentPath);

                    return;
                }

                // フォルダーが削除・移動されていた場合
                // 親フォルダーへ移動
                try
                {
                    string? parentPath = Directory.GetParent(currentPath)?.FullName;

                    if (!string.IsNullOrEmpty(parentPath))
                    {
                        TreeNode? parentNode = FindAndExpandTreeNode(parentPath);

                        if (parentNode != null)
                        {
                            treeViewFolders.SelectedNode = parentNode;

                            parentNode.EnsureVisible();

                            pathTxt.Text = parentPath;

                            _ = LoadFolderAsync(parentPath);

                            return;
                        }
                    }
                }
                catch
                {
                    // 無視
                }
            }
        }

        // ============================================================
        // フォルダー更新
        // ============================================================
        private void folderUpdate_Click(object sender, EventArgs e)
        {
            RefreshFolderTree();
        }

        // ============================================================
        // 使い方
        // ============================================================
        private void useMenu_Click(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "使い方.pdf",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
#if DEBUG
                MessageBox.Show("外部アプリで開けませんでした。\n" + ex.Message, "外部アプリオープン失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
#else
                MessageBox.Show("外部アプリで開けませんでした。", "外部アプリオープン失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Debug.WriteLine(ex.ToString());
#endif
            }
        }

        // ============================================================
        // 一覧印刷フォームを開く
        // ============================================================
        private void printMenu_Click(object sender, EventArgs e)
        {
            // 画像が読み込まれていない場合は処理しない
            if (_imageFiles == null || _imageFiles.Count == 0)
            {
                MessageBox.Show("印刷対象の画像がありません。", "案内", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Form4 に現在保持している画像ファイルリスト (_imageFiles) を渡して表示
            using (var form4 = new Form4(_imageFiles))
            {
                form4.ShowDialog(this);
            }
        }

        // ============================================================
        // Form3で表示画像が変更された
        // ============================================================
        private void PreviewForm_ImageChanged(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return;

            int index = _imageFiles.FindIndex(
                file => string.Equals(
                    file,
                    imagePath,
                    StringComparison.OrdinalIgnoreCase));

            if (index < 0 || index >= _imageFiles.Count)
                return;

            if (index >= imageThumbnailViewer1.ImageCount)
                return;

            // imageThumbnailViewerの選択状態とスクロール位置を同期
            imageThumbnailViewer1.SelectImage(index, true);

            // 画像情報を表示
            ShowImageInfo(_imageFiles[index]);
        }

        // ============================================================
        // splitContainer1.Panel1(左パネル)と情報ボックスのメニュー状態を更新
        // ============================================================
        private void UpdateFolderPanelVertical()
        {
            foldertreeMenu.Checked = !splitContainer1.Panel1Collapsed;
            infoboxMenu.Checked = !splitContainer2.Panel2Collapsed;
        }

        // ============================================================
        // フォルダーツリーの表示・非表示を切り替える
        // ============================================================
        private void ToggleFolderPanelHorizontal1()
        {
            splitContainer1.Panel1Collapsed = !splitContainer1.Panel1Collapsed;

            UpdateFolderPanelVertical();
        }

        // ============================================================
        // 情報ボックスの表示・非表示を切り替える
        // ============================================================
        private void ToggleFolderPanelHorizontal2()
        {
            splitContainer2.Panel2Collapsed = !splitContainer2.Panel2Collapsed;

            UpdateFolderPanelVertical();
        }

        // ============================================================
        // form1のキーダウン処理
        // ============================================================
        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            // Ctrl + F：フォルダーツリーの表示・非表示
            if (e.Control && e.KeyCode == Keys.F)
            {
                ToggleFolderPanelHorizontal1();

                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            // Ctrl + I：情報ボックスの表示・非表示
            if (e.Control && e.KeyCode == Keys.I)
            {
                ToggleFolderPanelHorizontal2();

                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            // Ctrl + B:ブックマークに登録(Form7)
            if (e.Control && e.KeyCode == Keys.B)
            {
                addBookMarkMenu_Click(sender, EventArgs.Empty);

                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            // Ctrl + E:ブックマークの整理(Form8)
            if (e.Control && e.KeyCode == Keys.E)
            {
                bookMarkOrganizeMenu_Click(sender, EventArgs.Empty);

                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

        }

        // ============================================================
        // フォルダーツリーをクリックしたとき
        // ============================================================
        private void foldertreeMenu_Click(object sender, EventArgs e)
        {
            ToggleFolderPanelHorizontal1();
        }

        // ============================================================
        // 情報ボックスをクリックしたとき
        // ============================================================
        private void infoboxMenu_Click(object sender, EventArgs e)
        {
            ToggleFolderPanelHorizontal2();
        }

        // ============================================================
        // 元の位置とサイズを保存
        // ============================================================
        private void SaveOriginalLayout()
        {
            if (layoutSaved || _previewForm == null || _previewForm.IsDisposed)
            {
                return;
            }

            form1OriginalBounds = this.Bounds;
            form3OriginalBounds = _previewForm.Bounds;

            form1OriginalWindowState = this.WindowState;
            form3OriginalWindowState = _previewForm.WindowState;

            layoutSaved = true;
        }

        // ============================================================
        // 左右配置
        // ============================================================
        private void LeftRightLayout_Click(object sender, EventArgs e)
        {
            if (_previewForm == null || _previewForm.IsDisposed)
            {
                MessageBox.Show("画像ビューが開かれていません。", "確認", MessageBoxButtons.OK);
                return;
            }

            SaveOriginalLayout();

            Rectangle area = Screen.FromControl(this).WorkingArea;
            int leftWidth = area.Width / 2;

            // 最大化状態を解除してから位置・サイズを設定
            this.WindowState = FormWindowState.Normal;
            _previewForm.WindowState = FormWindowState.Normal;

            this.StartPosition = FormStartPosition.Manual;
            _previewForm.StartPosition = FormStartPosition.Manual;

            // Form1を左半分に配置
            this.Bounds = new Rectangle(
                area.Left,
                area.Top,
                leftWidth,
                area.Height);

            // Form3を右半分に配置
            _previewForm.Bounds = new Rectangle(
                area.Left + leftWidth,
                area.Top,
                area.Width - leftWidth,
                area.Height);

            this.Activate();
        }

        // ============================================================
        // 上下配置
        // ============================================================
        private void TopBottomLayout_Click(object sender, EventArgs e)
        {
            if (_previewForm == null || _previewForm.IsDisposed)
            {
                MessageBox.Show("画像ビューが開かれていません。", "確認", MessageBoxButtons.OK);
                return;
            }

            SaveOriginalLayout();

            Rectangle area = Screen.FromControl(this).WorkingArea;
            int topHeight = area.Height / 2;

            // 最大化状態を解除してから位置・サイズを設定
            this.WindowState = FormWindowState.Normal;
            _previewForm.WindowState = FormWindowState.Normal;

            this.StartPosition = FormStartPosition.Manual;
            _previewForm.StartPosition = FormStartPosition.Manual;

            // Form1を上半分に配置
            this.Bounds = new Rectangle(
                area.Left,
                area.Top,
                area.Width,
                topHeight);

            // Form3を下半分に配置
            _previewForm.Bounds = new Rectangle(
                area.Left,
                area.Top + topHeight,
                area.Width,
                area.Height - topHeight);

            this.Activate();
        }

        // ============================================================
        // 配置解除：配置変更前の位置・サイズに戻す
        // ============================================================
        private void LayoutReset_Click(object sender, EventArgs e)
        {
            if (_previewForm == null || _previewForm.IsDisposed)
            {
                MessageBox.Show("画像ビューが開かれていません。", "確認", MessageBoxButtons.OK);
                return;
            }

            if (!layoutSaved)
                return;

            // まず通常状態に戻す
            this.WindowState = FormWindowState.Normal;
            _previewForm.WindowState = FormWindowState.Normal;

            // 保存しておいた位置・サイズを復元
            this.Bounds = form1OriginalBounds;
            _previewForm.Bounds = form3OriginalBounds;

            // 元が最大化されていた場合は最大化に戻す
            this.WindowState = form1OriginalWindowState;
            _previewForm.WindowState = form3OriginalWindowState;

            layoutSaved = false;
        }

        // ============================================================
        // TreeView(treeViewFolders)の自前描画
        // ============================================================
        private void treeViewFolders_DrawNode(object? sender, DrawTreeNodeEventArgs e)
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
            bool isSelected = (treeViewFolders.SelectedNode == e.Node);

            // 背景色
            Color backColor;

            // 行全体の描画範囲
            // x座標、Y座標、幅、高さ を指定
            Rectangle rowRect = new Rectangle(
                0, // x座標(左端から塗る)
                e.Bounds.Top, // y座標(今描画しているフォルダーの上端)
                treeViewFolders.Width - 1, // 幅(TreeViewの全幅)
                treeViewFolders.ItemHeight - 1 // 高さ(TreeViewの全高)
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
            else if (e.Node == hoverNode)
            {
                // ホバー色(グレー)
                backColor = Color.DimGray;
                //backColor = Color.FromArgb(200, 200, 200);

            }
            // 選択もホバーもしてない
            else
            {
                // TreeView通常背景色を使う
                backColor = treeViewFolders.BackColor;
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
                int midY = e.Bounds.Top + treeViewFolders.ItemHeight / 2;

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
                    e.Bounds.Y + (treeViewFolders.ItemHeight - 10) / 2,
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

            // --- ノードアイコン描画 ----------------
            // ノードの種類に応じたアイコンを取得
            Image icon = GetFolderTreeIcon(
                e.Node.Tag?.ToString() ?? "",
                e.Node.Name);

            // アイコンの表示サイズ
            int iconSize = 24;

            // アイコンの表示位置
            Rectangle iconRect = new Rectangle(
                e.Bounds.X + 2,
                e.Bounds.Y + (treeViewFolders.ItemHeight - iconSize) / 2,
                iconSize,
                iconSize
            );

            // アイコンを描画
            g.DrawImage(icon, iconRect);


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
            else if (e.Node == hoverNode)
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
            Font baseFont = e.Node.NodeFont ?? treeViewFolders.Font;

            // 選択中なら太字、それ以外は通常
            FontStyle fontStyle = isSelected
                ? baseFont.Style | FontStyle.Bold
                : baseFont.Style;

            // 描画位置
            //int textX = e.Bounds.X + 5;
            int textX = e.Bounds.X + 22;

            // 文字描画範囲(上下中央用Rect)
            Rectangle textRect = new Rectangle(
                //e.Bounds.X + 20,
                textX,
                e.Bounds.Y,
                //e.Bounds.Width + e.Bounds.X,
                treeViewFolders.Width - textX - 4,
                treeViewFolders.ItemHeight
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
        // TreeView(treeViewFolders)の余白部分をクリックしても行を選択
        // ============================================================
        private void treeViewFolders_MouseDown(object? sender, MouseEventArgs e)
        {
            TreeNode? node = treeViewFolders.GetNodeAt(e.Location);

            if (node == null)
                return;

            // 右クリックの場合
            if (e.Button == MouseButtons.Right)
            {
                // 右クリックしたノードを記憶
                contextMenuNode = node;

                // 右クリックしたノードを選択
                treeViewFolders.SelectedNode = node;

                return;
            }

            if (e.Button != MouseButtons.Left)
                return;

            // クリック前に選択されていたノードを取得
            bool isAlreadySelected = (treeViewFolders.SelectedNode == node);

            // 対象ノードを選択
            treeViewFolders.SelectedNode = node;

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
        // TreeView(treeViewFolders)のマウスホバー
        // ============================================================
        private void treeViewFolders_MouseMove(object sender, MouseEventArgs e)
        {
            var node = treeViewFolders.GetNodeAt(e.Location);

            // マウスホバーで薄く塗る
            if (hoverNode != node)
            {
                hoverNode = node;
                treeViewFolders.Invalidate();
            }
        }

        // ============================================================
        // TreeViewからマウスが離れたとき
        // ============================================================
        private void treeViewFolders_MouseLeave(object sender, EventArgs e)
        {
            // ホバー状態を解除
            if (hoverNode != null)
            {
                hoverNode = null;

                // 再描画
                treeViewFolders.Invalidate();
            }
        }

        // ============================================================
        // フォルダーツリー右クリ(エクスプローラーで開く)
        // ============================================================
        private void explorerOpen_Click(object sender, EventArgs e)
        {
            try
            {
                // 右クリックしたノードのパスを取得
                string? path = contextMenuNode?.Tag?.ToString();

                if (string.IsNullOrWhiteSpace(path))
                    return;

                string? folderPath;

                if (Directory.Exists(path))
                {
                    // フォルダーパスの場合
                    folderPath = path;
                }
                else
                {
                    // ファイルパスの場合は親フォルダー
                    folderPath = Path.GetDirectoryName(path);
                }

                if (!string.IsNullOrEmpty(folderPath) &&
                    Directory.Exists(folderPath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"\"{folderPath}\"",
                        UseShellExecute = true
                    });
                }
                else
                {
                    MessageBox.Show(
                        "指定されたフォルダーが見つかりません。",
                        "確認",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"フォルダーを開けませんでした。\r\n\r\n{ex.Message}",
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

        }

        // ============================================================
        // フォルダーツリー右クリ(パスをコピー)
        // ============================================================
        private void pathCopy_Click(object sender, EventArgs e)
        {
            try
            {
                // 右クリックしたノードのパスを取得
                string? path = contextMenuNode?.Tag?.ToString();

                if (string.IsNullOrWhiteSpace(path))
                    return;

                // クリップボードにコピー
                Clipboard.SetText(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"パスをコピーできませんでした。\r\n\r\n{ex.Message}",
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ============================================================
        // フォルダーツリー右クリ(更新)
        // ============================================================
        private void reLoad_Click(object sender, EventArgs e)
        {
            RefreshFolderTree();
        }

        // ============================================================
        // imageThumbnailViewer で画像が選択された
        // ============================================================
        private void ImageThumbnailViewer1_ImageSelected(object? sender, ThumbnailSelectedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.FilePath))
                return;

            int index = _imageFiles.FindIndex(
                file => string.Equals(
                    file,
                    e.FilePath,
                    StringComparison.OrdinalIgnoreCase));

            if (index < 0 || index >= _imageFiles.Count)
                return;

            if (index >= imageThumbnailViewer1.ImageCount)
                return;

            // 画像情報を表示
            ShowImageInfo(_imageFiles[index]);

            // Form3が開いている場合は表示画像を切り替える
            if (_previewForm != null && !_previewForm.IsDisposed)
            {
                _previewForm.SetImage(_imageFiles[index]);

                if (_previewForm.WindowState == FormWindowState.Minimized)
                    _previewForm.WindowState = FormWindowState.Maximized;

                if (!_previewForm.Visible)
                    _previewForm.Show(this);

                _previewForm.Activate();
            }
        }

        // ============================================================
        // imageThumbnailViewer で画像がダブルクリックされた
        // ============================================================
        private void ImageThumbnailViewer1_ImageDoubleClicked(object? sender, ThumbnailSelectedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.FilePath))
                return;

            // Form1側の画像番号を検索
            int index = _imageFiles.FindIndex(
                file => string.Equals(
                    file,
                    e.FilePath,
                    StringComparison.OrdinalIgnoreCase));

            if (index < 0 || index >= imageThumbnailViewer1.ImageCount)
                return;

            // 選択状態と表示位置を同期
            imageThumbnailViewer1.SelectImage(index, true);

            // Form3で画像を表示
            OpenImageInPreview(e.FilePath);
        }

        // ============================================================
        // imageThumbnailViewer のキー取得
        // ============================================================
        private void ImageThumbnailViewer1_KeyDown(object? sender, KeyEventArgs e)
        {
            // Enterキー：選択画像をForm3で表示
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;

                int index = imageThumbnailViewer1.SelectedIndex;

                if (index >= 0 && index < _imageFiles.Count)
                {
                    string filePath = _imageFiles[index];

                    if (File.Exists(filePath))
                    {
                        OpenImageInPreview(filePath);
                    }
                }

                return;
            }

            // 矢印キーは imageThumbnailViewer 側で処理する
            // 選択変更イベントから画像情報とForm3も同期される
            if (e.KeyCode == Keys.Up ||
                e.KeyCode == Keys.Down ||
                e.KeyCode == Keys.Left ||
                e.KeyCode == Keys.Right)
            {
                return;
            }

            // 数字キー取得
            int number = e.KeyCode switch
            {
                Keys.D1 or Keys.NumPad1 => 1,
                Keys.D2 or Keys.NumPad2 => 2,
                Keys.D3 or Keys.NumPad3 => 3,
                Keys.D4 or Keys.NumPad4 => 4,
                Keys.D5 or Keys.NumPad5 => 5,
                Keys.D6 or Keys.NumPad6 => 6,
                Keys.D7 or Keys.NumPad7 => 7,
                Keys.D8 or Keys.NumPad8 => 8,
                Keys.D9 or Keys.NumPad9 => 9,
                _ => 0
            };

            if (number == 0)
                return;

            e.Handled = true;
            e.SuppressKeyPress = true;

            CopyImageInfo(number);
        }

        // ============================================================
        // imageThumbnailViewerへファイル・フォルダーをドロップしたとき
        // ============================================================
        private void ImageThumbnailViewer1_FileDropped(object? sender, DragEventArgs e)
        {
            try
            {
                // ドロップされたファイル・フォルダーのパス一覧を取得
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths)
                {
                    foreach (string droppedPath in paths)
                    {
                        string targetFolderPath = "";

                        // フォルダーかどうかを判定
                        if (Directory.Exists(droppedPath))
                        {
                            targetFolderPath = droppedPath;
                        }
                        else if (File.Exists(droppedPath))
                        {
                            targetFolderPath = Path.GetDirectoryName(droppedPath) ?? "";
                        }
                        else
                        {
                            continue;
                        }

                        if (string.IsNullOrEmpty(targetFolderPath))
                            continue;

                        pathTxt.Text = targetFolderPath;

                        // Enterキーが押された前提でフォルダー読み込み処理を実行
                        PathTxt_KeyDown(pathTxt, new KeyEventArgs(Keys.Enter));
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"エラー: {ex.Message}",
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ============================================================
        // Form3で画像を表示
        // ============================================================
        private void OpenImageInPreview(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
                return;

            if (!File.Exists(fullPath))
                return;

            // Form3がすでに開いているか
            if (_previewForm == null || _previewForm.IsDisposed)
            {
                _previewForm = new Form3(fullPath);

                _previewForm.FormClosed += PreviewForm_FormClosed;
                _previewForm.ImageChanged += PreviewForm_ImageChanged;

                _previewForm.Show(this);
            }
            else
            {
                _previewForm.SetImage(fullPath);
                _previewForm.Activate();
            }
        }

        // ============================================================
        // ブックマークに登録をクリックしたとき
        // ============================================================
        private void addBookMarkMenu_Click(object sender, EventArgs e)

        {
            // 現在選択されているフォルダー
            string? currentPath = treeViewFolders.SelectedNode?.Tag?.ToString();

            if (string.IsNullOrWhiteSpace(currentPath) || !Directory.Exists(currentPath))
            {
                MessageBox.Show(
                    "ブックマークに登録するフォルダーを選択してください。",
                    "ブックマーク",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            // Form7を表示
            using Form7 form = new Form7(_bookmarkData, currentPath);

            if (form.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            // 登録結果を取得
            BookmarkItem? bookmark = form.ResultBookmark;

            if (bookmark == null)
            {
                return;
            }

            // ========================================================
            // 追加先に応じて登録
            // ========================================================
            if (form.ResultGroup == null)
            {
                // 最上位に追加
                _bookmarkData.Items.Add(bookmark);
            }
            else
            {
                // グループ内に追加
                form.ResultGroup.Children.Add(bookmark);
            }

            // JSON保存
            SaveBookmarkData();

            // ブックマークメニューを更新
            RefreshBookmarkMenu();

            MessageBox.Show(
                "フォルダーをブックマークに登録しました。",
                "ブックマーク",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // ============================================================
        // ブックマークの整理をクリックしたとき
        // ============================================================
        private void bookMarkOrganizeMenu_Click(object sender, EventArgs e)
        {
            string currentPath = treeViewFolders.SelectedNode?.Tag?.ToString() ?? "";

            using Form8 form = new Form8(
                _bookmarkData,
                currentPath,
                SaveBookmarkData);

            if (form.ShowDialog(this) == DialogResult.OK && form.ResultBookmarkData != null)
            {
                // 保存成功後にForm1側のデータを更新
                _bookmarkData = form.ResultBookmarkData;

                // ブックマークメニューを更新
                RefreshBookmarkMenu();
            }
        }

        // ============================================================
        // ブックマークメニューをクリック
        // ============================================================
        private void BookmarkMenuItem_Click(object? sender, EventArgs e)
        {
            if (sender is not ToolStripMenuItem menuItem ||
                menuItem.Tag is not BookmarkItem bookmark)
            {
                return;
            }

            string folderPath = bookmark.Path;

            // フォルダーの存在確認
            if (!Directory.Exists(folderPath))
            {
                MessageBox.Show(
                    "ブックマーク先のフォルダーが存在しません。\n\n" + folderPath,
                    "ブックマーク",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // TreeViewから対象フォルダーを探して選択
            TreeNode? targetNode = FindFolderTreeNode(folderPath);

            if (targetNode == null)
            {
                MessageBox.Show(
                    "フォルダーツリーからブックマーク先を見つけられませんでした。",
                    "ブックマーク",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            // 対象ノードを選択
            treeViewFolders.SelectedNode = targetNode;

            // 対象フォルダーが見える位置までスクロール
            targetNode.EnsureVisible();
        }

        // ============================================================
        // TreeViewからフォルダーノードを検索
        // ============================================================
        private TreeNode? FindFolderTreeNode(string folderPath)
        {
            string fullPath;

            try
            {
                fullPath = Path.GetFullPath(folderPath)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return null;
            }

            // ルートノードから検索開始
            foreach (TreeNode rootNode in treeViewFolders.Nodes)
            {
                string? rootPath = rootNode.Tag?.ToString();

                if (string.IsNullOrEmpty(rootPath))
                    continue;

                string normalizedRootPath;

                try
                {
                    normalizedRootPath = Path.GetFullPath(rootPath)
                        .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                }
                catch
                {
                    continue;
                }

                // ルートフォルダーと一致するか
                if (string.Equals(
                    normalizedRootPath,
                    fullPath,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return rootNode;
                }

                // ルートフォルダー配下なら、階層をたどる
                string prefix = normalizedRootPath + Path.DirectorySeparatorChar;

                if (fullPath.StartsWith(
                    prefix,
                    StringComparison.OrdinalIgnoreCase))
                {
                    string relativePath = fullPath.Substring(prefix.Length);

                    string[] folderNames = relativePath.Split(
                        Path.DirectorySeparatorChar,
                        StringSplitOptions.RemoveEmptyEntries);

                    TreeNode currentNode = rootNode;

                    foreach (string folderName in folderNames)
                    {
                        // 遅延読み込みで子ノードを作成
                        if (!currentNode.IsExpanded)
                        {
                            currentNode.Expand();
                        }

                        TreeNode? childNode = null;

                        foreach (TreeNode node in currentNode.Nodes)
                        {
                            if (string.Equals(
                                node.Text,
                                folderName,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                childNode = node;
                                break;
                            }
                        }

                        if (childNode == null)
                            return null;

                        currentNode = childNode;
                    }

                    return currentNode;
                }
            }

            return null;
        }

        // ============================================================
        // ブックマークメニューを開いたとき
        // ============================================================
        private void bookMarkMenu_DropDownOpening(object? sender, EventArgs e)
        {
            RefreshBookmarkMenu();
        }

        // ============================================================
        // ブックマークメニューの右クリック
        // ============================================================
        private void BookmarkMenuItem_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right ||
                sender is not ToolStripMenuItem menuItem ||
                menuItem.Tag is not BookmarkItem item)
            {
                return;
            }

            if (item.Type == BookmarkItemType.Separator)
                return;

            // フロートメニューを作成
            ContextMenuStrip contextMenu = new ContextMenuStrip();

            // --------------------------------------------------------
            // 右クリックした項目名を表示
            // --------------------------------------------------------
            string titleText = item.Type == BookmarkItemType.Group
                ? "📁 " + item.Name
                : "🔖 " + item.Name;

            ToolStripLabel titleLabel = new ToolStripLabel(titleText);

            titleLabel.Font = new Font(
                contextMenu.Font,
                FontStyle.Bold);

            titleLabel.Enabled = false;

            contextMenu.Items.Add(titleLabel);

            // 区切り線
            contextMenu.Items.Add(new ToolStripSeparator());

            // --------------------------------------------------------
            // 編集
            // --------------------------------------------------------
            ToolStripMenuItem editMenu = new ToolStripMenuItem("編集");

            editMenu.Click += (_, _) =>
            {
                EditBookmarkMenuItem(item);
            };

            contextMenu.Items.Add(editMenu);

            // --------------------------------------------------------
            // 削除
            // --------------------------------------------------------
            ToolStripMenuItem deleteMenu = new ToolStripMenuItem("削除");

            deleteMenu.Click += (_, _) =>
            {
                DeleteBookmarkMenuItem(item);
            };

            contextMenu.Items.Add(deleteMenu);

            // マウスポインターの位置に表示
            contextMenu.Show(Cursor.Position);
        }

        // ============================================================
        // ブックマークメニューの編集
        // ============================================================
        private void EditBookmarkMenuItem(BookmarkItem item)
        {
            // グループ名の編集
            if (item.Type == BookmarkItemType.Group)
            {
                using Form dialog = new Form
                {
                    Text = "グループ名の編集",
                    Width = 380,
                    Height = 150,
                    StartPosition = FormStartPosition.CenterParent,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false
                };

                TextBox nameBox = new TextBox
                {
                    Left = 15,
                    Top = 15,
                    Width = 335,
                    Text = item.Name
                };

                Button okButton = new Button
                {
                    Text = "OK",
                    Left = 185,
                    Top = 55,
                    Width = 75,
                    DialogResult = DialogResult.OK
                };

                Button cancelButton = new Button
                {
                    Text = "キャンセル",
                    Left = 275,
                    Top = 55,
                    Width = 75,
                    DialogResult = DialogResult.Cancel
                };

                dialog.Controls.Add(nameBox);
                dialog.Controls.Add(okButton);
                dialog.Controls.Add(cancelButton);

                dialog.AcceptButton = okButton;
                dialog.CancelButton = cancelButton;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                string newName = nameBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(newName))
                {
                    MessageBox.Show("グループ名を入力してください。");
                    return;
                }

                bool duplicate = _bookmarkData.Items.Any(
                    x => x.Type == BookmarkItemType.Group &&
                         !ReferenceEquals(x, item) &&
                         string.Equals(
                             x.Name,
                             newName,
                             StringComparison.OrdinalIgnoreCase));

                if (duplicate)
                {
                    MessageBox.Show("同じ名前のグループが既に存在します。");
                    return;
                }

                item.Name = newName;
            }
            // ブックマークの編集
            else if (item.Type == BookmarkItemType.Bookmark)
            {
                BookmarkItem? currentGroup =
                    FindBookmarkOwnerGroup(item);

                using Form7 form =
                    new Form7(_bookmarkData, item, currentGroup);

                if (form.ShowDialog(this) != DialogResult.OK ||
                    form.ResultBookmark == null)
                {
                    return;
                }

                BookmarkItem edited = form.ResultBookmark;
                BookmarkItem? newGroup = form.ResultGroup;

                List<BookmarkItem> sourceList =
                    currentGroup == null
                        ? _bookmarkData.Items
                        : currentGroup.Children;

                List<BookmarkItem> destinationList =
                    newGroup == null
                        ? _bookmarkData.Items
                        : newGroup.Children;

                // 所属グループが変更された場合
                if (!ReferenceEquals(currentGroup, newGroup))
                {
                    sourceList.Remove(item);
                    destinationList.Add(item);
                }

                // 元のオブジェクトを更新
                item.Name = edited.Name;
                item.Path = edited.Path;
            }

            // 保存・メニュー更新
            SaveBookmarkData();
            RefreshBookmarkMenu();
        }


        // ============================================================
        // ブックマークが所属するグループを取得
        // ============================================================
        private BookmarkItem? FindBookmarkOwnerGroup(BookmarkItem bookmark)
        {
            foreach (BookmarkItem item in _bookmarkData.Items)
            {
                if (item.Type == BookmarkItemType.Group && item.Children.Contains(bookmark))
                {
                    return item;
                }
            }

            return null;
        }

        // ============================================================
        // ブックマークメニューの削除
        // ============================================================
        private void DeleteBookmarkMenuItem(BookmarkItem item)
        {
            string message;

            if (item.Type == BookmarkItemType.Group)
            {
                message =
                    $"グループ「{item.Name}」を削除しますか？\n\n" +
                    "グループ内のブックマークもすべて削除されます。";
            }
            else
            {
                message =
                    $"ブックマーク「{item.Name}」を削除しますか？";
            }

            DialogResult result = MessageBox.Show(
                message,
                "ブックマークの削除",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
                return;

            if (item.Type == BookmarkItemType.Group)
            {
                // グループごと削除
                _bookmarkData.Items.Remove(item);
            }
            else if (item.Type == BookmarkItemType.Bookmark)
            {
                // 所属グループを確認
                BookmarkItem? ownerGroup = FindBookmarkOwnerGroup(item);

                if (ownerGroup != null)
                {
                    ownerGroup.Children.Remove(item);
                }
                else
                {
                    _bookmarkData.Items.Remove(item);
                }
            }

            // 保存・メニュー更新
            SaveBookmarkData();
            RefreshBookmarkMenu();
        }

        // ============================================================
        // コンテキストメニューにブックマークを追加
        // ============================================================
        private void InitializeBookmarkContextMenus()
        {
            // --------------------------------------------------------
            // conMenu1（サムネイル用）
            // 固定メニューの上にブックマークを追加
            // --------------------------------------------------------

            // 既存メニューをクリア
            conMenu1.Items.Clear();

            conMenu1BookmarkMenu = new ToolStripMenuItem("ブックマーク");

            conMenu1BookmarkMenu.Image = Properties.Resources.bookmark_star;
            conMenu1BookmarkMenu.ImageScaling = ToolStripItemImageScaling.None;
            conMenu1BookmarkMenu.ToolTipText = "ブックマークに登録したフォルダー内の画像をサムネイル表示します。";

            conMenu1.Items.Add(conMenu1BookmarkMenu);

            conMenu1.Items.Add(new ToolStripSeparator());

            // 固定メニューを末尾に配置
            // クリップボードにコピー、ブックマークに登録
            conMenu1.Items.Add(conTxtMenu0);
            conMenu1.Items.Add(addBookMarkFolder2);


            // --------------------------------------------------------
            // conMenu2（フォルダーツリー用）
            // 固定メニューの上にブックマークを追加
            // --------------------------------------------------------

            // 既存メニューをクリア
            conMenu2.Items.Clear();

            conMenu2BookmarkMenu = new ToolStripMenuItem("ブックマーク");

            conMenu2BookmarkMenu.Image = Properties.Resources.bookmark_star;
            conMenu2BookmarkMenu.ImageScaling = ToolStripItemImageScaling.None;
            conMenu2BookmarkMenu.ToolTipText = "ブックマークに登録したフォルダー内の画像をサムネイル表示します。";


            conMenu2.Items.Add(conMenu2BookmarkMenu);

            // セパレーター追加
            conMenu2.Items.Add(new ToolStripSeparator());

            // 固定メニューを末尾に配置
            // 更新、ブックマークに登録、エクスプローラーで開く、フォルダーパスをコピー
            conMenu2.Items.Add(reLoad);
            conMenu2.Items.Add(addBookMarkFolder);
            conMenu2.Items.Add(explorerOpen);
            conMenu2.Items.Add(pathCopy);

            // メニューを開くときに最新状態へ更新
            conMenu1.Opening += BookmarkContextMenu_Opening;
            conMenu2.Opening += BookmarkContextMenu_Opening;

            conMenu1BookmarkMenu.DropDownOpening += BookmarkSubMenu_DropDownOpening;
            conMenu2BookmarkMenu.DropDownOpening += BookmarkSubMenu_DropDownOpening;
        }

        // ============================================================
        // コンテキストメニューを開くとき
        // ============================================================
        private void BookmarkContextMenu_Opening(object? sender, CancelEventArgs e)
        {
            if (sender == conMenu1)
            {
                // サムネイル用右クリ
                RefreshContextBookmarkMenu(conMenu1BookmarkMenu);
            }
            else if (sender == conMenu2)
            {
                // フォルダーツリー用右クリ
                RefreshContextBookmarkMenu(conMenu2BookmarkMenu);
            }
        }


        // ============================================================
        // ブックマークサブメニューを開くとき
        // ============================================================
        private void BookmarkSubMenu_DropDownOpening(object? sender, EventArgs e)
        {
            if (sender == conMenu1BookmarkMenu)
            {
                // サムネイル用右クリ
                RefreshContextBookmarkMenu(conMenu1BookmarkMenu);
            }
            else if (sender == conMenu2BookmarkMenu)
            {
                // フォルダーツリー用右クリ
                RefreshContextBookmarkMenu(conMenu2BookmarkMenu);
            }
        }


        // ============================================================
        // コンテキストメニュー内のブックマークを更新
        // ============================================================
        private void RefreshContextBookmarkMenu(ToolStripMenuItem? parentMenu)
        {
            if (parentMenu == null)
                return;

            parentMenu.DropDownItems.Clear();

            // 登録項目を追加
            foreach (BookmarkItem item in _bookmarkData.Items)
            {
                ToolStripItem? menuItem = CreateBookmarkMenuItem(item);

                if (menuItem != null)
                {
                    parentMenu.DropDownItems.Add(menuItem);
                }
            }

            // 登録項目がない場合
            if (parentMenu.DropDownItems.Count == 0)
            {
                ToolStripMenuItem emptyMenu =
                    new ToolStripMenuItem("（ブックマークなし）");

                emptyMenu.Enabled = false;

                parentMenu.DropDownItems.Add(emptyMenu);
            }
        }

    }
}
