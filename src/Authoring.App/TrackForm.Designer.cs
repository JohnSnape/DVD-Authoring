namespace Authoring.App
{
    partial class TrackForm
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
            nameLabel = new System.Windows.Forms.Label();
            nameBox = new System.Windows.Forms.TextBox();
            languageLabel = new System.Windows.Forms.Label();
            languageBox = new System.Windows.Forms.TextBox();
            okButton = new System.Windows.Forms.Button();
            cancelButton = new System.Windows.Forms.Button();
            SuspendLayout();
            // 
            // nameLabel
            // 
            nameLabel.Name = "nameLabel";
            nameLabel.Text = "Name";
            nameLabel.AutoSize = true;
            nameLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            nameLabel.Location = new System.Drawing.Point(12, 16);
            // 
            // nameBox
            // 
            nameBox.Name = "nameBox";
            nameBox.Location = new System.Drawing.Point(150, 12);
            nameBox.Size = new System.Drawing.Size(190, 23);
            // 
            // languageLabel
            // 
            languageLabel.Name = "languageLabel";
            languageLabel.Text = "Language code (en, fr)";
            languageLabel.AutoSize = true;
            languageLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            languageLabel.Location = new System.Drawing.Point(12, 48);
            // 
            // languageBox
            // 
            languageBox.Name = "languageBox";
            languageBox.MaxLength = 3;
            languageBox.Location = new System.Drawing.Point(150, 44);
            languageBox.Size = new System.Drawing.Size(60, 23);
            // 
            // okButton
            // 
            okButton.Name = "okButton";
            okButton.Text = "OK";
            okButton.AutoSize = false;
            okButton.UseVisualStyleBackColor = true;
            okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            okButton.Location = new System.Drawing.Point(170, 84);
            okButton.Size = new System.Drawing.Size(80, 27);
            // 
            // cancelButton
            // 
            cancelButton.Name = "cancelButton";
            cancelButton.Text = "Cancel";
            cancelButton.AutoSize = false;
            cancelButton.UseVisualStyleBackColor = true;
            cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            cancelButton.Location = new System.Drawing.Point(260, 84);
            cancelButton.Size = new System.Drawing.Size(80, 27);
            // 
            // TrackForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(nameLabel);
            Controls.Add(nameBox);
            Controls.Add(languageLabel);
            Controls.Add(languageBox);
            Controls.Add(okButton);
            Controls.Add(cancelButton);
            Name = "TrackForm";
            ClientSize = new System.Drawing.Size(354, 124);
            Text = "Track";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            AcceptButton = okButton;
            CancelButton = cancelButton;
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label nameLabel;
        private System.Windows.Forms.TextBox nameBox;
        private System.Windows.Forms.Label languageLabel;
        private System.Windows.Forms.TextBox languageBox;
        private System.Windows.Forms.Button okButton;
        private System.Windows.Forms.Button cancelButton;
    }
}
