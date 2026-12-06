using System;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Text.Json;

// ============================================================
// ブックマーク整理フォーム
// ============================================================

namespace MyView
{
    public partial class Form8 : Form
    {
        private readonly BookmarkData _bookmarkData;

        // 保存処理をForm1から受け取る
        private readonly Func<BookmarkData, bool> _saveBookmarkData;

        // OKで確定したデータ
        public BookmarkData? ResultBookmarkData { get; private set; }

        // フォルダパスを保持
        private readonly string _currentPath;


        // ========================================================
        // コンストラクタ
        // ========================================================
        public Form8(BookmarkData bookmarkData, string currentPath, Func<BookmarkData, bool> saveBookmarkData)
        {
            InitializeComponent();

            // 元データをJSON経由でディープコピー
            string json = JsonSerializer.Serialize(bookmarkData);

            _bookmarkData =
                JsonSerializer.Deserialize<BookmarkData>(json)
                ?? new BookmarkData();

            _currentPath = currentPath;

            _saveBookmarkData = saveBookmarkData;

            // TreeViewの初期設定
            bookMarkTreeView.HideSelection = false;
            bookMarkTreeView.ShowLines = true;
            bookMarkTreeView.ShowRootLines = true;
            bookMarkTreeView.Dock = DockStyle.Fill;

            // ブックマーク一覧を表示
            LoadBookmarkTree();

            //  EscキーをCancelボタンに割り当て
            this.CancelButton = CancelBtn;

        }

        // ========================================================
        // ブックマーク一覧をTreeViewに表示
        // ========================================================
        private void LoadBookmarkTree()
        {
            bookMarkTreeView.BeginUpdate();

            try
            {
                bookMarkTreeView.Nodes.Clear();

                foreach (BookmarkItem item in _bookmarkData.Items)
                {
                    TreeNode node = CreateBookmarkNode(item);

                    if (node != null)
                    {
                        bookMarkTreeView.Nodes.Add(node);
                    }
                }

                // グループを展開
                bookMarkTreeView.ExpandAll();
            }
            finally
            {
                bookMarkTreeView.EndUpdate();
            }
        }

        // ========================================================
        // ブックマーク項目からTreeNodeを作成
        // ========================================================
        private TreeNode CreateBookmarkNode(BookmarkItem item)
        {
            switch (item.Type)
            {
                case BookmarkItemType.Group:
                    {
                        TreeNode groupNode = new TreeNode("📁 " + item.Name)
                        {
                            Tag = item
                        };

                        foreach (BookmarkItem child in item.Children)
                        {
                            TreeNode childNode = CreateBookmarkNode(child);

                            if (childNode != null)
                            {
                                groupNode.Nodes.Add(childNode);
                            }
                        }

                        return groupNode;
                    }

                case BookmarkItemType.Bookmark:
                    {
                        return new TreeNode("🔖 " + item.Name)
                        {
                            Tag = item
                        };
                    }

                case BookmarkItemType.Separator:
                    {
                        return new TreeNode("────────────")
                        {
                            Tag = item
                        };
                    }

                default:
                    return new TreeNode(item.Name)
                    {
                        Tag = item
                    };
            }
        }

        // ========================================================
        // グループ作成を押したとき
        // ========================================================
        private void groupBtn_Click(object sender, EventArgs e)
        {
            using Form dialog = new Form();

            dialog.Text = "グループの作成";
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
            dialog.MinimizeBox = false;
            dialog.MaximizeBox = false;
            dialog.ShowInTaskbar = false;
            dialog.ClientSize = new Size(340, 125);

            Label label = new Label
            {
                Text = "グループ名を入力してください。",
                Location = new Point(12, 12),
                AutoSize = true
            };

            TextBox nameTextBox = new TextBox
            {
                Location = new Point(12, 38),
                Width = 315
            };

            Button okButton = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new Point(166, 78),
                Size = new Size(75, 28)
            };

