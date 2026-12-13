namespace Authoring.App
{
    partial class PlaylistEditor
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
            itemList = new System.Windows.Forms.ListView();
            itemNumberColumn = new System.Windows.Forms.ColumnHeader();
            itemNameColumn = new System.Windows.Forms.ColumnHeader();
            itemBar = new System.Windows.Forms.FlowLayoutPanel();
            addBox = new System.Windows.Forms.ComboBox();
            addButton = new System.Windows.Forms.Button();
            removeButton = new System.Windows.Forms.Button();
            upButton = new System.Windows.Forms.Button();
            downButton = new System.Windows.Forms.Button();
            headerTable = new System.Windows.Forms.TableLayoutPanel();
            nameLabel = new System.Windows.Forms.Label();
            nameBox = new System.Windows.Forms.TextBox();
            endLabel = new System.Windows.Forms.Label();
            endActionBox = new System.Windows.Forms.ComboBox();
            itemBar.SuspendLayout();
            headerTable.SuspendLayout();
            SuspendLayout();
            // 
            // itemList
            // 
            itemList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { itemNumberColumn, itemNameColumn });
            itemList.Name = "itemList";
            itemList.Dock = System.Windows.Forms.DockStyle.Fill;
            itemList.View = System.Windows.Forms.View.Details;
            itemList.FullRowSelect = true;
            itemList.HideSelection = false;
            itemList.UseCompatibleStateImageBehavior = false;
            itemList.MultiSelect = false;
            itemList.SelectedIndexChanged += itemList_SelectedIndexChanged;
            // 
            // itemNumberColumn
            // 
            itemNumberColumn.Text = "#";
            itemNumberColumn.Width = 40;
            // 
            // itemNameColumn
            // 
            itemNameColumn.Text = "Plays";
            itemNameColumn.Width = 420;
            // 
            // itemBar
            // 
            itemBar.Controls.Add(addBox);
            itemBar.Controls.Add(addButton);
            itemBar.Controls.Add(removeButton);
            itemBar.Controls.Add(upButton);
            itemBar.Controls.Add(downButton);
            itemBar.Name = "itemBar";
            itemBar.AutoSize = true;
            itemBar.Dock = System.Windows.Forms.DockStyle.Bottom;
            itemBar.Margin = new System.Windows.Forms.Padding(0);
            // 
            // addBox
            // 
            addBox.Name = "addBox";
            addBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            addBox.Anchor = System.Windows.Forms.AnchorStyles.Left;
            addBox.Width = 280;
            addBox.Margin = new System.Windows.Forms.Padding(3, 4, 3, 0);
            // 
            // addButton
            // 
            addButton.Name = "addButton";
            addButton.Text = "Add";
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
            // headerTable
            // 
            headerTable.ColumnCount = 4;
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            headerTable.Controls.Add(nameLabel, 0, 0);
            headerTable.Controls.Add(nameBox, 1, 0);
            headerTable.Controls.Add(endLabel, 2, 0);
            headerTable.Controls.Add(endActionBox, 3, 0);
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
            // endLabel
            // 
            endLabel.Name = "endLabel";
            endLabel.Text = "After the last item";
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
            // PlaylistEditor
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(itemList);
            Controls.Add(itemBar);
            Controls.Add(headerTable);
            Name = "PlaylistEditor";
            Size = new System.Drawing.Size(980, 640);
            itemBar.ResumeLayout(false);
            itemBar.PerformLayout();
            headerTable.ResumeLayout(false);
            headerTable.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.ListView itemList;
        private System.Windows.Forms.ColumnHeader itemNumberColumn;
        private System.Windows.Forms.ColumnHeader itemNameColumn;
        private System.Windows.Forms.FlowLayoutPanel itemBar;
        private System.Windows.Forms.ComboBox addBox;
        private System.Windows.Forms.Button addButton;
        private System.Windows.Forms.Button removeButton;
        private System.Windows.Forms.Button upButton;
        private System.Windows.Forms.Button downButton;
        private System.Windows.Forms.TableLayoutPanel headerTable;
        private System.Windows.Forms.Label nameLabel;
        private System.Windows.Forms.TextBox nameBox;
        private System.Windows.Forms.Label endLabel;
        private System.Windows.Forms.ComboBox endActionBox;
    }
}
