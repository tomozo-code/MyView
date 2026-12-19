using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
//using static System.Windows.Forms.VisualStyles.VisualStyleElement;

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

        // フォルダーパスを保持
        private readonly string _currentPath;

        // ブックマークTreeViewのホバー中ノード
        private TreeNode? bookmarkHoverNode;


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

            // 自前描画を有効化
            bookMarkTreeView.DrawMode = TreeViewDrawMode.OwnerDrawText;
            //bookMarkTreeView.DrawMode = TreeViewDrawMode.OwnerDrawAll;

            // ノードの高さ
            //bookMarkTreeView.ItemHeight = 24;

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
                bookMarkTreeView, // 実際に対象となるTreeView
                new object[] { true }); // DoubleBuffered = trueと意味する

            // ブックマーク一覧を表示
            LoadBookmarkTree();

            toolStripStatusLabel1.Text = "ブックマークを整理します。";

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
            toolStripStatusLabel1.Text = "ブックマークを整理します。";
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

            UpdateButtonState();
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

        // ============================================================
        // TreeView(bookMarkTreeView)の自前描画
        // ============================================================
        private void bookMarkTreeView_DrawNode(object sender, DrawTreeNodeEventArgs e)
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
            bool isSelected = (bookMarkTreeView.SelectedNode == e.Node);

            // 背景色
            Color backColor;

            // 行全体の描画範囲
            // x座標、Y座標、幅、高さ を指定
            Rectangle rowRect = new Rectangle(
                0, // x座標(左端から塗る)
                e.Bounds.Top, // y座標(今描画しているフォルダーの上端)
                bookMarkTreeView.Width - 1, // 幅(TreeViewの全幅)
                bookMarkTreeView.ItemHeight - 1 // 高さ(TreeViewの全高)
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
            else if (e.Node == bookmarkHoverNode)
            {
                // ホバー色(グレー)
                backColor = Color.DimGray;
                //backColor = Color.FromArgb(200, 200, 200);

            }
            // 選択もホバーもしてない
            else
            {
                // TreeView通常背景色を使う
                backColor = bookMarkTreeView.BackColor;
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
                int midY = e.Bounds.Top + bookMarkTreeView.ItemHeight / 2;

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
                    e.Bounds.Y + (bookMarkTreeView.ItemHeight - 10) / 2,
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
            else if (e.Node == bookmarkHoverNode)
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
            Font baseFont = e.Node.NodeFont ?? bookMarkTreeView.Font;

            // 選択中なら太字、それ以外は通常
            FontStyle fontStyle = isSelected
                ? baseFont.Style | FontStyle.Bold
                : baseFont.Style;

            // 描画位置
            int textX = e.Bounds.X + 5;

            // 文字描画範囲(上下中央用Rect)
            Rectangle textRect = new Rectangle(
                textX,
                e.Bounds.Y,
                bookMarkTreeView.Width - textX - 4,
                bookMarkTreeView.ItemHeight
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
        // TreeView(bookMarkTreeView)の余白部分をクリックしても行を選択
        // ============================================================
        private void bookMarkTreeView_MouseDown(object sender, MouseEventArgs e)
        {
            TreeNode? node = bookMarkTreeView.GetNodeAt(e.Location);

            if (node == null)
                return;

            if (e.Button != MouseButtons.Left)
                return;

            // クリック前に選択されていたノードを取得
            bool isAlreadySelected = (bookMarkTreeView.SelectedNode == node);

            // 対象ノードを選択
            bookMarkTreeView.SelectedNode = node;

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
        // TreeView(bookMarkTreeView)のマウスホバー
        // ============================================================
        private void bookMarkTreeView_MouseMove(object sender, MouseEventArgs e)
        {
            var node = bookMarkTreeView.GetNodeAt(e.Location);

            // マウスホバーで薄く塗る
            if (bookmarkHoverNode != node)
            {
                bookmarkHoverNode = node;
                bookMarkTreeView.Invalidate();
            }
        }

        // ============================================================
        // 全削除を押したとき
        // ============================================================
        private void alldeleteBtn_Click(object sender, EventArgs e)
        {

            if (_bookmarkData.Items.Count == 0)
            {
                return;
            }

            // 削除確認
            DialogResult result = MessageBox.Show(
                "登録されているブックマークをすべて削除します。\n\n" +
                "グループや区切り線も含めて削除されます。\n" +
                "よろしいですか？",
                "ブックマークの全削除",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                return;
            }

            // ブックマークをすべて削除
            _bookmarkData.Items.Clear();

            // ツリーを更新
            LoadBookmarkTree();

            // 選択状態を解除
            bookMarkTreeView.SelectedNode = null;

            /*
            MessageBox.Show(
                "すべてのブックマークを削除しました。\n\n" +
                "変更を保存するには「OK」を押してください。",
                "ブックマークの全削除",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            */


            UpdateButtonState();

        }

        // ============================================================
        // ボタンの有効・無効を更新
        // ============================================================
        private void UpdateButtonState()
        {
            TreeNode? node = bookMarkTreeView.SelectedNode;

            // 登録項目があるか
            bool hasItems = _bookmarkData.Items.Count > 0;

            // 全削除：登録項目があれば有効
            alldeleteBtn.Enabled = hasItems;

            // 編集：グループまたはブックマークが選択されている場合
            bool isEditable =
                node?.Tag is BookmarkItem selectedItem &&
                selectedItem.Type != BookmarkItemType.Separator;

            editBtn.Enabled = isEditable;

            // 削除：何か選択されていれば有効
            deleteBtn.Enabled = node?.Tag is BookmarkItem;

            // 上へ・下へ：初期状態は無効
            upBtn.Enabled = false;
            downBtn.Enabled = false;

            if (node?.Tag is not BookmarkItem item)
            {
                return;
            }

            // グループ内のブックマークの場合
            if (node.Parent?.Tag is BookmarkItem parentGroup &&
                parentGroup.Type == BookmarkItemType.Group)
            {
                // グループの先頭・末尾ではグループ外への移動も可能
                upBtn.Enabled = true;
                downBtn.Enabled = true;
                return;
            }

            // 最上位の項目の場合
            int index = _bookmarkData.Items.IndexOf(item);

            if (index < 0)
            {
                return;
            }

            upBtn.Enabled = index > 0;
            downBtn.Enabled = index < _bookmarkData.Items.Count - 1;
        }

        // ============================================================
        // TreeViewの選択変更
        // ============================================================
        private void bookMarkTreeView_AfterSelect(object sender, TreeViewEventArgs e)
        {
            UpdateButtonState();
        }
    }
}
