
using System;
using System.Collections.Generic;

// ============================================================
// ブックマーク項目の種類
// ============================================================
public enum BookmarkItemType
{
    Group,       // グループ
    Bookmark,    // ブックマーク
    Separator    // セパレーター
}

// ============================================================
// ブックマーク項目
// ============================================================
public class BookmarkItem
{
    // 項目の種類
    public BookmarkItemType Type { get; set; }

    // 表示名
    public string Name { get; set; } = "";

    // フォルダーパス（Bookmarkの場合のみ使用）
    public string Path { get; set; } = "";

    // グループ内のブックマーク
    public List<BookmarkItem> Children { get; set; } = new();
}

// ============================================================
// ブックマーク保存データ
// ============================================================
public class BookmarkData
{
    public List<BookmarkItem> Items { get; set; } = new();
}
