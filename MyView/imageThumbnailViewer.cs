
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Header;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TrackBar;

// ==============================
// サムネイルを表示するためのユーザーコントロール
// ==============================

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

        // マウスホバーしているサムネイル番号
        private int _hoveredIndex = -1;

        // サムネイル間隔
        private const int ItemPadding = 12;

        // ファイル名表示領域
        private const int TextHeight = 36;

        // 選択色
        private readonly Color _selectedColor = Color.CornflowerBlue;
        // マウスホバー色
        private readonly Color _hoverColor = Color.Gray;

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
                ControlStyles.StandardDoubleClick ,
                true);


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
                if (value < 64 || value > 1024)
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "サムネイルサイズは64～1024で指定してください。");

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

            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            int cellWidth = _thumbnailSize + ItemPadding;
            int cellHeight = _thumbnailSize + TextHeight + ItemPadding;

            // 表示幅から列数を取得
            int columns = GetColumnCount();

            // スクロール位置
            int startX = AutoScrollPosition.X;
            int startY = AutoScrollPosition.Y;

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

                // 選択背景
                if (i == _selectedIndex)
                {
                    /*
                    using SolidBrush selectedBrush =
                        new SolidBrush(Color.LightSkyBlue);

                    g.FillRectangle(selectedBrush, itemRect);
                    */

                    // 選択されたアイテム全体の背景を塗り潰す
                    // アルファ値「50」を指定して、半透明に
                    /*
                    using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(50, _selectedColor)))
                    {
                        g.FillRectangle(bgBrush, itemRect.X - 6, itemRect.Y - 6, _thumbnailSize + 12, _thumbnailSize + 12);
                    }
                    */

                    // 選択枠：太めのモダンなアクセント線
                    using (Pen p = new Pen(_selectedColor, 5))
                    {
                        g.DrawRectangle(p, itemRect.X - 4, itemRect.Y - 4, _thumbnailSize + 8, _thumbnailSize + 8);
                    }
                }


                // 画像
                Image image = _items[i].Thumbnail;

                Rectangle imageRect = GetImageRectangle(
                    image,
                    new Rectangle(
                        itemRect.X,
                        itemRect.Y,
                        _thumbnailSize,
                        _thumbnailSize));

                g.DrawImage(image, imageRect);

                // ファイル名
                string fileName = Path.GetFileName(
                    _items[i].FilePath);

                Rectangle textRect = new Rectangle(
                    itemRect.X,
                    itemRect.Y + _thumbnailSize + 3,
                    _thumbnailSize,
                    TextHeight - 3);

                g.DrawString(
                    fileName,
                    font,
                    Brushes.Black,
                    textRect,
                    format);
            }
        }

        // ============================================================
        // 画像の縦横比を維持した表示領域
        // ============================================================
        private Rectangle GetImageRectangle(
            Image image,
            Rectangle bounds)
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
