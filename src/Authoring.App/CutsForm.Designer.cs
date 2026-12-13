namespace Authoring.App
{
    partial class CutsForm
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
            cutsLabel = new System.Windows.Forms.Label();
            cutList = new System.Windows.Forms.ListBox();
            addButton = new System.Windows.Forms.Button();
            removeButton = new System.Windows.Forms.Button();
            nameLabel = new System.Windows.Forms.Label();
            nameBox = new System.Windows.Forms.TextBox();
            segmentsLabel = new System.Windows.Forms.Label();
            segmentList = new System.Windows.Forms.CheckedListBox();
            totalLabel = new System.Windows.Forms.Label();
            closeButton = new System.Windows.Forms.Button();
            SuspendLayout();
            // 
            // cutsLabel
            // 
            cutsLabel.Name = "cutsLabel";
            cutsLabel.Text = "Cuts";
            cutsLabel.AutoSize = true;
            cutsLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            cutsLabel.Location = new System.Drawing.Point(12, 12);
            // 
            // cutList
            // 
            cutList.Name = "cutList";
            cutList.IntegralHeight = false;
            cutList.Location = new System.Drawing.Point(12, 34);
            cutList.Size = new System.Drawing.Size(180, 210);
            cutList.SelectedIndexChanged += cutList_SelectedIndexChanged;
            // 
            // addButton
            // 
            addButton.Name = "addButton";
            addButton.Text = "Add cut";
            addButton.AutoSize = false;
            addButton.UseVisualStyleBackColor = true;
            addButton.Location = new System.Drawing.Point(12, 252);
            addButton.Size = new System.Drawing.Size(85, 27);
            addButton.Click += addButton_Click;
            // 
            // removeButton
            // 
            removeButton.Name = "removeButton";
            removeButton.Text = "Remove";
            removeButton.AutoSize = false;
            removeButton.UseVisualStyleBackColor = true;
            removeButton.Location = new System.Drawing.Point(107, 252);
            removeButton.Size = new System.Drawing.Size(85, 27);
            removeButton.Click += removeButton_Click;
            // 
            // nameLabel
            // 
            nameLabel.Name = "nameLabel";
            nameLabel.Text = "Name";
            nameLabel.AutoSize = true;
            nameLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            nameLabel.Location = new System.Drawing.Point(208, 12);
            // 
            // nameBox
            // 
            nameBox.Name = "nameBox";
            nameBox.Location = new System.Drawing.Point(260, 8);
            nameBox.Size = new System.Drawing.Size(368, 23);
            nameBox.Validated += nameBox_Validated;
            // 
            // segmentsLabel
            // 
            segmentsLabel.Name = "segmentsLabel";
            segmentsLabel.Text = "Parts this cut plays (use Split here on the timeline to make parts)";
            segmentsLabel.AutoSize = true;
            segmentsLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            segmentsLabel.Location = new System.Drawing.Point(208, 40);
            // 
            // segmentList
            // 
            segmentList.Name = "segmentList";
            segmentList.CheckOnClick = true;
            segmentList.HorizontalScrollbar = true;
            segmentList.IntegralHeight = false;
            segmentList.Location = new System.Drawing.Point(208, 62);
            segmentList.Size = new System.Drawing.Size(420, 182);
            segmentList.ItemCheck += segmentList_ItemCheck;
            // 
            // totalLabel
            // 
            totalLabel.Name = "totalLabel";
            totalLabel.Text = "";
            totalLabel.AutoSize = true;
            totalLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            totalLabel.Location = new System.Drawing.Point(208, 258);
            // 
            // closeButton
            // 
            closeButton.Name = "closeButton";
            closeButton.Text = "Close";
            closeButton.AutoSize = false;
            closeButton.UseVisualStyleBackColor = true;
            closeButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            closeButton.Location = new System.Drawing.Point(548, 292);
            closeButton.Size = new System.Drawing.Size(80, 27);
            // 
            // CutsForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(cutsLabel);
            Controls.Add(cutList);
            Controls.Add(addButton);
            Controls.Add(removeButton);
            Controls.Add(nameLabel);
            Controls.Add(nameBox);
            Controls.Add(segmentsLabel);
            Controls.Add(segmentList);
            Controls.Add(totalLabel);
            Controls.Add(closeButton);
            Name = "CutsForm";
            ClientSize = new System.Drawing.Size(640, 332);
            Text = "Alternate cuts";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            AcceptButton = closeButton;
            CancelButton = closeButton;
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label cutsLabel;
        private System.Windows.Forms.ListBox cutList;
        private System.Windows.Forms.Button addButton;
        private System.Windows.Forms.Button removeButton;
        private System.Windows.Forms.Label nameLabel;
        private System.Windows.Forms.TextBox nameBox;
        private System.Windows.Forms.Label segmentsLabel;
        private System.Windows.Forms.CheckedListBox segmentList;
        private System.Windows.Forms.Label totalLabel;
        private System.Windows.Forms.Button closeButton;
    }
}
