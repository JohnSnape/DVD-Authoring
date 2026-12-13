namespace Authoring.App
{
    partial class TimelineEditor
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
            components = new System.ComponentModel.Container();
            picture = new System.Windows.Forms.PictureBox();
            strip = new Authoring.App.TimelineStrip();
            levels = new Authoring.App.AudioLevels();
            timelineButtons = new System.Windows.Forms.FlowLayoutPanel();
            timeLabel = new System.Windows.Forms.Label();
            addChapterButton = new System.Windows.Forms.Button();
            playButton = new System.Windows.Forms.Button();
            scrubSoundBox = new System.Windows.Forms.CheckBox();
            trimStartButton = new System.Windows.Forms.Button();
            trimEndButton = new System.Windows.Forms.Button();
            resetTrimButton = new System.Windows.Forms.Button();
            appendClipButton = new System.Windows.Forms.Button();
            removeClipButton = new System.Windows.Forms.Button();
            splitButton = new System.Windows.Forms.Button();
            addAngleButton = new System.Windows.Forms.Button();
            removeAngleButton = new System.Windows.Forms.Button();
            cutsButton = new System.Windows.Forms.Button();
            sidePanel = new System.Windows.Forms.Panel();
            sideTable = new System.Windows.Forms.TableLayoutPanel();
            chapterPanel = new System.Windows.Forms.Panel();
            chapterList = new System.Windows.Forms.ListView();
            chapterNameColumn = new System.Windows.Forms.ColumnHeader();
            chapterTimeColumn = new System.Windows.Forms.ColumnHeader();
            chapterButtons = new System.Windows.Forms.FlowLayoutPanel();
            deleteChapterButton = new System.Windows.Forms.Button();
            audioPanel = new System.Windows.Forms.Panel();
            audioList = new System.Windows.Forms.ListView();
            audioNameColumn = new System.Windows.Forms.ColumnHeader();
            audioLanguageColumn = new System.Windows.Forms.ColumnHeader();
            audioSourceColumn = new System.Windows.Forms.ColumnHeader();
            audioButtons = new System.Windows.Forms.FlowLayoutPanel();
            addAudioButton = new System.Windows.Forms.Button();
            removeAudioButton = new System.Windows.Forms.Button();
            subtitlePanel = new System.Windows.Forms.Panel();
            subtitleList = new System.Windows.Forms.ListView();
            subtitleNameColumn = new System.Windows.Forms.ColumnHeader();
            subtitleLanguageColumn = new System.Windows.Forms.ColumnHeader();
            subtitleSourceColumn = new System.Windows.Forms.ColumnHeader();
            subtitleButtons = new System.Windows.Forms.FlowLayoutPanel();
            addSubtitleButton = new System.Windows.Forms.Button();
            removeSubtitleButton = new System.Windows.Forms.Button();
            headerTable = new System.Windows.Forms.TableLayoutPanel();
            nameLabel = new System.Windows.Forms.Label();
            nameBox = new System.Windows.Forms.TextBox();
            endLabel = new System.Windows.Forms.Label();
            endActionBox = new System.Windows.Forms.ComboBox();
            menuKeyLabel = new System.Windows.Forms.Label();
            menuKeyBox = new System.Windows.Forms.ComboBox();
            appendMenu = new System.Windows.Forms.ContextMenuStrip(components);
            ((System.ComponentModel.ISupportInitialize)picture).BeginInit();
            timelineButtons.SuspendLayout();
            sidePanel.SuspendLayout();
            sideTable.SuspendLayout();
            chapterPanel.SuspendLayout();
            chapterButtons.SuspendLayout();
            audioPanel.SuspendLayout();
            audioButtons.SuspendLayout();
            subtitlePanel.SuspendLayout();
            subtitleButtons.SuspendLayout();
            headerTable.SuspendLayout();
            appendMenu.SuspendLayout();
            SuspendLayout();
            // 
            // picture
            // 
            picture.Name = "picture";
            picture.Dock = System.Windows.Forms.DockStyle.Fill;
            picture.BackColor = System.Drawing.Color.Black;
            picture.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            picture.TabStop = false;
            // 
            // strip
            // 
            strip.Name = "strip";
            strip.Dock = System.Windows.Forms.DockStyle.Bottom;
            strip.Size = new System.Drawing.Size(500, 90);
            strip.PositionChanged += strip_PositionChanged;
            // 
            // levels
            // 
            levels.Name = "levels";
            levels.Dock = System.Windows.Forms.DockStyle.Bottom;
            levels.Size = new System.Drawing.Size(500, 110);
            // 
            // timelineButtons
            // 
            timelineButtons.Controls.Add(timeLabel);
            timelineButtons.Controls.Add(playButton);
            timelineButtons.Controls.Add(scrubSoundBox);
            timelineButtons.Controls.Add(addChapterButton);
            timelineButtons.Controls.Add(trimStartButton);
            timelineButtons.Controls.Add(trimEndButton);
            timelineButtons.Controls.Add(resetTrimButton);
            timelineButtons.Controls.Add(appendClipButton);
            timelineButtons.Controls.Add(removeClipButton);
            timelineButtons.Controls.Add(splitButton);
            timelineButtons.Controls.Add(addAngleButton);
            timelineButtons.Controls.Add(removeAngleButton);
            timelineButtons.Controls.Add(cutsButton);
            timelineButtons.Name = "timelineButtons";
            timelineButtons.AutoSize = true;
            timelineButtons.Dock = System.Windows.Forms.DockStyle.Bottom;
            timelineButtons.Margin = new System.Windows.Forms.Padding(0);
            // 
            // timeLabel
            // 
            timeLabel.Name = "timeLabel";
            timeLabel.Text = "";
            timeLabel.AutoSize = true;
            timeLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            timeLabel.Margin = new System.Windows.Forms.Padding(3, 8, 12, 0);
            // 
            // playButton
            // 
            playButton.Name = "playButton";
            playButton.Text = "Play sound";
            playButton.AutoSize = true;
            playButton.UseVisualStyleBackColor = true;
            playButton.Click += playButton_Click;
            // 
            // scrubSoundBox
            // 
            scrubSoundBox.Name = "scrubSoundBox";
            scrubSoundBox.Text = "Hear while scrubbing";
            scrubSoundBox.AutoSize = true;
            scrubSoundBox.Checked = true;
            scrubSoundBox.Margin = new System.Windows.Forms.Padding(3, 6, 12, 0);
            // 
            // addChapterButton
            // 
            addChapterButton.Name = "addChapterButton";
            addChapterButton.Text = "Add chapter";
            addChapterButton.AutoSize = true;
            addChapterButton.UseVisualStyleBackColor = true;
            addChapterButton.Click += addChapterButton_Click;
            // 
            // trimStartButton
            // 
            trimStartButton.Name = "trimStartButton";
            trimStartButton.Text = "Trim start";
            trimStartButton.AutoSize = true;
            trimStartButton.UseVisualStyleBackColor = true;
            trimStartButton.Click += trimStartButton_Click;
            // 
            // trimEndButton
            // 
            trimEndButton.Name = "trimEndButton";
            trimEndButton.Text = "Trim end";
            trimEndButton.AutoSize = true;
            trimEndButton.UseVisualStyleBackColor = true;
            trimEndButton.Click += trimEndButton_Click;
            // 
            // resetTrimButton
            // 
            resetTrimButton.Name = "resetTrimButton";
            resetTrimButton.Text = "Reset trim";
            resetTrimButton.AutoSize = true;
            resetTrimButton.UseVisualStyleBackColor = true;
            resetTrimButton.Click += resetTrimButton_Click;
            // 
            // appendClipButton
            // 
            appendClipButton.Name = "appendClipButton";
            appendClipButton.Text = "Add clip";
            appendClipButton.AutoSize = true;
            appendClipButton.UseVisualStyleBackColor = true;
            appendClipButton.Click += appendClipButton_Click;
            // 
            // removeClipButton
            // 
            removeClipButton.Name = "removeClipButton";
            removeClipButton.Text = "Remove clip";
            removeClipButton.AutoSize = true;
            removeClipButton.UseVisualStyleBackColor = true;
            removeClipButton.Click += removeClipButton_Click;
            // 
            // splitButton
            // 
            splitButton.Name = "splitButton";
            splitButton.Text = "Split here";
            splitButton.AutoSize = true;
            splitButton.UseVisualStyleBackColor = true;
            splitButton.Click += splitButton_Click;
            // 
            // addAngleButton
            // 
            addAngleButton.Name = "addAngleButton";
            addAngleButton.Text = "Add angle";
            addAngleButton.AutoSize = true;
            addAngleButton.UseVisualStyleBackColor = true;
            addAngleButton.Click += addAngleButton_Click;
            // 
            // removeAngleButton
            // 
            removeAngleButton.Name = "removeAngleButton";
            removeAngleButton.Text = "Remove angle";
            removeAngleButton.AutoSize = true;
            removeAngleButton.UseVisualStyleBackColor = true;
            removeAngleButton.Click += removeAngleButton_Click;
            // 
            // cutsButton
            // 
            cutsButton.Name = "cutsButton";
            cutsButton.Text = "Cuts...";
            cutsButton.AutoSize = true;
            cutsButton.UseVisualStyleBackColor = true;
            cutsButton.Click += cutsButton_Click;
            // 
            // sidePanel
            // 
            sidePanel.Controls.Add(sideTable);
            sidePanel.Name = "sidePanel";
            sidePanel.Dock = System.Windows.Forms.DockStyle.Right;
            sidePanel.Width = 330;
            // 
            // sideTable
            // 
            sideTable.ColumnCount = 1;
            sideTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            sideTable.Controls.Add(chapterPanel, 0, 0);
            sideTable.Controls.Add(chapterButtons, 0, 1);
            sideTable.Controls.Add(audioPanel, 0, 2);
            sideTable.Controls.Add(audioButtons, 0, 3);
            sideTable.Controls.Add(subtitlePanel, 0, 4);
            sideTable.Controls.Add(subtitleButtons, 0, 5);
            sideTable.RowCount = 6;
            sideTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            sideTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            sideTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 30F));
            sideTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            sideTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 30F));
            sideTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            sideTable.Name = "sideTable";
            sideTable.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // chapterPanel
            // 
            chapterPanel.Controls.Add(chapterList);
            chapterPanel.Name = "chapterPanel";
            chapterPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // chapterList
            // 
            chapterList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { chapterNameColumn, chapterTimeColumn });
            chapterList.Name = "chapterList";
            chapterList.Dock = System.Windows.Forms.DockStyle.Fill;
            chapterList.View = System.Windows.Forms.View.Details;
            chapterList.FullRowSelect = true;
            chapterList.HideSelection = false;
            chapterList.UseCompatibleStateImageBehavior = false;
            chapterList.LabelEdit = true;
            chapterList.SelectedIndexChanged += chapterList_SelectedIndexChanged;
            chapterList.AfterLabelEdit += chapterList_AfterLabelEdit;
            // 
            // chapterNameColumn
            // 
            chapterNameColumn.Text = "Chapter (click again to rename)";
            chapterNameColumn.Width = 190;
            // 
            // chapterTimeColumn
            // 
            chapterTimeColumn.Text = "Time";
            chapterTimeColumn.Width = 90;
            // 
            // chapterButtons
            // 
            chapterButtons.Controls.Add(deleteChapterButton);
            chapterButtons.Name = "chapterButtons";
            chapterButtons.AutoSize = true;
            chapterButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            chapterButtons.Margin = new System.Windows.Forms.Padding(0);
            // 
            // deleteChapterButton
            // 
            deleteChapterButton.Name = "deleteChapterButton";
            deleteChapterButton.Text = "Delete chapter";
            deleteChapterButton.AutoSize = true;
            deleteChapterButton.UseVisualStyleBackColor = true;
            deleteChapterButton.Click += deleteChapterButton_Click;
            // 
            // audioPanel
            // 
            audioPanel.Controls.Add(audioList);
            audioPanel.Name = "audioPanel";
            audioPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // audioList
            // 
            audioList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { audioNameColumn, audioLanguageColumn, audioSourceColumn });
            audioList.Name = "audioList";
            audioList.Dock = System.Windows.Forms.DockStyle.Fill;
            audioList.View = System.Windows.Forms.View.Details;
            audioList.FullRowSelect = true;
            audioList.HideSelection = false;
            audioList.UseCompatibleStateImageBehavior = false;
            audioList.MultiSelect = false;
            audioList.DoubleClick += audioList_DoubleClick;
            audioList.SelectedIndexChanged += audioList_SelectedIndexChanged;
            // 
            // audioNameColumn
            // 
            audioNameColumn.Text = "Audio track";
            audioNameColumn.Width = 130;
            // 
            // audioLanguageColumn
            // 
            audioLanguageColumn.Text = "Lang";
            audioLanguageColumn.Width = 50;
            // 
            // audioSourceColumn
            // 
            audioSourceColumn.Text = "Source";
            audioSourceColumn.Width = 100;
            // 
            // audioButtons
            // 
            audioButtons.Controls.Add(addAudioButton);
            audioButtons.Controls.Add(removeAudioButton);
            audioButtons.Name = "audioButtons";
            audioButtons.AutoSize = true;
            audioButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            audioButtons.Margin = new System.Windows.Forms.Padding(0);
            // 
            // addAudioButton
            // 
            addAudioButton.Name = "addAudioButton";
            addAudioButton.Text = "Add audio file...";
            addAudioButton.AutoSize = true;
            addAudioButton.UseVisualStyleBackColor = true;
            addAudioButton.Click += addAudioButton_Click;
            // 
            // removeAudioButton
            // 
            removeAudioButton.Name = "removeAudioButton";
            removeAudioButton.Text = "Remove";
            removeAudioButton.AutoSize = true;
            removeAudioButton.UseVisualStyleBackColor = true;
            removeAudioButton.Click += removeAudioButton_Click;
            // 
            // subtitlePanel
            // 
            subtitlePanel.Controls.Add(subtitleList);
            subtitlePanel.Name = "subtitlePanel";
            subtitlePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // subtitleList
            // 
            subtitleList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { subtitleNameColumn, subtitleLanguageColumn, subtitleSourceColumn });
            subtitleList.Name = "subtitleList";
            subtitleList.Dock = System.Windows.Forms.DockStyle.Fill;
            subtitleList.View = System.Windows.Forms.View.Details;
            subtitleList.FullRowSelect = true;
            subtitleList.HideSelection = false;
            subtitleList.UseCompatibleStateImageBehavior = false;
            subtitleList.MultiSelect = false;
            subtitleList.DoubleClick += subtitleList_DoubleClick;
            // 
            // subtitleNameColumn
            // 
            subtitleNameColumn.Text = "Subtitles";
            subtitleNameColumn.Width = 130;
            // 
            // subtitleLanguageColumn
            // 
            subtitleLanguageColumn.Text = "Lang";
            subtitleLanguageColumn.Width = 50;
            // 
            // subtitleSourceColumn
            // 
            subtitleSourceColumn.Text = "File";
            subtitleSourceColumn.Width = 100;
            // 
            // subtitleButtons
            // 
            subtitleButtons.Controls.Add(addSubtitleButton);
            subtitleButtons.Controls.Add(removeSubtitleButton);
            subtitleButtons.Name = "subtitleButtons";
            subtitleButtons.AutoSize = true;
            subtitleButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            subtitleButtons.Margin = new System.Windows.Forms.Padding(0);
            // 
            // addSubtitleButton
            // 
            addSubtitleButton.Name = "addSubtitleButton";
            addSubtitleButton.Text = "Add subtitles...";
            addSubtitleButton.AutoSize = true;
            addSubtitleButton.UseVisualStyleBackColor = true;
            addSubtitleButton.Click += addSubtitleButton_Click;
            // 
            // removeSubtitleButton
            // 
            removeSubtitleButton.Name = "removeSubtitleButton";
            removeSubtitleButton.Text = "Remove";
            removeSubtitleButton.AutoSize = true;
            removeSubtitleButton.UseVisualStyleBackColor = true;
            removeSubtitleButton.Click += removeSubtitleButton_Click;
            // 
            // headerTable
            // 
            headerTable.ColumnCount = 6;
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 35F));
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 40F));
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            headerTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            headerTable.Controls.Add(nameLabel, 0, 0);
            headerTable.Controls.Add(nameBox, 1, 0);
            headerTable.Controls.Add(endLabel, 2, 0);
            headerTable.Controls.Add(endActionBox, 3, 0);
            headerTable.Controls.Add(menuKeyLabel, 4, 0);
            headerTable.Controls.Add(menuKeyBox, 5, 0);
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
            // menuKeyLabel
            // 
            menuKeyLabel.Name = "menuKeyLabel";
            menuKeyLabel.Text = "Menu key";
            menuKeyLabel.AutoSize = true;
            menuKeyLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // menuKeyBox
            // 
            menuKeyBox.Name = "menuKeyBox";
            menuKeyBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            menuKeyBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            menuKeyBox.SelectionChangeCommitted += menuKeyBox_SelectionChangeCommitted;
            // 
            // appendMenu
            // 
            appendMenu.Name = "appendMenu";
            // 
            // TimelineEditor
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(picture);
            Controls.Add(levels);
            Controls.Add(strip);
            Controls.Add(timelineButtons);
            Controls.Add(sidePanel);
            Controls.Add(headerTable);
            Name = "TimelineEditor";
            Size = new System.Drawing.Size(960, 640);
            ((System.ComponentModel.ISupportInitialize)picture).EndInit();
            timelineButtons.ResumeLayout(false);
            timelineButtons.PerformLayout();
            sidePanel.ResumeLayout(false);
            sidePanel.PerformLayout();
            sideTable.ResumeLayout(false);
            sideTable.PerformLayout();
            chapterPanel.ResumeLayout(false);
            chapterPanel.PerformLayout();
            chapterButtons.ResumeLayout(false);
            chapterButtons.PerformLayout();
            audioPanel.ResumeLayout(false);
            audioPanel.PerformLayout();
            audioButtons.ResumeLayout(false);
            audioButtons.PerformLayout();
            subtitlePanel.ResumeLayout(false);
            subtitlePanel.PerformLayout();
            subtitleButtons.ResumeLayout(false);
            subtitleButtons.PerformLayout();
            headerTable.ResumeLayout(false);
            headerTable.PerformLayout();
            appendMenu.ResumeLayout(false);
            appendMenu.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.PictureBox picture;
        private Authoring.App.TimelineStrip strip;
        private Authoring.App.AudioLevels levels;
        private System.Windows.Forms.FlowLayoutPanel timelineButtons;
        private System.Windows.Forms.Label timeLabel;
        private System.Windows.Forms.Button addChapterButton;
        private System.Windows.Forms.Button playButton;
        private System.Windows.Forms.CheckBox scrubSoundBox;
        private System.Windows.Forms.Button trimStartButton;
        private System.Windows.Forms.Button trimEndButton;
        private System.Windows.Forms.Button resetTrimButton;
        private System.Windows.Forms.Button appendClipButton;
        private System.Windows.Forms.Button removeClipButton;
        private System.Windows.Forms.Button splitButton;
        private System.Windows.Forms.Button addAngleButton;
        private System.Windows.Forms.Button removeAngleButton;
        private System.Windows.Forms.Button cutsButton;
        private System.Windows.Forms.Panel sidePanel;
        private System.Windows.Forms.TableLayoutPanel sideTable;
        private System.Windows.Forms.Panel chapterPanel;
        private System.Windows.Forms.ListView chapterList;
        private System.Windows.Forms.ColumnHeader chapterNameColumn;
        private System.Windows.Forms.ColumnHeader chapterTimeColumn;
        private System.Windows.Forms.FlowLayoutPanel chapterButtons;
        private System.Windows.Forms.Button deleteChapterButton;
        private System.Windows.Forms.Panel audioPanel;
        private System.Windows.Forms.ListView audioList;
        private System.Windows.Forms.ColumnHeader audioNameColumn;
        private System.Windows.Forms.ColumnHeader audioLanguageColumn;
        private System.Windows.Forms.ColumnHeader audioSourceColumn;
        private System.Windows.Forms.FlowLayoutPanel audioButtons;
        private System.Windows.Forms.Button addAudioButton;
        private System.Windows.Forms.Button removeAudioButton;
        private System.Windows.Forms.Panel subtitlePanel;
        private System.Windows.Forms.ListView subtitleList;
        private System.Windows.Forms.ColumnHeader subtitleNameColumn;
        private System.Windows.Forms.ColumnHeader subtitleLanguageColumn;
        private System.Windows.Forms.ColumnHeader subtitleSourceColumn;
        private System.Windows.Forms.FlowLayoutPanel subtitleButtons;
        private System.Windows.Forms.Button addSubtitleButton;
        private System.Windows.Forms.Button removeSubtitleButton;
        private System.Windows.Forms.TableLayoutPanel headerTable;
        private System.Windows.Forms.Label nameLabel;
        private System.Windows.Forms.TextBox nameBox;
        private System.Windows.Forms.Label endLabel;
        private System.Windows.Forms.ComboBox endActionBox;
        private System.Windows.Forms.Label menuKeyLabel;
        private System.Windows.Forms.ComboBox menuKeyBox;
        private System.Windows.Forms.ContextMenuStrip appendMenu;
    }
}
