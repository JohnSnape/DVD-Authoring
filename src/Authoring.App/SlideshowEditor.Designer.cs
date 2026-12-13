namespace Authoring.App
{
    partial class SlideshowEditor
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            slideList = new System.Windows.Forms.ListView();
            slideNameColumn = new System.Windows.Forms.ColumnHeader();
            slideSecondsColumn = new System.Windows.Forms.ColumnHeader();
            slideTransitionColumn = new System.Windows.Forms.ColumnHeader();
            picture = new System.Windows.Forms.PictureBox();
            slideBar = new System.Windows.Forms.FlowLayoutPanel();
            addButton = new System.Windows.Forms.Button();
            removeButton = new System.Windows.Forms.Button();
            upButton = new System.Windows.Forms.Button();
            downButton = new System.Windows.Forms.Button();
            secondsLabel = new System.Windows.Forms.Label();
            secondsBox = new System.Windows.Forms.NumericUpDown();
            transitionLabel = new System.Windows.Forms.Label();
            transitionBox = new System.Windows.Forms.ComboBox();
            applyAllButton = new System.Windows.Forms.Button();
            totalLabel = new System.Windows.Forms.Label();
            headerTable = new System.Windows.Forms.TableLayoutPanel();
            nameLabel = new System.Windows.Forms.Label();
            nameBox = new System.Windows.Forms.TextBox();
            musicLabel = new System.Windows.Forms.Label();
            musicBox = new System.Windows.Forms.ComboBox();
            endLabel = new System.Windows.Forms.Label();
            endActionBox = new System.Windows.Forms.ComboBox();
            ((System.ComponentModel.ISupportInitialize)picture).BeginInit();
            ((System.ComponentModel.ISupportInitialize)secondsBox).BeginInit();
            slideBar.SuspendLayout();
            headerTable.SuspendLayout();
            SuspendLayout();
            // 
            // slideList
            // 
            slideList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { slideNameColumn, slideSecondsColumn, slideTransitionColumn });
            slideList.Name = "slideList";
            slideList.Dock = System.Windows.Forms.DockStyle.Fill;
            slideList.View = System.Windows.Forms.View.Details;
            slideList.FullRowSelect = true;
            slideList.HideSelection = false;
            slideList.UseCompatibleStateImageBehavior = false;
            slideList.SelectedIndexChanged += slideList_SelectedIndexChanged;
            // 
            // slideNameColumn
            // 
            slideNameColumn.Text = "Picture";
            slideNameColumn.Width = 260;
            // 
            // slideSecondsColumn
            // 
            slideSecondsColumn.Text = "Seconds";
            slideSecondsColumn.Width = 70;
            // 
            // slideTransitionColumn
            // 
            slideTransitionColumn.Text = "Transition in";
            slideTransitionColumn.Width = 110;
            // 
            // picture
            // 
            picture.Name = "picture";
            picture.Dock = System.Windows.Forms.DockStyle.Right;
            picture.Width = 420;
            picture.BackColor = System.Drawing.Color.Black;
            picture.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            picture.TabStop = false;
            // 
            // slideBar
            // 
            slideBar.Controls.Add(addButton);
            slideBar.Controls.Add(removeButton);
            slideBar.Controls.Add(upButton);
            slideBar.Controls.Add(downButton);
            slideBar.Controls.Add(secondsLabel);
            slideBar.Controls.Add(secondsBox);
            slideBar.Controls.Add(transitionLabel);
            slideBar.Controls.Add(transitionBox);
            slideBar.Controls.Add(applyAllButton);
            slideBar.Controls.Add(totalLabel);
            slideBar.Name = "slideBar";
            slideBar.AutoSize = true;
            slideBar.Dock = System.Windows.Forms.DockStyle.Bottom;
            slideBar.Margin = new System.Windows.Forms.Padding(0);
            // 
            // addButton
            // 
            addButton.Name = "addButton";
            addButton.Text = "Add pictures...";
            addButton.AutoSize = true;
            addButton.UseVisualStyleBackColor = true;
            addButton.Click += addButton_Click;
            // 
            // removeButton
            // 
            removeButton.Name = "removeButton";
            removeButton.Text = "Remove";
            removeButton.AutoSize = true;
            removeButton.UseVisualStyleBackColor = true;
            removeButton.Click += removeButton_Click;
            // 
            // upButton
            // 
            upButton.Name = "upButton";
            upButton.Text = "Move up";
            upButton.AutoSize = true;
            upButton.UseVisualStyleBackColor = true;
            upButton.Click += upButton_Click;
            // 
            // downButton
            // 
            downButton.Name = "downButton";
            downButton.Text = "Move down";
            downButton.AutoSize = true;
            downButton.UseVisualStyleBackColor = true;
            downButton.Click += downButton_Click;
            // 
            // secondsLabel
            // 
            secondsLabel.Name = "secondsLabel";
            secondsLabel.Text = "Seconds";
            secondsLabel.AutoSize = true;
            secondsLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            secondsLabel.Margin = new System.Windows.Forms.Padding(16, 8, 3, 0);
            // 
            // secondsBox
            // 
            secondsBox.Name = "secondsBox";
            secondsBox.DecimalPlaces = 1;
            secondsBox.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            secondsBox.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
            secondsBox.Value = new decimal(new int[] { 5, 0, 0, 0 });
            secondsBox.Width = 70;
            secondsBox.Margin = new System.Windows.Forms.Padding(3, 5, 3, 0);
            secondsBox.ValueChanged += secondsBox_ValueChanged;
            // 
            // transitionLabel
            // 
            transitionLabel.Name = "transitionLabel";
            transitionLabel.Text = "Transition";
            transitionLabel.AutoSize = true;
            transitionLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            transitionLabel.Margin = new System.Windows.Forms.Padding(8, 8, 3, 0);
            // 
            // transitionBox
            // 
            transitionBox.Name = "transitionBox";
            transitionBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            transitionBox.Anchor = System.Windows.Forms.AnchorStyles.Left;
            transitionBox.Width = 100;
            transitionBox.Margin = new System.Windows.Forms.Padding(3, 4, 3, 0);
            transitionBox.SelectionChangeCommitted += transitionBox_SelectionChangeCommitted;
            // 
            // applyAllButton
            // 
            applyAllButton.Name = "applyAllButton";
            applyAllButton.Text = "Use for all";
            applyAllButton.AutoSize = true;
            applyAllButton.UseVisualStyleBackColor = true;
            applyAllButton.Click += applyAllButton_Click;
            // 
            // totalLabel
            // 
            totalLabel.Name = "totalLabel";
            totalLabel.Text = "";
            totalLabel.AutoSize = true;
            totalLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            totalLabel.Margin = new System.Windows.Forms.Padding(16, 8, 3, 0);
            // 
            // headerTable
            // 
            headerTable.ColumnCount = 6;
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 30F));
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 30F));
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 40F));
            headerTable.Controls.Add(nameLabel, 0, 0);
            headerTable.Controls.Add(nameBox, 1, 0);
            headerTable.Controls.Add(musicLabel, 2, 0);
            headerTable.Controls.Add(musicBox, 3, 0);
            headerTable.Controls.Add(endLabel, 4, 0);
            headerTable.Controls.Add(endActionBox, 5, 0);
            headerTable.RowCount = 1;
            headerTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            headerTable.Name = "headerTable";
            headerTable.Dock = System.Windows.Forms.DockStyle.Top;
            headerTable.AutoSize = true;
            headerTable.Padding = new System.Windows.Forms.Padding(4);
            // 
            // nameLabel
            // 
            nameLabel.Name = "nameLabel";
            nameLabel.Text = "Name";
            nameLabel.AutoSize = true;
            nameLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // nameBox
            // 
            nameBox.Name = "nameBox";
            nameBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            nameBox.Validated += nameBox_Validated;
            // 
            // musicLabel
            // 
            musicLabel.Name = "musicLabel";
            musicLabel.Text = "Music";
            musicLabel.AutoSize = true;
            musicLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // musicBox
            // 
            musicBox.Name = "musicBox";
            musicBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            musicBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            musicBox.SelectionChangeCommitted += musicBox_SelectionChangeCommitted;
            // 
            // endLabel
            // 
            endLabel.Name = "endLabel";
            endLabel.Text = "When it ends";
            endLabel.AutoSize = true;
            endLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // endActionBox
            // 
            endActionBox.Name = "endActionBox";
            endActionBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            endActionBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            endActionBox.SelectionChangeCommitted += endActionBox_SelectionChangeCommitted;
            // 
            // SlideshowEditor
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(slideList);
            Controls.Add(picture);
            Controls.Add(slideBar);
            Controls.Add(headerTable);
            Name = "SlideshowEditor";
            Size = new System.Drawing.Size(980, 640);
            ((System.ComponentModel.ISupportInitialize)picture).EndInit();
            ((System.ComponentModel.ISupportInitialize)secondsBox).EndInit();
            slideBar.ResumeLayout(false);
            slideBar.PerformLayout();
            headerTable.ResumeLayout(false);
            headerTable.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.ListView slideList;
        private System.Windows.Forms.ColumnHeader slideNameColumn;
        private System.Windows.Forms.ColumnHeader slideSecondsColumn;
        private System.Windows.Forms.ColumnHeader slideTransitionColumn;
        private System.Windows.Forms.PictureBox picture;
        private System.Windows.Forms.FlowLayoutPanel slideBar;
        private System.Windows.Forms.Button addButton;
        private System.Windows.Forms.Button removeButton;
        private System.Windows.Forms.Button upButton;
        private System.Windows.Forms.Button downButton;
        private System.Windows.Forms.Label secondsLabel;
        private System.Windows.Forms.NumericUpDown secondsBox;
        private System.Windows.Forms.Label transitionLabel;
        private System.Windows.Forms.ComboBox transitionBox;
        private System.Windows.Forms.Button applyAllButton;
        private System.Windows.Forms.Label totalLabel;
        private System.Windows.Forms.TableLayoutPanel headerTable;
        private System.Windows.Forms.Label nameLabel;
        private System.Windows.Forms.TextBox nameBox;
        private System.Windows.Forms.Label musicLabel;
        private System.Windows.Forms.ComboBox musicBox;
        private System.Windows.Forms.Label endLabel;
        private System.Windows.Forms.ComboBox endActionBox;
    }
}
