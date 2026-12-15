
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Header;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TrackBar;

// ============================================================
// サムネイルを表示するためのユーザーコントロール
// ============================================================

namespace MyView
{
    public partial class imageThumbnailViewer : UserControl
    {
        // ============================================================
        // 画像情報
        // ============================================================
        private class ThumbnailItem
        {
            public Image Thumbnail { get; set; }
            public string FilePath { get; set; }

            public ThumbnailItem(Image thumbnail, string filePath)
            {
                Thumbnail = thumbnail;
                FilePath = filePath;
            }
        }

        // ============================================================
        // フィールド
        // ============================================================
        private readonly List<ThumbnailItem> _items = new();

        // サムネイルサイズ
        private int _thumbnailSize = 256;

        // 選択しているサムネイル番号
        private int _selectedIndex = -1;

        // サムネイルサイズ変更要求イベント
        public event Action<int>? ThumbnailSizeChangeRequested;

        // マウスホバーしているサムネイル番号
        private int _hoveredIndex = -1;

        // サムネイル間隔
        private const int ItemPadding = 14;

        // ファイル名表示領域
        private const int TextHeight = 46;

        // ファイル名表示用ToolTip
        private readonly System.Windows.Forms.ToolTip _thumbnailToolTip =
            new System.Windows.Forms.ToolTip
            {
                // ツールチップが表示されてから消えるまでの時間(10秒)
                AutoPopDelay = 10000,
                // マウスをサムネイルに乗せてから、ツールチップが表示されるまでの待ち時間(0.5秒)
                InitialDelay = 500,
                // 一度ツールチップが表示された後、
                // 別の場所にマウスを移動して、次のツールチップを表示するまでの待ち時間(0.1秒)
                ReshowDelay = 100,
                ShowAlways = true
            };

        // ============================================================
        // マウス押下時の処理
        // ============================================================
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            // フォーカスを取得
            Focus();

            if (e.Button != MouseButtons.Left)
                return;

            if (_items.Count == 0)
                return;

            int cellWidth = _thumbnailSize + ItemPadding;
            int cellHeight = _thumbnailSize + TextHeight + ItemPadding;

            // スクロール位置を考慮して座標を補正
            int x = e.X - AutoScrollPosition.X - ItemPadding;
            //int x = e.X - AutoScrollPosition.X - GetHorizontalPadding();  // 左右中央に配置
            int y = e.Y - AutoScrollPosition.Y - ItemPadding;

            if (x < 0 || y < 0)
                return;

            int columns = GetColumnCount();

            int col = x / cellWidth;
            int row = y / cellHeight;

            if (col >= columns)
                return;

            // セル内の画像・ファイル名領域以外は無視
            if (x % cellWidth >= _thumbnailSize)
                return;

            if (y % cellHeight >= _thumbnailSize + TextHeight)
                return;

            int index = row * columns + col;

            if (index < 0 || index >= _items.Count)
                return;

            // ドラッグ開始位置を記録
            _dragIndex = index;
            _dragStartPoint = e.Location;

            // 選択状態を更新
            SelectImage(index);
        }

        // ============================================================
        // Ctrl + マウスホイールでサムネイルサイズ変更
        // ============================================================
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            // Ctrlキーが押されている場合
            if ((ModifierKeys & Keys.Control) == Keys.Control)
            {
                // 1回の操作で32ピクセル変更
                int change = e.Delta > 0 ? 32 : -32;

                int newSize = Math.Max(
                    64,
                    Math.Min(512, _thumbnailSize + change));

                // サイズ変更要求をForm1へ通知
                if (newSize != _thumbnailSize)
                {
                    ThumbnailSizeChangeRequested?.Invoke(newSize);
                }

                return;
            }

