using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace DpiProfileSwitch
{
    internal sealed class MonitorRow
    {
        public string Kind { get; set; }
        public string Resolution { get; set; }
        public string Scale { get; set; }
        public string Recommended { get; set; }
        public string Range { get; set; }
    }

    internal sealed class MainWindow : Window
    {
        readonly ProfileStore store = new ProfileStore();
        readonly SwitchEngine engine;

        readonly TextBlock statusText = new TextBlock();
        readonly TextBlock messageText = new TextBlock();
        readonly ListView monitorList = new ListView();
        readonly ListBox profileList = new ListBox();
        readonly ListBox resultList = new ListBox();
        readonly TextBox nameBox = new TextBox();

        readonly Button applyButton = new Button();
        readonly Button recordButton = new Button();
        readonly Button overwriteButton = new Button();
        readonly Button renameButton = new Button();
        readonly Button deleteButton = new Button();
        readonly Button undoButton = new Button();

        internal MainWindow()
        {
            Title = "显示设置配置切换";
            Width = 980;
            Height = 760;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            FontSize = 13;

            engine = new SwitchEngine(store);
            BuildLayout();

            engine.LoadProfiles();
            RefreshView();
            if (!string.IsNullOrEmpty(engine.LoadWarning))
            {
                ShowMessage(engine.LoadWarning, true);
            }
        }

        void BuildLayout()
        {
            StackPanel root = new StackPanel();
            root.Margin = new Thickness(12);

            root.Children.Add(Header("当前状态"));
            statusText.Margin = new Thickness(0, 4, 0, 6);
            statusText.TextWrapping = TextWrapping.Wrap;
            root.Children.Add(statusText);

            GridView view = new GridView();
            view.Columns.Add(Column("显示器", "Kind", 260));
            view.Columns.Add(Column("分辨率", "Resolution", 140));
            view.Columns.Add(Column("当前缩放", "Scale", 100));
            view.Columns.Add(Column("推荐", "Recommended", 80));
            view.Columns.Add(Column("可选范围", "Range", 160));
            monitorList.View = view;
            monitorList.Height = 150;
            monitorList.Margin = new Thickness(0, 0, 0, 10);
            root.Children.Add(monitorList);

            root.Children.Add(Header("已保存的配置"));

            StackPanel nameRow = new StackPanel();
            nameRow.Orientation = Orientation.Horizontal;
            nameRow.Margin = new Thickness(0, 4, 0, 6);
            TextBlock nameLabel = new TextBlock();
            nameLabel.Text = "名称：";
            nameLabel.VerticalAlignment = VerticalAlignment.Center;
            nameRow.Children.Add(nameLabel);
            nameBox.Width = 240;
            nameBox.Margin = new Thickness(0, 0, 8, 0);
            nameRow.Children.Add(nameBox);
            recordButton.Content = "录制为新配置";
            recordButton.Click += OnRecord;
            nameRow.Children.Add(Spaced(recordButton));
            overwriteButton.Content = "覆盖所选";
            overwriteButton.Click += OnOverwrite;
            nameRow.Children.Add(Spaced(overwriteButton));
            renameButton.Content = "重命名所选";
            renameButton.Click += OnRename;
            nameRow.Children.Add(Spaced(renameButton));
            deleteButton.Content = "删除所选";
            deleteButton.Click += OnDelete;
            nameRow.Children.Add(Spaced(deleteButton));
            root.Children.Add(nameRow);

            profileList.DisplayMemberPath = "name";
            profileList.Height = 150;
            profileList.Margin = new Thickness(0, 0, 0, 10);
            profileList.SelectionChanged += OnProfileSelectionChanged;
            root.Children.Add(profileList);

            StackPanel actionRow = new StackPanel();
            actionRow.Orientation = Orientation.Horizontal;
            actionRow.Margin = new Thickness(0, 0, 0, 10);
            applyButton.Content = "切换到所选配置";
            applyButton.Click += OnApply;
            actionRow.Children.Add(Spaced(applyButton));
            undoButton.Content = "撤销上次切换";
            undoButton.Click += OnUndo;
            actionRow.Children.Add(Spaced(undoButton));
            Button refreshButton = new Button();
            refreshButton.Content = "刷新";
            refreshButton.Click += OnRefresh;
            actionRow.Children.Add(refreshButton);
            root.Children.Add(actionRow);

            root.Children.Add(Header("上次操作结果"));
            resultList.Height = 190;
            resultList.Margin = new Thickness(0, 4, 0, 8);
            root.Children.Add(resultList);

            messageText.TextWrapping = TextWrapping.Wrap;
            root.Children.Add(messageText);

            Content = root;
        }

        static TextBlock Header(string text)
        {
            TextBlock block = new TextBlock();
            block.Text = text;
            block.FontWeight = FontWeights.SemiBold;
            block.Margin = new Thickness(0, 6, 0, 2);
            return block;
        }

        static GridViewColumn Column(string header, string path, double width)
        {
            GridViewColumn column = new GridViewColumn();
            column.Header = header;
            column.Width = width;
            column.DisplayMemberBinding = new Binding(path);
            return column;
        }

        static Button Spaced(Button button)
        {
            button.Margin = new Thickness(0, 0, 8, 0);
            return button;
        }

        void RefreshView()        {
            string error;
            bool ok = engine.Refresh(out error);

            string absent = engine.TextValuePresent ? string.Empty : "（注册表无该值，按 100% 计）";
            statusText.Text = string.Format("文本大小：{0}%{1}　　显示器：{2} 块",
                engine.TextPercent, absent, engine.Monitors.Count);

            List<MonitorRow> rows = new List<MonitorRow>();
            foreach (MonitorInfo monitor in engine.Monitors)
            {
                MonitorRow row = new MonitorRow();
                row.Kind = monitor.KindLabel + (string.IsNullOrEmpty(monitor.GdiName) ? string.Empty : " " + monitor.GdiName);
                row.Resolution = monitor.Width > 0 ? monitor.Width + " × " + monitor.Height : "未知";
                row.Scale = monitor.ScalePercent == null ? "未知" : monitor.ScalePercent.Value + "%";
                int? recommended = DisplayConfigService.PercentFromRel(monitor.RecommendedIndex, 0);
                row.Recommended = recommended == null ? "未知" : recommended.Value + "%";
                row.Range = monitor.MinPercent == null || monitor.MaxPercent == null
                    ? "未知"
                    : monitor.MinPercent.Value + "% – " + monitor.MaxPercent.Value + "%";
                rows.Add(row);
            }
            monitorList.ItemsSource = rows;

            int selected = profileList.SelectedIndex;
            profileList.ItemsSource = null;
            profileList.ItemsSource = engine.Profiles;
            if (selected >= 0 && selected < engine.Profiles.Count)
            {
                profileList.SelectedIndex = selected;
            }

            UpdateButtons();
            if (!ok)
            {
                ShowMessage(error, true);
            }
        }

        void UpdateButtons()
        {
            bool hasSelection = profileList.SelectedItem is Profile;
            applyButton.IsEnabled = hasSelection;
            overwriteButton.IsEnabled = hasSelection;
            renameButton.IsEnabled = hasSelection;
            deleteButton.IsEnabled = hasSelection;
            undoButton.IsEnabled = engine.CanUndo;
        }

        void ShowMessage(string text, bool isError)
        {
            messageText.Text = text;
            messageText.Foreground = isError ? Brushes.Firebrick : Brushes.DarkGreen;
        }

        void ShowResults(List<ApplyItem> items)
        {
            List<string> lines = new List<string>();
            foreach (ApplyItem item in items)
            {
                string tag = item.status == ApplyStatus.Success ? "成功" : item.status == ApplyStatus.Skipped ? "跳过" : "失败";
                lines.Add("[" + tag + "] " + item.target + "：" + item.detail);
            }
            resultList.ItemsSource = lines;
        }

        void OnRefresh(object sender, RoutedEventArgs e)
        {
            ShowMessage(string.Empty, false);
            RefreshView();
        }

        void OnProfileSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateButtons();
        }

        void OnRecord(object sender, RoutedEventArgs e)
        {
            string name = nameBox.Text == null ? string.Empty : nameBox.Text.Trim();
            if (name.Length == 0)
            {
                ShowMessage("请先填写配置名称。", true);
                return;
            }
            engine.AddProfile(engine.CreateProfile(name));
            ShowMessage("已录制配置「" + name + "」。", false);
            RefreshView();
        }

        void OnOverwrite(object sender, RoutedEventArgs e)
        {
            Profile selected = profileList.SelectedItem as Profile;
            if (selected == null)
            {
                return;
            }
            Profile replacement = engine.CreateProfile(selected.name);
            replacement.createdAt = selected.createdAt;
            engine.ReplaceProfile(profileList.SelectedIndex, replacement);
            ShowMessage("已用当前状态覆盖配置「" + selected.name + "」。", false);
            RefreshView();
        }

        void OnRename(object sender, RoutedEventArgs e)
        {
            Profile selected = profileList.SelectedItem as Profile;
            if (selected == null)
            {
                return;
            }
            string name = nameBox.Text == null ? string.Empty : nameBox.Text.Trim();
            if (name.Length == 0)
            {
                ShowMessage("请先填写新的配置名称。", true);
                return;
            }
            engine.RenameProfile(profileList.SelectedIndex, name);
            ShowMessage("已重命名为「" + name + "」。", false);
            RefreshView();
        }

        void OnDelete(object sender, RoutedEventArgs e)
        {
            Profile selected = profileList.SelectedItem as Profile;
            if (selected == null)
            {
                return;
            }
            MessageBoxResult answer = MessageBox.Show(this,
                "确定删除配置「" + selected.name + "」？", "删除配置",
                MessageBoxButton.OKCancel, MessageBoxImage.Question);
            if (answer != MessageBoxResult.OK)
            {
                return;
            }
            engine.DeleteProfile(profileList.SelectedIndex);
            ShowMessage("已删除配置「" + selected.name + "」。", false);
            RefreshView();
        }

        void OnApply(object sender, RoutedEventArgs e)
        {
            Profile selected = profileList.SelectedItem as Profile;
            if (selected == null)
            {
                return;
            }
            ShowResults(engine.Apply(selected));
            ShowMessage("已切换到配置「" + selected.name + "」。", false);
            RefreshView();
        }

        void OnUndo(object sender, RoutedEventArgs e)
        {
            ShowResults(engine.Undo());
            ShowMessage("已撤销上次切换。", false);
            RefreshView();
        }
    }
}