            Button cancelButton = new Button
            {
                Text = "キャンセル",
                DialogResult = DialogResult.Cancel,
                Location = new Point(252, 78),
                Size = new Size(75, 28)
            };

            dialog.Controls.AddRange(new Control[]
            {
                label,
                nameTextBox,
                okButton,
                cancelButton
            });

            dialog.AcceptButton = okButton;
            dialog.CancelButton = cancelButton;

            nameTextBox.Focus();

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string groupName = nameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(groupName))
            {
                MessageBox.Show(
                    "グループ名を入力してください。",
                    "グループ作成",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // 同じ名前のグループがあるか確認
            bool exists = _bookmarkData.Items.Exists(
                item => item.Type == BookmarkItemType.Group &&
                        string.Equals(
                            item.Name,
                            groupName,
                            StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                MessageBox.Show(
                    "同じ名前のグループが既に存在します。",
                    "グループ作成",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // グループを作成
            BookmarkItem newGroup = new BookmarkItem
            {
                Type = BookmarkItemType.Group,
                Name = groupName,
                Path = "",
                Children = new List<BookmarkItem>()
            };

            // 最上位に追加
            _bookmarkData.Items.Add(newGroup);

            // TreeViewにも追加
            TreeNode node = new TreeNode("📁 " + newGroup.Name)
            {
                Tag = newGroup
            };

            bookMarkTreeView.Nodes.Add(node);

            // 作成したグループを選択
            bookMarkTreeView.SelectedNode = node;
            node.EnsureVisible();
        }

        // ========================================================
        // 追加を押したとき
        // ========================================================
        private void addBtn_Click(object sender, EventArgs e)
        {
            // 選択中の項目がブックマークなら、そのパスを初期値にする
            string currentPath = _currentPath;

            if (bookMarkTreeView.SelectedNode?.Tag is BookmarkItem selectedItem &&
                selectedItem.Type == BookmarkItemType.Bookmark)
            {
                currentPath = selectedItem.Path;
            }

            // Form7を表示
            using Form7 form = new Form7(_bookmarkData, currentPath);

            if (form.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            BookmarkItem? bookmark = form.ResultBookmark;

            if (bookmark == null)
            {
                return;
            }

            // 追加先に応じて登録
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

            // TreeViewを再表示
            LoadBookmarkTree();

            // 追加した項目を選択
            SelectBookmarkNode(bookmark);

        }

        // ============================================================
        // 追加したブックマークのTreeNodeを選択
        // ============================================================
        private void SelectBookmarkNode(BookmarkItem bookmark)
        {
            foreach (TreeNode node in bookMarkTreeView.Nodes)
            {
                TreeNode? found = FindBookmarkNode(node, bookmark);

                if (found != null)
                {
                    bookMarkTreeView.SelectedNode = found;
                    found.EnsureVisible();
                    return;
                }
            }
        }

        // ============================================================
        // TreeNodeを再帰検索
        // ============================================================
        private TreeNode? FindBookmarkNode(TreeNode node, BookmarkItem bookmark)
        {
            if (ReferenceEquals(node.Tag, bookmark))
            {
                return node;
            }

            foreach (TreeNode child in node.Nodes)
            {
                TreeNode? found = FindBookmarkNode(child, bookmark);

                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        // ============================================================
        // 削除を押したとき
        // ============================================================
        private void deleteBtn_Click(object sender, EventArgs e)
        {
            TreeNode? selectedNode = bookMarkTreeView.SelectedNode;

            if (selectedNode == null || selectedNode.Tag is not BookmarkItem selectedItem)
            {
                MessageBox.Show(
                    "削除する項目を選択してください。",
                    "ブックマーク削除",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            string itemName = selectedItem.Name;

            string message = selectedItem.Type == BookmarkItemType.Group
                ? $"グループ「{itemName}」と、その中のブックマークを削除しますか？"
                : $"「{itemName}」を削除しますか？";

            DialogResult result = MessageBox.Show(
                message,
                "ブックマーク削除の確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
            {
                return;
            }

            // グループ内の項目か、最上位の項目かを判定
            if (selectedNode.Parent?.Tag is BookmarkItem parentItem &&
                parentItem.Type == BookmarkItemType.Group)
            {
                parentItem.Children.Remove(selectedItem);
            }
            else
            {
                _bookmarkData.Items.Remove(selectedItem);
            }

            // TreeViewを再表示
            LoadBookmarkTree();
        }

        // ============================================================
        // セパレーターを押したとき
        // ============================================================
        private void separatorBtn_Click(object sender, EventArgs e)
        {
            BookmarkItem separator = new BookmarkItem
            {
                Type = BookmarkItemType.Separator,
                Name = "",
                Path = "",
                Children = new List<BookmarkItem>()
            };

            // 最上位に追加
            _bookmarkData.Items.Add(separator);

            // TreeViewを再表示
            LoadBookmarkTree();

            // 追加したセパレーターを選択
            SelectBookmarkNode(separator);
        }

        // ============================================================
        // 上へを押したとき
        // ============================================================
        private void upBtn_Click(object sender, EventArgs e)
        {
            MoveSelectedItem(-1);
        }

        // ============================================================
        // 下へを押したとき
        // ============================================================
        private void downBtn_Click(object sender, EventArgs e)
        {
            MoveSelectedItem(1);
        }

        // ============================================================
        // 選択項目を上下に移動
        // グループ間・最上位との自由な移動に対応
        // ============================================================
        private void MoveSelectedItem(int direction)
        {
            TreeNode? selectedNode = bookMarkTreeView.SelectedNode;

            if (selectedNode == null || selectedNode.Tag is not BookmarkItem selectedItem)
            {
                return;
            }

            // ========================================================
            // グループ内のブックマークを移動
            // ========================================================
            if (selectedNode.Parent?.Tag is BookmarkItem parentGroup &&
                parentGroup.Type == BookmarkItemType.Group)
            {
                List<BookmarkItem> sourceList = parentGroup.Children;

                int currentIndex = sourceList.IndexOf(selectedItem);

                if (currentIndex < 0)
                {
                    return;
                }

                int newIndex = currentIndex + direction;

                // ----------------------------------------------------
                // グループ内での通常移動
                // ----------------------------------------------------
                if (newIndex >= 0 && newIndex < sourceList.Count)
                {
                    sourceList.RemoveAt(currentIndex);
                    sourceList.Insert(newIndex, selectedItem);
                }
                else
                {
                    // ------------------------------------------------
                    // グループの境界を越えて最上位へ移動
                    // ------------------------------------------------
                    int groupIndex = _bookmarkData.Items.IndexOf(parentGroup);

                    if (groupIndex < 0)
                    {
                        return;
                    }

                    sourceList.RemoveAt(currentIndex);

                    if (direction < 0)
                    {
                        // 上へ：グループの直前
                        _bookmarkData.Items.Insert(
                            groupIndex,
                            selectedItem);
                    }
                    else
                    {
                        // 下へ：グループの直後
                        _bookmarkData.Items.Insert(
                            groupIndex + 1,
                            selectedItem);
                    }
                }

                // ブックマーク一覧を表示
                LoadBookmarkTree();

                SelectBookmarkNode(selectedItem);
                return;
            }

            // ========================================================
            // 最上位の項目を移動
            // ========================================================
            int topIndex = _bookmarkData.Items.IndexOf(selectedItem);

            if (topIndex < 0)
            {
                return;
            }

            int targetIndex = topIndex + direction;

            if (targetIndex < 0 || targetIndex >= _bookmarkData.Items.Count)
            {
                return;
            }

            // ========================================================
            // グループ自体・セパレーターは最上位内で並べ替え
            // ========================================================
            if (selectedItem.Type != BookmarkItemType.Bookmark)
            {
                _bookmarkData.Items.RemoveAt(topIndex);
                _bookmarkData.Items.Insert(targetIndex, selectedItem);

                // ブックマーク一覧を表示
                LoadBookmarkTree();

                SelectBookmarkNode(selectedItem);
                return;
            }

            // ========================================================
            // 最上位のブックマークがグループに隣接している場合
            // ========================================================
            BookmarkItem adjacentItem = _bookmarkData.Items[targetIndex];

            if (adjacentItem.Type == BookmarkItemType.Group)
            {
                _bookmarkData.Items.RemoveAt(topIndex);

                if (direction < 0)
                {
                    // 上へ：直前のグループの末尾
                    adjacentItem.Children.Add(selectedItem);
                }
                else
                {
                    // 下へ：直後のグループの先頭
                    adjacentItem.Children.Insert(0, selectedItem);
                }

                // ブックマーク一覧を表示
                LoadBookmarkTree();

                SelectBookmarkNode(selectedItem);
                return;
            }

            // ========================================================
            // 最上位のブックマーク同士を並べ替え
            // ========================================================
            _bookmarkData.Items.RemoveAt(topIndex);
            _bookmarkData.Items.Insert(targetIndex, selectedItem);

            // --------------------------------------------------------
            // 移動後、隣接するグループがあればその中へ移動
            // --------------------------------------------------------
            int movedIndex = _bookmarkData.Items.IndexOf(selectedItem);

            if (direction > 0 &&
                movedIndex + 1 < _bookmarkData.Items.Count)
            {
                BookmarkItem nextItem =
                    _bookmarkData.Items[movedIndex + 1];

                if (nextItem.Type == BookmarkItemType.Group)
                {
                    _bookmarkData.Items.RemoveAt(movedIndex);
                    nextItem.Children.Insert(0, selectedItem);
                }
            }
            else if (direction < 0 && movedIndex > 0)
            {
                BookmarkItem previousItem = _bookmarkData.Items[movedIndex - 1];

                if (previousItem.Type == BookmarkItemType.Group)
                {
                    _bookmarkData.Items.RemoveAt(movedIndex);
                    previousItem.Children.Add(selectedItem);
                }
            }

            // ブックマーク一覧を表示
            LoadBookmarkTree();

            SelectBookmarkNode(selectedItem);
        }

        // ============================================================
        // OKを押したとき
        // ============================================================
        private void OkBtn_Click(object sender, EventArgs e)
        {
            // 保存に失敗した場合はフォームを閉じない
            if (!_saveBookmarkData(_bookmarkData))
            {
                return;
            }

            // 保存成功：変更後のデータを確定
            ResultBookmarkData = _bookmarkData;

            DialogResult = DialogResult.OK;
            Close();
        }

        // ============================================================
        // キャンセルを押したとき
        // ============================================================
        private void CancelBtn_Click(object sender, EventArgs e)
        {
            ResultBookmarkData = null;

            DialogResult = DialogResult.Cancel;
            Close();
        }

        // ============================================================
        // 編集を押したとき
        // ============================================================
        private void editBtn_Click(object sender, EventArgs e)
        {
            TreeNode? selectedNode = bookMarkTreeView.SelectedNode;

            if (selectedNode == null ||
                selectedNode.Tag is not BookmarkItem selectedItem)
            {
                MessageBox.Show(
                    "編集する項目を選択してください。",
                    "ブックマーク編集",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            switch (selectedItem.Type)
            {
                // --------------------------------------------
                // グループ名の編集
                // --------------------------------------------
                case BookmarkItemType.Group:
                    EditGroup(selectedItem);
                    break;

                // --------------------------------------------
                // ブックマークの編集
                // --------------------------------------------
                case BookmarkItemType.Bookmark:
                    EditBookmark(selectedItem, selectedNode);
                    break;

                // --------------------------------------------
                // セパレーターは編集不可
                // --------------------------------------------
                case BookmarkItemType.Separator:
                    MessageBox.Show(
                        "セパレーターは編集できません。",
                        "ブックマーク編集",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    break;
            }
        }

        // ============================================================
        // グループ名の編集
        // ============================================================
        private void EditGroup(BookmarkItem group)
        {
            using Form dialog = new Form();

            dialog.Text = "グループ名の編集";
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
            dialog.MinimizeBox = false;
            dialog.MaximizeBox = false;
            dialog.ShowInTaskbar = false;
            dialog.ClientSize = new Size(340, 125);

            Label label = new Label
            {
                Text = "グループ名を入力してください。",
                Location = new Point(12, 12),
                AutoSize = true
            };

            TextBox nameTextBox = new TextBox
            {
                Location = new Point(12, 38),
                Width = 315,
                Text = group.Name
            };

            Button okButton = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new Point(166, 78),
                Size = new Size(75, 28)
            };

            Button cancelButton = new Button
            {
                Text = "キャンセル",
                DialogResult = DialogResult.Cancel,
                Location = new Point(252, 78),
                Size = new Size(75, 28)
            };

            dialog.Controls.AddRange(new Control[]
            {
                label,
                nameTextBox,
                okButton,
                cancelButton
            });

            dialog.AcceptButton = okButton;
            dialog.CancelButton = cancelButton;

            dialog.Shown += (s, e) =>
            {
                nameTextBox.Focus();
                nameTextBox.SelectAll();
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string newName = nameTextBox.Text.Trim();

            // 名前の入力確認
            if (string.IsNullOrWhiteSpace(newName))
            {
                MessageBox.Show(
                    "グループ名を入力してください。",
                    "グループ編集",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // 他のグループとの重複確認
            bool exists = _bookmarkData.Items.Exists(
                item =>
                    item.Type == BookmarkItemType.Group &&
                    !ReferenceEquals(item, group) &&
                    string.Equals(
                        item.Name,
                        newName,
                        StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                MessageBox.Show(
                    "同じ名前のグループが既に存在します。",
                    "グループ編集",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // グループ名を変更
            group.Name = newName;

            // TreeViewを再表示
            LoadBookmarkTree();

            // 編集したグループを再選択
            SelectBookmarkNode(group);
        }

        // ============================================================
        // ブックマークの編集
        // ============================================================
        private void EditBookmark(BookmarkItem bookmark, TreeNode selectedNode)
        {
            // 現在の所属グループを取得
            BookmarkItem? currentGroup = null;

            if (selectedNode.Parent?.Tag is BookmarkItem parentItem &&
                parentItem.Type == BookmarkItemType.Group)
            {
                currentGroup = parentItem;
            }

            // Form7を編集モードで表示
            using Form7 form = new Form7(
                _bookmarkData,
                bookmark,
                currentGroup);

            if (form.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            BookmarkItem? editedBookmark = form.ResultBookmark;

            if (editedBookmark == null)
            {
                return;
            }

            BookmarkItem? newGroup = form.ResultGroup;

            // 現在の所属先リストを取得
            List<BookmarkItem> sourceList =
                currentGroup == null
                    ? _bookmarkData.Items
                    : currentGroup.Children;

            // 移動先リストを取得
            List<BookmarkItem> destinationList =
                newGroup == null
                    ? _bookmarkData.Items
                    : newGroup.Children;

            // ----------------------------------------------------
            // 所属先が変わった場合だけリスト間を移動
            // ----------------------------------------------------
            if (!ReferenceEquals(currentGroup, newGroup))
            {
                sourceList.Remove(bookmark);

                destinationList.Add(bookmark);
            }

            // ----------------------------------------------------
            // 元のオブジェクトを更新
            // 同じ所属先なら並び順はそのまま
            // ----------------------------------------------------
            bookmark.Name = editedBookmark.Name;
            bookmark.Path = editedBookmark.Path;

            // TreeViewを再表示
            LoadBookmarkTree();

            // 編集したブックマークを再選択
            SelectBookmarkNode(bookmark);
        }
    }
}
