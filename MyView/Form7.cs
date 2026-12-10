
using System;
using System.IO;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

// ============================================================
// ブックマークに登録・編集フォーム
// ============================================================

namespace MyView
{
    public partial class Form7 : Form
    {
        // ブックマークデータ
        private readonly BookmarkData _bookmarkData;

        // 編集対象（追加モードではnull）
        private readonly BookmarkItem? _editingBookmark;

        // 現在の所属グループ
        private readonly BookmarkItem? _currentGroup;

        // 表示名を手動変更したか
        private bool _nameManuallyEdited = false;

        // 登録・編集結果
        public BookmarkItem? ResultBookmark { get; private set; }

        // 追加先・移動先グループ
        public BookmarkItem? ResultGroup { get; private set; }

        // ========================================================
        // 追加先の選択項目
        // ========================================================
        private class DestinationItem
        {
            public string Name { get; }
            public BookmarkItem? Group { get; }

            public DestinationItem(string name, BookmarkItem? group)
            {
                Name = name;
                Group = group;
            }

            public override string ToString()
            {
                return Name;
            }
        }

        // ステータスバー初期値用
        private string hintTxt;


        // ========================================================
        // 追加モード用コンストラクタ
        // ========================================================
        public Form7(BookmarkData bookmarkData, string currentPath)
            : this(bookmarkData, currentPath, null, null)
        {
        }

        // ========================================================
        // 編集モード用コンストラクタ
        // ========================================================
        public Form7(
            BookmarkData bookmarkData,
            BookmarkItem editingBookmark,
            BookmarkItem? currentGroup)
            : this(
                bookmarkData,
                editingBookmark.Path,
                editingBookmark,
                currentGroup)
        {
        }

        // ========================================================
        // 共通コンストラクタ
        // ========================================================
        private Form7(
            BookmarkData bookmarkData,
            string currentPath,
            BookmarkItem? editingBookmark,
            BookmarkItem? currentGroup)
        {
            InitializeComponent();

            _bookmarkData = bookmarkData;
            _editingBookmark = editingBookmark;
            _currentGroup = currentGroup;

            // 追加先グループを設定
            InitializeDestination();

            // タイトルバーの表示を切り替え
            this.Text = _editingBookmark == null
                ? "ブックマークに登録"
                : "ブックマークの編集";

            hintTxt = _editingBookmark == null
                ? "フォルダーをブックマークに登録します。"
                : "登録されているブックマークを編集します。";

            toolStripStatusLabel1.Text = hintTxt;

            if (_editingBookmark != null)
            {
                // --------------------------------------------
                // 編集モード
                // --------------------------------------------
                bookMarkName.Text = _editingBookmark.Name;
                pathtextBox.Text = _editingBookmark.Path;

                // 現在の所属グループを選択
                SelectDestination(_currentGroup);
            }
            else
            {
                // --------------------------------------------
                // 追加モード
                // --------------------------------------------
                pathtextBox.Text = currentPath;
                bookMarkName.Text = GetFolderName(currentPath);
            }

            // 初期表示による変更を手動編集として扱わない
            _nameManuallyEdited = false;

            // EnterキーをOKボタンに割り当て
            this.AcceptButton = OkBtn;

            //  EscキーをCancelボタンに割り当て
            this.CancelButton = CancelBtn;
        }

        // ============================================================
        // マウスONで説明 
        // ============================================================
        private void Menu_MouseEnter(object? sender, EventArgs e)
        {
            string? message = null;

            // 通常のコントロール（Button, TextBox など）
            if (sender is Control control)
            {
                Control? target = control;

                // Tagが見つかるまで親をたどる
                while (target != null)
                {
                    if (target.Tag != null)
                    {
                        message = target.Tag.ToString();
                        break;
                    }

                    target = target.Parent;
                }

                // Tagが設定されていればToolTipをセット
                if (!string.IsNullOrEmpty(message))
                {
                    toolTip1.SetToolTip(control, message);
                }
            }
            // メニュー項目やツールバー項目（ToolStripMenuItem, ToolStripButton など）
            else if (sender is ToolStripItem item)
            {
                if (item.Tag != null)
                {
                    message = item.Tag.ToString();
                }

                if (!string.IsNullOrEmpty(message))
                {
                    item.ToolTipText = message;
                }
            }

            // ステータスバーへの表示更新
            if (!string.IsNullOrEmpty(message))
            {
                toolStripStatusLabel1.Text = message;
            }
        }

        // ============================================================
        // マウス離脱 
        // ============================================================
        private void Menu_MouseLeave(object? sender, EventArgs e)
        {
            toolStripStatusLabel1.Text = hintTxt;
        }

