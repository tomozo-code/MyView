namespace MyView
{
    partial class Form8
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form8));
            statusStrip1 = new StatusStrip();
            panel1 = new Panel();
            editBtn = new Button();
            downBtn = new Button();
            upBtn = new Button();
            separatorBtn = new Button();
            deleteBtn = new Button();
            groupBtn = new Button();
            addBtn = new Button();
            CancelBtn = new Button();
            OkBtn = new Button();
            bookMarkTreeView = new TreeView();
            label1 = new Label();
            panel2 = new Panel();
            panel1.SuspendLayout();
            panel2.SuspendLayout();
            SuspendLayout();
            // 
            // statusStrip1
            // 
            statusStrip1.Font = new Font("Yu Gothic UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            statusStrip1.Location = new Point(0, 470);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(506, 22);
            statusStrip1.TabIndex = 0;
            statusStrip1.Text = "statusStrip1";
            // 
            // panel1
            // 
            panel1.Controls.Add(editBtn);
            panel1.Controls.Add(downBtn);
            panel1.Controls.Add(upBtn);
            panel1.Controls.Add(separatorBtn);
            panel1.Controls.Add(deleteBtn);
            panel1.Controls.Add(groupBtn);
            panel1.Controls.Add(addBtn);
            panel1.Controls.Add(CancelBtn);
            panel1.Controls.Add(OkBtn);
            panel1.Dock = DockStyle.Right;
            panel1.Location = new Point(359, 28);
            panel1.Name = "panel1";
            panel1.Size = new Size(147, 442);
            panel1.TabIndex = 8;
            // 
            // editBtn
            // 
            editBtn.Location = new Point(13, 178);
            editBtn.Name = "editBtn";
            editBtn.Size = new Size(120, 30);
            editBtn.TabIndex = 8;
            editBtn.Text = "編集...";
            editBtn.UseVisualStyleBackColor = true;
            editBtn.Click += editBtn_Click;
            // 
            // downBtn
            // 
            downBtn.Location = new Point(13, 322);
            downBtn.Name = "downBtn";
            downBtn.Size = new Size(120, 30);
            downBtn.TabIndex = 7;
            downBtn.Text = "下へ";
            downBtn.UseVisualStyleBackColor = true;
            downBtn.Click += downBtn_Click;
            // 
            // upBtn
            // 
            upBtn.Location = new Point(13, 286);
            upBtn.Name = "upBtn";
            upBtn.Size = new Size(120, 30);
            upBtn.TabIndex = 6;
            upBtn.Text = "上へ";
            upBtn.UseVisualStyleBackColor = true;
            upBtn.Click += upBtn_Click;
            // 
            // separatorBtn
            // 
            separatorBtn.Location = new Point(13, 250);
            separatorBtn.Name = "separatorBtn";
            separatorBtn.Size = new Size(120, 30);
            separatorBtn.TabIndex = 5;
            separatorBtn.Text = "セパレーター";
            separatorBtn.UseVisualStyleBackColor = true;
            separatorBtn.Click += separatorBtn_Click;
            // 
            // deleteBtn
            // 
            deleteBtn.Location = new Point(13, 214);
            deleteBtn.Name = "deleteBtn";
            deleteBtn.Size = new Size(120, 30);
            deleteBtn.TabIndex = 4;
            deleteBtn.Text = "削除";
            deleteBtn.UseVisualStyleBackColor = true;
            deleteBtn.Click += deleteBtn_Click;
            // 
            // groupBtn
            // 
            groupBtn.Location = new Point(13, 142);
            groupBtn.Name = "groupBtn";
            groupBtn.Size = new Size(120, 30);
            groupBtn.TabIndex = 3;
            groupBtn.Text = "グループ作成...";
            groupBtn.UseVisualStyleBackColor = true;
            groupBtn.Click += groupBtn_Click;
            // 
            // addBtn
            // 
            addBtn.Location = new Point(13, 106);
            addBtn.Name = "addBtn";
            addBtn.Size = new Size(120, 30);
            addBtn.TabIndex = 2;
            addBtn.Text = "追加...";
            addBtn.UseVisualStyleBackColor = true;
            addBtn.Click += addBtn_Click;
            // 
            // CancelBtn
            // 
            CancelBtn.Location = new Point(13, 48);
            CancelBtn.Name = "CancelBtn";
            CancelBtn.Size = new Size(120, 30);
            CancelBtn.TabIndex = 1;
            CancelBtn.Tag = "色彩補正をキャンセルし、ウィンドウを閉じます。";
            CancelBtn.Text = "キャンセル";
            CancelBtn.UseVisualStyleBackColor = true;
            CancelBtn.Click += CancelBtn_Click;
            // 
            // OkBtn
            // 
            OkBtn.Location = new Point(13, 12);
            OkBtn.Name = "OkBtn";
            OkBtn.Size = new Size(120, 30);
            OkBtn.TabIndex = 0;
            OkBtn.Text = "OK";
            OkBtn.UseVisualStyleBackColor = true;
            OkBtn.Click += OkBtn_Click;
            // 
            // bookMarkTreeView
            // 
            bookMarkTreeView.BorderStyle = BorderStyle.FixedSingle;
            bookMarkTreeView.Location = new Point(43, 76);
            bookMarkTreeView.Name = "bookMarkTreeView";
            bookMarkTreeView.Size = new Size(180, 218);
            bookMarkTreeView.TabIndex = 9;
            bookMarkTreeView.DrawNode += bookMarkTreeView_DrawNode;
            bookMarkTreeView.MouseDown += bookMarkTreeView_MouseDown;
            bookMarkTreeView.MouseMove += bookMarkTreeView_MouseMove;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(3, 4);
            label1.Name = "label1";
            label1.Size = new Size(93, 21);
            label1.TabIndex = 10;
            label1.Text = "ブックマーク：";
            // 
            // panel2
            // 
            panel2.Controls.Add(label1);
            panel2.Dock = DockStyle.Top;
            panel2.Location = new Point(0, 0);
            panel2.Name = "panel2";
            panel2.Size = new Size(506, 28);
            panel2.TabIndex = 11;
            // 
            // Form8
            // 
            AutoScaleDimensions = new SizeF(9F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(506, 492);
            Controls.Add(bookMarkTreeView);
            Controls.Add(panel1);
            Controls.Add(panel2);
            Controls.Add(statusStrip1);
            Font = new Font("Yu Gothic UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "Form8";
            StartPosition = FormStartPosition.CenterParent;
            Text = "ブックマークを整理";
            panel1.ResumeLayout(false);
            panel2.ResumeLayout(false);
            panel2.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private StatusStrip statusStrip1;
        private Panel panel1;
        private Button CancelBtn;
        private Button OkBtn;
        private TreeView bookMarkTreeView;
        private Label label1;
        private Panel panel2;
        private Button groupBtn;
        private Button addBtn;
        private Button downBtn;
        private Button upBtn;
        private Button separatorBtn;
        private Button deleteBtn;
        private Button editBtn;
    }
}