            // Ctrlキーなしなら通常のスクロール
            base.OnMouseWheel(e);
        }

        // ============================================================
        // 矢印キーを入力キーとして扱う
        // ============================================================
        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                    return true;
            }

            return base.IsInputKey(keyData);
        }

        // ============================================================
        // ファイル・フォルダーのドロップイベント
        // ============================================================
        public event DragEventHandler? FileDropped;

        // ============================================================
        // サムネイルのドラッグ管理
        // ============================================================
        private int _dragIndex = -1;
        private Point _dragStartPoint;

        // ============================================================
        // 表示色
        // ============================================================

        // 選択時の背景色（写真の余白部分）
        private Color _selectedBackColor = Color.SkyBlue;
        //private Color _selectedBackColor = Color.FromArgb(220, 235, 255);

        // 選択時の枠線色
        private Color _selectedColor =  Color.RoyalBlue;

        // マウスホバー時の背景色
        //private Color _hoverColor = Color.Gray;
        private Color _hoverColor = Color.DimGray;
        //private Color _hoverColor = Color.FromArgb(235, 240, 245);

        // ============================================================
        // 選択時の背景色
        // ============================================================
        [Category("表示")]
        [Description("選択中のサムネイルの背景色")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color SelectedBackColor
        {
            get => _selectedBackColor;
            set
            {
                _selectedBackColor = value;
                Invalidate();
            }
        }

        // ============================================================
        // 選択時の枠線色
        // ============================================================
        [Category("表示")]
        [Description("選択中のサムネイルの枠線色")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color SelectedBorderColor
        {
            get => _selectedColor;
            set
            {
                _selectedColor = value;
                Invalidate();
            }
        }

        // ============================================================
        // マウスホバー時の背景色
        // ============================================================
        [Category("表示")]
        [Description("マウスホバー中のサムネイルの背景色")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color HoverBackColor
        {
            get => _hoverColor;
            set
            {
                _hoverColor = value;
                Invalidate();
            }
        }


        // ============================================================
        // コンストラクタ
        // ============================================================
        public imageThumbnailViewer()
        {
            InitializeComponent();

            DoubleBuffered = true;
            AutoScroll = true;
            BackColor = Color.White;
            ResizeRedraw = true;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.StandardClick |
                ControlStyles.StandardDoubleClick |
                ControlStyles.Selectable,
                true);

            TabStop = true;

            // ドラッグ＆ドロップを許可
            AllowDrop = true;

        }

        // ============================================================
        // サムネイルサイズ
        // ============================================================
        [DefaultValue(256)]
        public int ThumbnailSize
        {
            get => _thumbnailSize;

            set
            {
                if (value < 64 || value > 512)
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "サムネイルサイズは64～512で指定してください。");

                if (_thumbnailSize == value)
                    return;

                _thumbnailSize = value;

                UpdateScrollArea();
                Invalidate();
            }
        }

        // ============================================================
        // 画像枚数
        // ============================================================
        public int ImageCount => _items.Count;

        // ============================================================
        // 選択中のインデックス
        // ============================================================
        public int SelectedIndex => _selectedIndex;

        // ============================================================
        // 画像を追加
        // ============================================================
        public void AddImage(Image thumbnail, string filePath)
        {
            if (thumbnail == null)
                throw new ArgumentNullException(nameof(thumbnail));

            _items.Add(new ThumbnailItem(thumbnail, filePath));

            UpdateScrollArea();
            Invalidate();
        }

        // ============================================================
        // 画像をすべてクリア
        // ============================================================
        public void ClearImages()
        {
            foreach (ThumbnailItem item in _items)
            {
                item.Thumbnail.Dispose();
            }

            _items.Clear();
            _selectedIndex = -1;

            UpdateScrollArea();
            Invalidate();
        }


        // ============================================================
        // 指定した画像を選択状態にする
        // index           : 選択する画像のインデックス
        // scrollIntoView  : 選択画像が見える位置までスクロールするか
        // ============================================================
        public void SelectImage(int index, bool scrollIntoView = true)
        {
            // インデックスの範囲チェック
            if (index < 0 || index >= _items.Count)
                return;

            // 選択インデックスを更新
            _selectedIndex = index;

            // 選択画像が画面内に表示されるようにスクロール
            if (scrollIntoView)
            {
                int columns = GetColumnCount();

                if (columns < 1)
                    columns = 1;

                int cellWidth = _thumbnailSize + ItemPadding;
                int cellHeight = _thumbnailSize + TextHeight + ItemPadding;

                // 対象画像の行・列
                int row = index / columns;
                int col = index % columns;

                // 対象画像の表示位置（スクロール前の座標）
                int itemLeft = ItemPadding + col * cellWidth;
                //int itemLeft = GetHorizontalPadding() + col * cellWidth;  // 左右中央に配置
                int itemTop = ItemPadding + row * cellHeight;

                int itemRight = itemLeft + _thumbnailSize;
                int itemBottom = itemTop + _thumbnailSize + TextHeight;

                // 現在のスクロール位置
                // AutoScrollPosition の取得値はマイナスになる
                int scrollX = -AutoScrollPosition.X;
                int scrollY = -AutoScrollPosition.Y;

                // スクロール後の位置
                int newScrollX = scrollX;
                int newScrollY = scrollY;

                // 横方向
                if (itemLeft < scrollX)
                {
                    newScrollX = itemLeft;
                }
                else if (itemRight > scrollX + ClientSize.Width)
                {
                    newScrollX = itemRight - ClientSize.Width;
                }

                // 縦方向
                if (itemTop < scrollY)
                {
                    newScrollY = itemTop;
                }
                else if (itemBottom > scrollY + ClientSize.Height)
                {
                    newScrollY = itemBottom - ClientSize.Height;
                }

                // スクロール位置を設定
                if (newScrollX != scrollX || newScrollY != scrollY)
                {
                    AutoScrollPosition = new Point(
                        Math.Max(0, newScrollX),
                        Math.Max(0, newScrollY));
                }
            }

            // 再描画
            Invalidate();
        }


        // ============================================================
        // 列数を計算
        // ============================================================
        private int GetColumnCount()
        {
            int cellWidth = _thumbnailSize + ItemPadding;

            return Math.Max(
                1,
                (ClientSize.Width - ItemPadding) / cellWidth);
        }


        // ============================================================
        // サムネイル全体の左端位置を計算（左右中央配置）
        // ============================================================
        private int GetHorizontalPadding()
        {
            int columns = GetColumnCount();
            int cellWidth = _thumbnailSize + ItemPadding;

            // サムネイル全体の幅（最後の余分な間隔は含めない）
            int totalWidth = columns * cellWidth - ItemPadding;

            // 左右の余白を均等にする
            return Math.Max(
                ItemPadding,
                (ClientSize.Width - totalWidth) / 2);
        }


        // ============================================================
        // マウス座標からサムネイル番号を取得
        // ============================================================
        public int GetThumbnailIndexAt(Point point)
        {
            if (_items.Count == 0)
                return -1;

            int cellWidth = _thumbnailSize + ItemPadding;
            int cellHeight = _thumbnailSize + TextHeight + ItemPadding;

            // スクロール位置を考慮して座標を補正
            int x = point.X - AutoScrollPosition.X - ItemPadding;
            //int x = point.X - AutoScrollPosition.X - GetHorizontalPadding();  // 左右中央に配置
            int y = point.Y - AutoScrollPosition.Y - ItemPadding;

            if (x < 0 || y < 0)
                return -1;

            int columns = GetColumnCount();

            int col = x / cellWidth;
            int row = y / cellHeight;

            if (col >= columns)
                return -1;

            // セル内の画像・ファイル名領域以外は無視
            if (x % cellWidth >= _thumbnailSize)
                return -1;

            if (y % cellHeight >= _thumbnailSize + TextHeight)
                return -1;

            int index = row * columns + col;

            if (index < 0 || index >= _items.Count)
                return -1;

            return index;
        }

        // ============================================================
        // スクロール領域の更新
        // ============================================================
        private void UpdateScrollArea()
        {
            int columns = GetColumnCount();

            int rows = (_items.Count + columns - 1) / columns;

            int height =
                ItemPadding +
                rows * (_thumbnailSize + TextHeight + ItemPadding);

            AutoScrollMinSize = new Size(0, height);
        }

        // ============================================================
        // 描画
        // ============================================================
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_items.Count == 0)
                return;

            Graphics g = e.Graphics;

            // 描画品質を最高レベル（クッキリ表示）に設定する
            // アンチエイリアスを綺麗にかける
            g.SmoothingMode = SmoothingMode.HighQuality;
            // 高品質な拡大縮小（ボヤけ防止）
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            // 1ピクセルのズレによる滲みを防ぐ
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            int cellWidth = _thumbnailSize + ItemPadding;
            int cellHeight = _thumbnailSize + TextHeight + ItemPadding;

            // 表示幅から列数を取得
            int columns = GetColumnCount();

            // スクロール位置
            int startX = AutoScrollPosition.X;
            int startY = AutoScrollPosition.Y;

            // スクロール位置と左右中央配置
            //int startX = AutoScrollPosition.X + GetHorizontalPadding();
            //int startY = AutoScrollPosition.Y;

            using Font font = new Font("Yu Gothic UI", 12f, FontStyle.Regular);

            using StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter
            };

            for (int i = 0; i < _items.Count; i++)
            {
                int row = i / columns;
                int col = i % columns;


                Rectangle itemRect = new Rectangle(
                    startX + ItemPadding + col * cellWidth,
                    startY + ItemPadding + row * cellHeight,
                    _thumbnailSize,
                    _thumbnailSize + TextHeight);

                // 表示範囲外は描画しない
                if (!e.ClipRectangle.IntersectsWith(itemRect))
                    continue;

                // ========================================================
                // サムネイル
                // ========================================================
                // 画像の表示領域（正方形）
                Rectangle imageBounds = new Rectangle(
                    itemRect.X - 4,
                    itemRect.Y - 4,
                    _thumbnailSize + 8,
                    _thumbnailSize + 8);

                // 選択・ホバー背景
                if (i == _selectedIndex)
                {
                    // 選択中：写真の余白部分を選択色で塗る
                    using (SolidBrush brush = new SolidBrush(_selectedBackColor))
                    {
                        g.FillRectangle(brush, imageBounds);
                    }
                }
                else if (i == _hoveredIndex)
                {
                    // ホバー中：写真の余白部分をホバー色で塗る
                    using (SolidBrush brush = new SolidBrush(_hoverColor))
                    {
                        g.FillRectangle(brush, imageBounds);
                    }
                }

                // 画像
                Image image = _items[i].Thumbnail;

                Rectangle imageRect = GetImageRectangle(
                    image,
                    imageBounds);

                g.DrawImage(image, imageRect);

                // ========================================================
                // ファイル名
                // ========================================================
                string fileName = Path.GetFileName(_items[i].FilePath);

                Rectangle textRect = new Rectangle(
                    itemRect.X - 4,
                    itemRect.Y + _thumbnailSize + 3,
                    _thumbnailSize + 8,
                    TextHeight + 0);

                // 背景色・文字色・フォント
                Color backColor = Color.Transparent;
                Color foreColor = Color.Black;
                FontStyle fontStyle = FontStyle.Regular;

                if (i == _selectedIndex)
                {
                    // 選択中
                    backColor = _selectedBackColor;
                    foreColor = Color.Black;
                    fontStyle = FontStyle.Bold;
                }
                else if (i == _hoveredIndex)
                {
                    // ホバー中
                    backColor = _hoverColor;
                    foreColor = Color.White;
                }

                // 背景描画
                if (backColor != Color.Transparent)
                {
                    using SolidBrush backBrush = new SolidBrush(backColor);
                    g.FillRectangle(backBrush, textRect);
                }

                // 文字描画
                using Font textFont = new Font(font, fontStyle);
                using SolidBrush textBrush = new SolidBrush(foreColor);

                g.DrawString(
                    fileName,
                    textFont,
                    textBrush,
                    textRect,
                    format);

                // ========================================================
                // 選択枠（写真＋ファイル名）
                // ========================================================
                if (i == _selectedIndex)
                {
                    using (Pen p = new Pen(_selectedColor, 3))
                    {
                        g.DrawRectangle(
                            p,
                            itemRect.X - 4,
                            itemRect.Y - 4,
                            _thumbnailSize + 8,
                            _thumbnailSize + TextHeight + 8);
                    }
                }
            }
        }

        // ============================================================
        // 画像の縦横比を維持した表示領域
        // ============================================================
        private Rectangle GetImageRectangle(Image image, Rectangle bounds)
        {
            float scale = Math.Min(
                (float)bounds.Width / image.Width,
                (float)bounds.Height / image.Height);

            int width = (int)(image.Width * scale);
            int height = (int)(image.Height * scale);

            int x = bounds.X + (bounds.Width - width) / 2;
            int y = bounds.Y + (bounds.Height - height) / 2;

            return new Rectangle(x, y, width, height);
        }


        // ============================================================
        // キーボード操作
        // ============================================================
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (_items.Count == 0)
                return;

            // 矢印キー以外は通常処理
            if (e.KeyCode != Keys.Left &&
                e.KeyCode != Keys.Right &&
                e.KeyCode != Keys.Up &&
                e.KeyCode != Keys.Down)
            {
                return;
            }

            // 現在の選択位置
            int currentIndex = _selectedIndex;

            // 未選択の場合は最初の画像を選択
            if (currentIndex < 0 || currentIndex >= _items.Count)
            {
                currentIndex = 0;
            }

            int columns = GetColumnCount();

            int nextIndex = currentIndex;

            switch (e.KeyCode)
            {
                case Keys.Left:
                    // 左へ
                    if (currentIndex > 0)
                        nextIndex = currentIndex - 1;
                    break;

                case Keys.Right:
                    // 右へ
                    if (currentIndex < _items.Count - 1)
                        nextIndex = currentIndex + 1;
                    break;

                case Keys.Up:
                    // 上へ
                    if (currentIndex - columns >= 0)
                        nextIndex = currentIndex - columns;
                    break;

                case Keys.Down:
                    // 下へ
                    if (currentIndex + columns < _items.Count)
                        nextIndex = currentIndex + columns;
                    break;
            }

            // 選択位置が変わった場合
            if (nextIndex != _selectedIndex)
            {
                // 選択状態を変更して画面内へスクロール
                SelectImage(nextIndex, true);

                // Form1へ選択変更を通知
                ImageSelected?.Invoke(
                    this,
                    new ThumbnailSelectedEventArgs(
                        nextIndex,
                        _items[nextIndex].FilePath));
            }

            // 矢印キーの標準処理を抑制
            e.Handled = true;
            e.SuppressKeyPress = true;
        }



        // ============================================================
        // マウス移動・サムネイルのドラッグ実行
        // ============================================================
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            // --------------------------------------------------------
            // ① サムネイルのドラッグ処理
            // --------------------------------------------------------
            if (e.Button == MouseButtons.Left)
            {
                if (_dragIndex >= 0 && _dragIndex < _items.Count)
                {
                    Size dragSize = SystemInformation.DragSize;

                    Rectangle dragRect = new Rectangle(
                        _dragStartPoint.X - dragSize.Width / 2,
                        _dragStartPoint.Y - dragSize.Height / 2,
                        dragSize.Width,
                        dragSize.Height);

                    // ドラッグ開始位置から一定距離を超えたか確認
                    if (!dragRect.Contains(e.Location))
                    {
                        string fullPath = _items[_dragIndex].FilePath;

                        if (!string.IsNullOrWhiteSpace(fullPath) &&
                            File.Exists(fullPath))
                        {
                            try
                            {
                                var data = new DataObject();

                                data.SetData(
                                    DataFormats.FileDrop,
                                    new string[] { fullPath });

                                DoDragDrop(data, DragDropEffects.Copy);
                            }
                            catch (InvalidOperationException)
                            {
                                // 無視
                            }
                            finally
                            {
                                _dragIndex = -1;
                            }
                        }
                    }
                }
            }

            // --------------------------------------------------------
            // ② マウスホバー処理
            // --------------------------------------------------------
            int newIndex = GetThumbnailIndexAt(e.Location);

            // ホバー対象が変わった場合だけ処理
            if (_hoveredIndex != newIndex)
            {
                _hoveredIndex = newIndex;

                // ファイル名をToolTipに表示
                if (newIndex >= 0 && newIndex < _items.Count)
                {
                    string fileName = Path.GetFileName(
                        _items[newIndex].FilePath);

                    _thumbnailToolTip.SetToolTip(this, fileName);
                }
                else
                {
                    _thumbnailToolTip.SetToolTip(this, string.Empty);
                }

                Invalidate();
            }

            // ホバー対象が変わった場合だけ再描画
            if (_hoveredIndex != newIndex)
            {
                _hoveredIndex = newIndex;
                Invalidate();
            }
        }


        // ============================================================
        // マウスがコントロールから離れたとき
        // ============================================================
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);

            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                Invalidate();
            }

            _thumbnailToolTip.SetToolTip(this, string.Empty);
        }

        // ============================================================
        // マウスボタンを離したとき
        // ============================================================
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButtons.Left)
            {
                _dragIndex = -1;
            }
        }


        // ============================================================
        // マウスクリック
        // ============================================================
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            if (_items.Count == 0)
                return;

            int cellWidth = _thumbnailSize + ItemPadding;
            int cellHeight = _thumbnailSize + TextHeight + ItemPadding;

            // スクロール位置を考慮して座標を補正
            int x = e.X - AutoScrollPosition.X - ItemPadding;
            //int x = e.X - AutoScrollPosition.X - GetHorizontalPadding();  // 左右中央に配置
            int y = e.Y - AutoScrollPosition.Y - ItemPadding;

            if (x < 0 || y < 0)
                return;

            int columns = GetColumnCount();

            int col = x / cellWidth;
            int row = y / cellHeight;

            // 列の範囲外
            if (col >= columns)
                return;

            // セル内の余白部分は無視
            if (x % cellWidth >= _thumbnailSize)
                return;

            if (y % cellHeight >= _thumbnailSize + TextHeight)
                return;

            int index = row * columns + col;

            if (index < 0 || index >= _items.Count)
                return;

            _selectedIndex = index;

            Invalidate();

            ImageSelected?.Invoke(
                this,
                new ThumbnailSelectedEventArgs(
                    index,
                    _items[index].FilePath));
        }

        // ============================================================
        // マウスダブルクリック
        // ============================================================
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);

            if (_items.Count == 0)
                return;

            int cellWidth = _thumbnailSize + ItemPadding;
            int cellHeight = _thumbnailSize + TextHeight + ItemPadding;

            // スクロール位置を考慮
            int x = e.X - AutoScrollPosition.X - ItemPadding;
            //int x = e.X - AutoScrollPosition.X - GetHorizontalPadding();  // 左右中央に配置
            int y = e.Y - AutoScrollPosition.Y - ItemPadding;

            if (x < 0 || y < 0)
                return;

            int columns = GetColumnCount();

            int col = x / cellWidth;
            int row = y / cellHeight;

            if (col >= columns)
                return;

            // 画像とファイル名の表示領域以外は無視
            if (x % cellWidth >= _thumbnailSize)
                return;

            if (y % cellHeight >= _thumbnailSize + TextHeight)
                return;

            int index = row * columns + col;

            if (index < 0 || index >= _items.Count)
                return;

            // 選択状態を更新
            _selectedIndex = index;

            Invalidate();

            // ダブルクリックイベントを通知
            ImageDoubleClicked?.Invoke(
                this,
                new ThumbnailSelectedEventArgs(
                    index,
                    _items[index].FilePath));
        }

        // ============================================================
        // リサイズ
        // ============================================================
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            UpdateScrollArea();
            Invalidate();
        }

        // ============================================================
        // ドラッグ＆ドロップ開始
        // ============================================================
        protected override void OnDragEnter(DragEventArgs e)
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }

            base.OnDragEnter(e);
        }

        // ============================================================
        // ファイル・フォルダーのドロップ
        // ============================================================
        protected override void OnDragDrop(DragEventArgs e)
        {
            base.OnDragDrop(e);

            // Form1側へドロップ情報を通知
            FileDropped?.Invoke(this, e);
        }

        // ============================================================
        // スクロール位置を先頭に戻す
        // ============================================================
        public void ResetScroll()
        {
            AutoScrollPosition = Point.Empty;

            Invalidate();
        }


        // ============================================================
        // 選択イベント
        // ============================================================
        public event EventHandler<ThumbnailSelectedEventArgs>?
            ImageSelected;

        // ダブルクリックイベント
        public event EventHandler<ThumbnailSelectedEventArgs>?
            ImageDoubleClicked;
    }



    // ============================================================
    // 選択イベントの引数
    // ============================================================
    public class ThumbnailSelectedEventArgs : EventArgs
    {
        public int Index { get; }
        public string FilePath { get; }

        public ThumbnailSelectedEventArgs(
            int index,
            string filePath)
        {
            Index = index;
            FilePath = filePath;
        }


    }
}