        // ========================================================
        // フォルダー名を取得
        // ========================================================
        private string GetFolderName(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return "";

            try
            {
                string name = new DirectoryInfo(path).Name;

                return string.IsNullOrEmpty(name) ? path : name;
            }
            catch
            {
                return path;
            }
        }

        // ========================================================
        // 追加先コンボボックス初期化
        // ========================================================
        private void InitializeDestination()
        {
            addDestination.Items.Clear();

            // 最上位
            addDestination.Items.Add(
                new DestinationItem("最上位", null));

            // グループ
            foreach (BookmarkItem item in _bookmarkData.Items)
            {
                if (item.Type == BookmarkItemType.Group)
                {
                    addDestination.Items.Add(
                        new DestinationItem(item.Name, item));
                }
            }

            // 初期値は最上位
            addDestination.SelectedIndex = 0;
        }

        // ========================================================
        // 追加先を選択
        // ========================================================
        private void SelectDestination(BookmarkItem? group)
        {
            for (int i = 0; i < addDestination.Items.Count; i++)
            {
                if (addDestination.Items[i] is DestinationItem destination &&
                    ReferenceEquals(destination.Group, group))
                {
                    addDestination.SelectedIndex = i;
                    return;
                }
            }

            // 見つからない場合は最上位
            addDestination.SelectedIndex = 0;
        }

        // ========================================================
        // 表示名の手動変更
        // ========================================================
        private void bookMarkName_TextChanged(object sender, EventArgs e)
        {
            _nameManuallyEdited = true;
        }

        // ============================================================
        // 参照を押したとき
        // ============================================================
        private void referenceBtn_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog();

            dialog.Description =
                "ブックマークに登録するフォルダーを選択してください。";

            if (Directory.Exists(pathtextBox.Text))
            {
                dialog.SelectedPath = pathtextBox.Text;
            }

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                pathtextBox.Text = dialog.SelectedPath;

                // 表示名を手動変更していない場合はフォルダー名を反映
                if (!_nameManuallyEdited)
                {
                    bookMarkName.Text =
                        GetFolderName(dialog.SelectedPath);

                    _nameManuallyEdited = false;
                }
            }
        }

        // ========================================================
        // ブックマークの重複確認
        // ========================================================
        private bool IsDuplicatePath(string path)
        {
            foreach (BookmarkItem item in _bookmarkData.Items)
            {
                // 最上位のブックマーク
                if (item.Type == BookmarkItemType.Bookmark &&
                    !ReferenceEquals(item, _editingBookmark) &&
                    string.Equals(
                        item.Path,
                        path,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                // グループ内のブックマーク
                if (item.Type == BookmarkItemType.Group)
                {
                    foreach (BookmarkItem child in item.Children ?? new())
                    {
                        if (child.Type == BookmarkItemType.Bookmark &&
                            !ReferenceEquals(child, _editingBookmark) &&
                            string.Equals(
                                child.Path,
                                path,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        // ============================================================
        // OKを押したとき
        // ============================================================
        private void OkBtn_Click(object? sender, EventArgs e)
        {
            string name = bookMarkName.Text.Trim();
            string path = pathtextBox.Text.Trim();

            // 表示名確認
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(
                    "表示名を入力してください。",
                    "ブックマーク",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                bookMarkName.Focus();
                return;
            }

            // パス確認
            if (string.IsNullOrWhiteSpace(path) ||
                !Directory.Exists(path))
            {
                MessageBox.Show(
                    "有効なフォルダーを指定してください。",
                    "ブックマーク",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                pathtextBox.Focus();
                return;
            }

            // パスを正規化
            try
            {
                path = Path.GetFullPath(path);
            }
            catch
            {
                MessageBox.Show(
                    "フォルダーパスが正しくありません。",
                    "ブックマーク",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // 重複確認
            if (IsDuplicatePath(path))
            {
                MessageBox.Show(
                    "このフォルダーは既にブックマークに登録されています。",
                    "ブックマーク",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            // 追加先確認
            if (addDestination.SelectedItem is not DestinationItem destination)
            {
                MessageBox.Show(
                    "追加先を選択してください。",
                    "ブックマーク",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            // 登録・編集結果を作成
            ResultBookmark = new BookmarkItem
            {
                Type = BookmarkItemType.Bookmark,
                Name = name,
                Path = path
            };

            ResultGroup = destination.Group;

            DialogResult = DialogResult.OK;
            Close();
        }

        // ============================================================
        // キャンセルを押したとき
        // ============================================================
        private void CancelBtn_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
