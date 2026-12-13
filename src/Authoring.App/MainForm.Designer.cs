namespace Authoring.App
{
    partial class MainForm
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
            mainSplit = new System.Windows.Forms.SplitContainer();
            leftSplit = new System.Windows.Forms.SplitContainer();
            assetList = new System.Windows.Forms.ListView();
            assetNameColumn = new System.Windows.Forms.ColumnHeader();
            assetKindColumn = new System.Windows.Forms.ColumnHeader();
            assetLengthColumn = new System.Windows.Forms.ColumnHeader();
            projectTree = new System.Windows.Forms.TreeView();
            tabs = new System.Windows.Forms.TabControl();
            timelineTab = new System.Windows.Forms.TabPage();
            timelineEditor = new Authoring.App.TimelineEditor();
            menuTab = new System.Windows.Forms.TabPage();
            menuEditor = new Authoring.App.MenuEditor();
            slideshowTab = new System.Windows.Forms.TabPage();
            slideshowEditor = new Authoring.App.SlideshowEditor();
            playlistTab = new System.Windows.Forms.TabPage();
            playlistEditor = new Authoring.App.PlaylistEditor();
            flowchartTab = new System.Windows.Forms.TabPage();
            flowchart = new Authoring.App.FlowchartView();
            problemsTab = new System.Windows.Forms.TabPage();
            problemList = new System.Windows.Forms.ListView();
            severityColumn = new System.Windows.Forms.ColumnHeader();
            whereColumn = new System.Windows.Forms.ColumnHeader();
            messageColumn = new System.Windows.Forms.ColumnHeader();
            toolStrip = new System.Windows.Forms.ToolStrip();
            importTool = new System.Windows.Forms.ToolStripButton();
            psdTool = new System.Windows.Forms.ToolStripButton();
            generateTool = new System.Windows.Forms.ToolStripButton();
            toolSeparator = new System.Windows.Forms.ToolStripSeparator();
            previewTool = new System.Windows.Forms.ToolStripButton();
            buildTool = new System.Windows.Forms.ToolStripButton();
            statusStrip = new System.Windows.Forms.StatusStrip();
            budgetLabel = new System.Windows.Forms.ToolStripStatusLabel();
            firstPlayLabel = new System.Windows.Forms.ToolStripStatusLabel();
            menuStrip = new System.Windows.Forms.MenuStrip();
            fileMenu = new System.Windows.Forms.ToolStripMenuItem();
            newMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            openMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            saveMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            saveAsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            fileSeparator = new System.Windows.Forms.ToolStripSeparator();
            exitMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            editMenu = new System.Windows.Forms.ToolStripMenuItem();
            undoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            redoMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            projectMenu = new System.Windows.Forms.ToolStripMenuItem();
            importMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            importPsdMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            projectSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            newPageMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            generateMenusMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            newSlideshowMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            newPlaylistMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            projectSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            settingsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            previewMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            buildMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            assetMenu = new System.Windows.Forms.ContextMenuStrip(components);
            removeAssetMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            treeMenu = new System.Windows.Forms.ContextMenuStrip(components);
            firstPlayMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            deleteItemMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            ((System.ComponentModel.ISupportInitialize)mainSplit).BeginInit();
            ((System.ComponentModel.ISupportInitialize)leftSplit).BeginInit();
            mainSplit.Panel1.SuspendLayout();
            mainSplit.Panel2.SuspendLayout();
            mainSplit.SuspendLayout();
            leftSplit.Panel1.SuspendLayout();
            leftSplit.Panel2.SuspendLayout();
            leftSplit.SuspendLayout();
            tabs.SuspendLayout();
            timelineTab.SuspendLayout();
            menuTab.SuspendLayout();
            slideshowTab.SuspendLayout();
            playlistTab.SuspendLayout();
            flowchartTab.SuspendLayout();
            problemsTab.SuspendLayout();
            toolStrip.SuspendLayout();
            statusStrip.SuspendLayout();
            menuStrip.SuspendLayout();
            assetMenu.SuspendLayout();
            treeMenu.SuspendLayout();
            SuspendLayout();
            // 
            // mainSplit
            // 
            mainSplit.Panel1.Controls.Add(leftSplit);
            mainSplit.Panel2.Controls.Add(tabs);
            mainSplit.Name = "mainSplit";
            mainSplit.Dock = System.Windows.Forms.DockStyle.Fill;
            mainSplit.Size = new System.Drawing.Size(1280, 680);
            mainSplit.SplitterDistance = 290;
            mainSplit.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            // 
            // leftSplit
            // 
            leftSplit.Panel1.Controls.Add(assetList);
            leftSplit.Panel2.Controls.Add(projectTree);
            leftSplit.Name = "leftSplit";
            leftSplit.Dock = System.Windows.Forms.DockStyle.Fill;
            leftSplit.Orientation = System.Windows.Forms.Orientation.Horizontal;
            leftSplit.Size = new System.Drawing.Size(290, 680);
            leftSplit.SplitterDistance = 300;
            // 
            // assetList
            // 
            assetList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { assetNameColumn, assetKindColumn, assetLengthColumn });
            assetList.Name = "assetList";
            assetList.Dock = System.Windows.Forms.DockStyle.Fill;
            assetList.View = System.Windows.Forms.View.Details;
            assetList.FullRowSelect = true;
            assetList.HideSelection = false;
            assetList.UseCompatibleStateImageBehavior = false;
            assetList.AllowDrop = true;
            assetList.ContextMenuStrip = assetMenu;
            assetList.MultiSelect = false;
            assetList.ShowItemToolTips = true;
            assetList.DragEnter += assetList_DragEnter;
            assetList.DragDrop += assetList_DragDrop;
            // 
            // assetNameColumn
            // 
            assetNameColumn.Text = "File";
            assetNameColumn.Width = 150;
            // 
            // assetKindColumn
            // 
            assetKindColumn.Text = "Type";
            assetKindColumn.Width = 60;
            // 
            // assetLengthColumn
            // 
            assetLengthColumn.Text = "Length";
            assetLengthColumn.Width = 60;
            // 
            // projectTree
            // 
            projectTree.Name = "projectTree";
            projectTree.Dock = System.Windows.Forms.DockStyle.Fill;
            projectTree.HideSelection = false;
            projectTree.ContextMenuStrip = treeMenu;
            projectTree.AfterSelect += projectTree_AfterSelect;
            projectTree.NodeMouseClick += projectTree_NodeMouseClick;
            // 
            // tabs
            // 
            tabs.Controls.Add(timelineTab);
            tabs.Controls.Add(menuTab);
            tabs.Controls.Add(slideshowTab);
            tabs.Controls.Add(playlistTab);
            tabs.Controls.Add(flowchartTab);
            tabs.Controls.Add(problemsTab);
            tabs.Name = "tabs";
            tabs.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // timelineTab
            // 
            timelineTab.Controls.Add(timelineEditor);
            timelineTab.Name = "timelineTab";
            timelineTab.Text = "Timeline";
            timelineTab.UseVisualStyleBackColor = true;
            // 
            // timelineEditor
            // 
            timelineEditor.Name = "timelineEditor";
            timelineEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // menuTab
            // 
            menuTab.Controls.Add(menuEditor);
            menuTab.Name = "menuTab";
            menuTab.Text = "Menu";
            menuTab.UseVisualStyleBackColor = true;
            // 
            // menuEditor
            // 
            menuEditor.Name = "menuEditor";
            menuEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // slideshowTab
            // 
            slideshowTab.Controls.Add(slideshowEditor);
            slideshowTab.Name = "slideshowTab";
            slideshowTab.Text = "Slideshow";
            slideshowTab.UseVisualStyleBackColor = true;
            // 
            // slideshowEditor
            // 
            slideshowEditor.Name = "slideshowEditor";
            slideshowEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // playlistTab
            // 
            playlistTab.Controls.Add(playlistEditor);
            playlistTab.Name = "playlistTab";
            playlistTab.Text = "Playlist";
            playlistTab.UseVisualStyleBackColor = true;
            // 
            // playlistEditor
            // 
            playlistEditor.Name = "playlistEditor";
            playlistEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // flowchartTab
            // 
            flowchartTab.Controls.Add(flowchart);
            flowchartTab.Name = "flowchartTab";
            flowchartTab.Text = "Flowchart";
            flowchartTab.UseVisualStyleBackColor = true;
            // 
            // flowchart
            // 
            flowchart.Name = "flowchart";
            flowchart.Dock = System.Windows.Forms.DockStyle.Fill;
            flowchart.Opened += flowchart_Opened;
            // 
            // problemsTab
            // 
            problemsTab.Controls.Add(problemList);
            problemsTab.Name = "problemsTab";
            problemsTab.Text = "Problems";
            problemsTab.UseVisualStyleBackColor = true;
            // 
            // problemList
            // 
            problemList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { severityColumn, whereColumn, messageColumn });
            problemList.Name = "problemList";
            problemList.Dock = System.Windows.Forms.DockStyle.Fill;
            problemList.View = System.Windows.Forms.View.Details;
            problemList.FullRowSelect = true;
            problemList.HideSelection = false;
            problemList.UseCompatibleStateImageBehavior = false;
            // 
            // severityColumn
            // 
            severityColumn.Text = "Severity";
            severityColumn.Width = 80;
            // 
            // whereColumn
            // 
            whereColumn.Text = "Where";
            whereColumn.Width = 220;
            // 
            // messageColumn
            // 
            messageColumn.Text = "Problem";
            messageColumn.Width = 600;
            // 
            // toolStrip
            // 
            toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { importTool, psdTool, generateTool, toolSeparator, previewTool, buildTool });
            toolStrip.Name = "toolStrip";
            // 
            // importTool
            // 
            importTool.Name = "importTool";
            importTool.Text = "Import files";
            importTool.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            importTool.Click += importMenuItem_Click;
            // 
            // psdTool
            // 
            psdTool.Name = "psdTool";
            psdTool.Text = "Import PSD menu";
            psdTool.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            psdTool.Click += importPsdMenuItem_Click;
            // 
            // generateTool
            // 
            generateTool.Name = "generateTool";
            generateTool.Text = "Generate menus";
            generateTool.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            generateTool.Click += generateMenusMenuItem_Click;
            // 
            // toolSeparator
            // 
            toolSeparator.Name = "toolSeparator";
            // 
            // previewTool
            // 
            previewTool.Name = "previewTool";
            previewTool.Text = "Preview (F5)";
            previewTool.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            previewTool.Click += previewMenuItem_Click;
            // 
            // buildTool
            // 
            buildTool.Name = "buildTool";
            buildTool.Text = "Build disc";
            buildTool.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            buildTool.Click += buildMenuItem_Click;
            // 
            // statusStrip
            // 
            statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { budgetLabel, firstPlayLabel });
            statusStrip.Name = "statusStrip";
            // 
            // budgetLabel
            // 
            budgetLabel.Name = "budgetLabel";
            budgetLabel.Spring = true;
            budgetLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // firstPlayLabel
            // 
            firstPlayLabel.Name = "firstPlayLabel";
            // 
            // menuStrip
            // 
            menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileMenu, editMenu, projectMenu });
            menuStrip.Name = "menuStrip";
            // 
            // fileMenu
            // 
            fileMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { newMenuItem, openMenuItem, saveMenuItem, saveAsMenuItem, fileSeparator, exitMenuItem });
            fileMenu.Name = "fileMenu";
            fileMenu.Text = "&File";
            // 
            // newMenuItem
            // 
            newMenuItem.Name = "newMenuItem";
            newMenuItem.Text = "&New project...";
            newMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.N;
            newMenuItem.Click += newMenuItem_Click;
            // 
            // openMenuItem
            // 
            openMenuItem.Name = "openMenuItem";
            openMenuItem.Text = "&Open...";
            openMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.O;
            openMenuItem.Click += openMenuItem_Click;
            // 
            // saveMenuItem
            // 
            saveMenuItem.Name = "saveMenuItem";
            saveMenuItem.Text = "&Save";
            saveMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S;
            saveMenuItem.Click += saveMenuItem_Click;
            // 
            // saveAsMenuItem
            // 
            saveAsMenuItem.Name = "saveAsMenuItem";
            saveAsMenuItem.Text = "Save &as...";
            saveAsMenuItem.Click += saveAsMenuItem_Click;
            // 
            // fileSeparator
            // 
            fileSeparator.Name = "fileSeparator";
            // 
            // exitMenuItem
            // 
            exitMenuItem.Name = "exitMenuItem";
            exitMenuItem.Text = "E&xit";
            exitMenuItem.Click += exitMenuItem_Click;
            // 
            // editMenu
            // 
            editMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { undoMenuItem, redoMenuItem });
            editMenu.Name = "editMenu";
            editMenu.Text = "&Edit";
            // 
            // undoMenuItem
            // 
            undoMenuItem.Name = "undoMenuItem";
            undoMenuItem.Text = "&Undo";
            undoMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Z;
            undoMenuItem.Click += undoMenuItem_Click;
            // 
            // redoMenuItem
            // 
            redoMenuItem.Name = "redoMenuItem";
            redoMenuItem.Text = "&Redo";
            redoMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Y;
            redoMenuItem.Click += redoMenuItem_Click;
            // 
            // projectMenu
            // 
            projectMenu.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { importMenuItem, importPsdMenuItem, projectSeparator1, newPageMenuItem, generateMenusMenuItem, newSlideshowMenuItem, newPlaylistMenuItem, projectSeparator2, settingsMenuItem, previewMenuItem, buildMenuItem });
            projectMenu.Name = "projectMenu";
            projectMenu.Text = "&Project";
            // 
            // importMenuItem
            // 
            importMenuItem.Name = "importMenuItem";
            importMenuItem.Text = "&Import files...";
            importMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.I;
            importMenuItem.Click += importMenuItem_Click;
            // 
            // importPsdMenuItem
            // 
            importPsdMenuItem.Name = "importPsdMenuItem";
            importPsdMenuItem.Text = "Import &PSD menu...";
            importPsdMenuItem.Click += importPsdMenuItem_Click;
            // 
            // projectSeparator1
            // 
            projectSeparator1.Name = "projectSeparator1";
            // 
            // newPageMenuItem
            // 
            newPageMenuItem.Name = "newPageMenuItem";
            newPageMenuItem.Text = "&New blank menu";
            newPageMenuItem.Click += newPageMenuItem_Click;
            // 
            // generateMenusMenuItem
            // 
            generateMenusMenuItem.Name = "generateMenusMenuItem";
            generateMenusMenuItem.Text = "&Generate menus";
            generateMenusMenuItem.Click += generateMenusMenuItem_Click;
            // 
            // newSlideshowMenuItem
            // 
            newSlideshowMenuItem.Name = "newSlideshowMenuItem";
            newSlideshowMenuItem.Text = "New slides&how";
            newSlideshowMenuItem.Click += newSlideshowMenuItem_Click;
            // 
            // newPlaylistMenuItem
            // 
            newPlaylistMenuItem.Name = "newPlaylistMenuItem";
            newPlaylistMenuItem.Text = "New play&list";
            newPlaylistMenuItem.Click += newPlaylistMenuItem_Click;
            // 
            // projectSeparator2
            // 
            projectSeparator2.Name = "projectSeparator2";
            // 
            // settingsMenuItem
            // 
            settingsMenuItem.Name = "settingsMenuItem";
            settingsMenuItem.Text = "Project &settings...";
            settingsMenuItem.Click += settingsMenuItem_Click;
            // 
            // previewMenuItem
            // 
            previewMenuItem.Name = "previewMenuItem";
            previewMenuItem.Text = "Pre&view";
            previewMenuItem.ShortcutKeys = System.Windows.Forms.Keys.F5;
            previewMenuItem.Click += previewMenuItem_Click;
            // 
            // buildMenuItem
            // 
            buildMenuItem.Name = "buildMenuItem";
            buildMenuItem.Text = "&Build disc...";
            buildMenuItem.ShortcutKeys = System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.B;
            buildMenuItem.Click += buildMenuItem_Click;
            // 
            // assetMenu
            // 
            assetMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { removeAssetMenuItem });
            assetMenu.Name = "assetMenu";
            // 
            // removeAssetMenuItem
            // 
            removeAssetMenuItem.Name = "removeAssetMenuItem";
            removeAssetMenuItem.Text = "Remove from project";
            removeAssetMenuItem.Click += removeAssetMenuItem_Click;
            // 
            // treeMenu
            // 
            treeMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { firstPlayMenuItem, deleteItemMenuItem });
            treeMenu.Name = "treeMenu";
            // 
            // firstPlayMenuItem
            // 
            firstPlayMenuItem.Name = "firstPlayMenuItem";
            firstPlayMenuItem.Text = "Play first when the disc is inserted";
            firstPlayMenuItem.Click += firstPlayMenuItem_Click;
            // 
            // deleteItemMenuItem
            // 
            deleteItemMenuItem.Name = "deleteItemMenuItem";
            deleteItemMenuItem.Text = "Delete";
            deleteItemMenuItem.Click += deleteItemMenuItem_Click;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(mainSplit);
            Controls.Add(toolStrip);
            Controls.Add(statusStrip);
            Controls.Add(menuStrip);
            Name = "MainForm";
            ClientSize = new System.Drawing.Size(1280, 760);
            MainMenuStrip = menuStrip;
            MinimumSize = new System.Drawing.Size(1000, 640);
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "DVD Authoring";
            FormClosing += MainForm_FormClosing;
            ((System.ComponentModel.ISupportInitialize)mainSplit).EndInit();
            ((System.ComponentModel.ISupportInitialize)leftSplit).EndInit();
            mainSplit.Panel1.ResumeLayout(false);
            mainSplit.Panel2.ResumeLayout(false);
            mainSplit.ResumeLayout(false);
            mainSplit.PerformLayout();
            leftSplit.Panel1.ResumeLayout(false);
            leftSplit.Panel2.ResumeLayout(false);
            leftSplit.ResumeLayout(false);
            leftSplit.PerformLayout();
            tabs.ResumeLayout(false);
            tabs.PerformLayout();
            timelineTab.ResumeLayout(false);
            timelineTab.PerformLayout();
            menuTab.ResumeLayout(false);
            menuTab.PerformLayout();
            slideshowTab.ResumeLayout(false);
            slideshowTab.PerformLayout();
            playlistTab.ResumeLayout(false);
            playlistTab.PerformLayout();
            flowchartTab.ResumeLayout(false);
            flowchartTab.PerformLayout();
            problemsTab.ResumeLayout(false);
            problemsTab.PerformLayout();
            toolStrip.ResumeLayout(false);
            toolStrip.PerformLayout();
            statusStrip.ResumeLayout(false);
            statusStrip.PerformLayout();
            menuStrip.ResumeLayout(false);
            menuStrip.PerformLayout();
            assetMenu.ResumeLayout(false);
            assetMenu.PerformLayout();
            treeMenu.ResumeLayout(false);
            treeMenu.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.SplitContainer mainSplit;
        private System.Windows.Forms.SplitContainer leftSplit;
        private System.Windows.Forms.ListView assetList;
        private System.Windows.Forms.ColumnHeader assetNameColumn;
        private System.Windows.Forms.ColumnHeader assetKindColumn;
        private System.Windows.Forms.ColumnHeader assetLengthColumn;
        private System.Windows.Forms.TreeView projectTree;
        private System.Windows.Forms.TabControl tabs;
        private System.Windows.Forms.TabPage timelineTab;
        private Authoring.App.TimelineEditor timelineEditor;
        private System.Windows.Forms.TabPage menuTab;
        private Authoring.App.MenuEditor menuEditor;
        private System.Windows.Forms.TabPage slideshowTab;
        private Authoring.App.SlideshowEditor slideshowEditor;
        private System.Windows.Forms.TabPage playlistTab;
        private Authoring.App.PlaylistEditor playlistEditor;
        private System.Windows.Forms.TabPage flowchartTab;
        private Authoring.App.FlowchartView flowchart;
        private System.Windows.Forms.TabPage problemsTab;
        private System.Windows.Forms.ListView problemList;
        private System.Windows.Forms.ColumnHeader severityColumn;
        private System.Windows.Forms.ColumnHeader whereColumn;
        private System.Windows.Forms.ColumnHeader messageColumn;
        private System.Windows.Forms.ToolStrip toolStrip;
        private System.Windows.Forms.ToolStripButton importTool;
        private System.Windows.Forms.ToolStripButton psdTool;
        private System.Windows.Forms.ToolStripButton generateTool;
        private System.Windows.Forms.ToolStripSeparator toolSeparator;
        private System.Windows.Forms.ToolStripButton previewTool;
        private System.Windows.Forms.ToolStripButton buildTool;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel budgetLabel;
        private System.Windows.Forms.ToolStripStatusLabel firstPlayLabel;
        private System.Windows.Forms.MenuStrip menuStrip;
        private System.Windows.Forms.ToolStripMenuItem fileMenu;
        private System.Windows.Forms.ToolStripMenuItem newMenuItem;
        private System.Windows.Forms.ToolStripMenuItem openMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveMenuItem;
        private System.Windows.Forms.ToolStripMenuItem saveAsMenuItem;
        private System.Windows.Forms.ToolStripSeparator fileSeparator;
        private System.Windows.Forms.ToolStripMenuItem exitMenuItem;
        private System.Windows.Forms.ToolStripMenuItem editMenu;
        private System.Windows.Forms.ToolStripMenuItem undoMenuItem;
        private System.Windows.Forms.ToolStripMenuItem redoMenuItem;
        private System.Windows.Forms.ToolStripMenuItem projectMenu;
        private System.Windows.Forms.ToolStripMenuItem importMenuItem;
        private System.Windows.Forms.ToolStripMenuItem importPsdMenuItem;
        private System.Windows.Forms.ToolStripSeparator projectSeparator1;
        private System.Windows.Forms.ToolStripMenuItem newPageMenuItem;
        private System.Windows.Forms.ToolStripMenuItem generateMenusMenuItem;
        private System.Windows.Forms.ToolStripMenuItem newSlideshowMenuItem;
        private System.Windows.Forms.ToolStripMenuItem newPlaylistMenuItem;
        private System.Windows.Forms.ToolStripSeparator projectSeparator2;
        private System.Windows.Forms.ToolStripMenuItem settingsMenuItem;
        private System.Windows.Forms.ToolStripMenuItem previewMenuItem;
        private System.Windows.Forms.ToolStripMenuItem buildMenuItem;
        private System.Windows.Forms.ContextMenuStrip assetMenu;
        private System.Windows.Forms.ToolStripMenuItem removeAssetMenuItem;
        private System.Windows.Forms.ContextMenuStrip treeMenu;
        private System.Windows.Forms.ToolStripMenuItem firstPlayMenuItem;
        private System.Windows.Forms.ToolStripMenuItem deleteItemMenuItem;
    }
}
