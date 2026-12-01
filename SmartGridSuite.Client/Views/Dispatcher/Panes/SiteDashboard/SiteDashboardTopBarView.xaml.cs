using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;

namespace SmartGridSuite.Client.Views.Dispatcher.Panes.SiteDashboard
{
    public partial class SiteDashboardTopBarView : UserControl
    {
        public event EventHandler? LoadRequested;
        public event EventHandler? AddTabRequested;
        public event EventHandler<string?>? SelectedTabChanged;
        public event EventHandler<string?>? CloseTabRequested;
        public event EventHandler<SiteDashboardTabReorderRequestedEventArgs>? TabReorderRequested;
        public event EventHandler? PopOutRequested;

        private bool _syncingTabs;

        private Point _tabDragStartPoint;
        private string? _tabDragSessionKey;

        public SiteDashboardTopBarView()
        {
            InitializeComponent();
            UpdateSearchWatermark();
            Loaded += async (_, _) => await EnsureSearchIndexAsync();
            Unloaded += (_, _) => CloseSearchSuggestions();
        }

        public string SearchText
        {
            get => SearchTextBox.Text;
            set => SetSearchTextWithoutSuggestions(value ?? string.Empty);
        }

        public string AddressText
        {
            get => AddressTextBlock.Text;
            set => AddressTextBlock.Text = string.IsNullOrWhiteSpace(value) ? "—" : value;
        }

        public string CoordinatesText
        {
            get => CoordinatesTextBlock.Text;
            set => CoordinatesTextBlock.Text = string.IsNullOrWhiteSpace(value) ? "—" : value;
        }

        public string StatusText
        {
            get =>
                TopBarStatusTextBlock.Text;

            set =>
                TopBarStatusTextBlock.Text =
                    value ?? string.Empty;
        }

        public void SetLoading(bool isLoading)
        {
            if (isLoading)
                CloseSearchSuggestions();
            SearchTextBox.IsEnabled = !isLoading;
            LoadButton.IsEnabled = !isLoading;
            AddTabButton.IsEnabled = !isLoading;
            SiteTabsControl.IsEnabled = !isLoading;
        }

        public void ResetHeader()
        {
            AddressText = "—";
            CoordinatesText = "—";
            StatusText = "Enter a site ID and load the dashboard.";
        }

        public void SetTabs(IEnumerable<SiteDashboardTabSession> sessions, string? selectedSessionKey)
        {
            _syncingTabs = true;

            SiteTabsControl.Items.Clear();

            var tabIndex = 0;

            foreach (var session in sessions)
            {
                var sessionKey = session.SessionKey;

                var headerGrid = new Grid
                {
                    Margin = new Thickness(0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var titleText = new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(session.HeaderText) ? "Blank" : session.HeaderText,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 2, 0)
                };

                Grid.SetColumn(titleText, 0);
                headerGrid.Children.Add(titleText);

                var closeButton = new Button
                {
                    Content = "×",
                    Tag = sessionKey,
                    ToolTip = "Close tab",
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                if (TryFindResource("TabCloseButtonStyle") is Style closeStyle)
                    closeButton.Style = closeStyle;

                closeButton.Click += CloseButton_Click;

                Grid.SetColumn(closeButton, 1);
                headerGrid.Children.Add(closeButton);

                var tab = new TabItem
                {
                    Header = headerGrid,
                    Tag = sessionKey,
                    Content = new Grid(),
                    Margin = tabIndex == 0
                        ? new Thickness(0, 0, 0, 0)
                        : new Thickness(-4, 0, 0, 0)
                };

                SiteTabsControl.Items.Add(tab);

                if (session.SessionKey == selectedSessionKey)
                    SiteTabsControl.SelectedItem = tab;

                tabIndex++;
            }

            if (SiteTabsControl.SelectedItem is null && SiteTabsControl.Items.Count > 0)
                SiteTabsControl.SelectedIndex = 0;

            _syncingTabs = false;
        }

        public void SetSelectedTab(string? sessionKey)
        {
            _syncingTabs = true;

            foreach (var item in SiteTabsControl.Items.OfType<TabItem>())
            {
                if (Equals(item.Tag, sessionKey))
                {
                    SiteTabsControl.SelectedItem = item;
                    break;
                }
            }

            _syncingTabs = false;
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            CloseSearchSuggestions();
            LoadRequested?.Invoke(this, EventArgs.Empty);
        }

        private void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (HandleSuggestionKey(e))
            {
                e.Handled = true;
                return;
            }
            if (e.Key != Key.Enter && e.Key != Key.Escape)
                return;

            e.Handled = true;
            CloseSearchSuggestions();
            if (e.Key == Key.Enter)
                LoadRequested?.Invoke(this, EventArgs.Empty);
        }

        private void AddTabButton_Click(object sender, RoutedEventArgs e)
        {
            AddTabRequested?.Invoke(this, EventArgs.Empty);
        }

        private void SiteTabsControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncingTabs)
                return;

            if (SiteTabsControl.SelectedItem is TabItem item)
                SelectedTabChanged?.Invoke(this, item.Tag as string);
        }

        private void SiteTabsControl_PreviewMouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            _tabDragSessionKey = null;

            /*
             * Clicking the close button must never begin a tab drag.
             */
            if (FindVisualAncestor<Button>(
                    e.OriginalSource as DependencyObject) is not null)
            {
                return;
            }

            var tab =
                FindVisualAncestor<TabItem>(
                    e.OriginalSource as DependencyObject);

            if (tab?.Tag is not string sessionKey ||
                string.IsNullOrWhiteSpace(sessionKey))
            {
                return;
            }

            _tabDragStartPoint =
                e.GetPosition(SiteTabsControl);

            _tabDragSessionKey =
                sessionKey;
        }

        private void SiteTabsControl_PreviewMouseMove(
            object sender,
            MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed ||
                string.IsNullOrWhiteSpace(_tabDragSessionKey))
            {
                return;
            }

            var currentPoint =
                e.GetPosition(SiteTabsControl);

            var horizontalDistance =
                Math.Abs(
                    currentPoint.X -
                    _tabDragStartPoint.X);

            var verticalDistance =
                Math.Abs(
                    currentPoint.Y -
                    _tabDragStartPoint.Y);

            if (horizontalDistance <
                    SystemParameters.MinimumHorizontalDragDistance &&
                verticalDistance <
                    SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            var sessionKey =
                _tabDragSessionKey;

            _tabDragSessionKey =
                null;

            DragDrop.DoDragDrop(
                SiteTabsControl,
                new DataObject(
                    SiteTabDragDataFormat,
                    sessionKey),
                DragDropEffects.Move);
        }

        private void SiteTabsControl_DragOver(
            object sender,
            DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(
                    SiteTabDragDataFormat))
            {
                return;
            }

            e.Effects =
                DragDropEffects.Move;

            e.Handled =
                true;
        }

        private void SiteTabsControl_Drop(
            object sender,
            DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(
                    SiteTabDragDataFormat))
            {
                return;
            }

            var sessionKey =
                e.Data.GetData(
                    SiteTabDragDataFormat) as string;

            if (string.IsNullOrWhiteSpace(
                    sessionKey))
            {
                return;
            }

            var tabs =
                SiteTabsControl.Items
                    .OfType<TabItem>()
                    .ToList();

            var sourceIndex =
                tabs.FindIndex(
                    x => string.Equals(
                        x.Tag as string,
                        sessionKey,
                        StringComparison.Ordinal));

            if (sourceIndex < 0)
                return;

            var targetTab =
                FindVisualAncestor<TabItem>(
                    e.OriginalSource as DependencyObject);

            var targetIndex =
                targetTab is null
                    ? tabs.Count
                    : tabs.IndexOf(targetTab);

            if (targetTab is not null &&
                targetIndex >= 0)
            {
                var pointInTarget =
                    e.GetPosition(
                        targetTab);

                if (pointInTarget.X >
                    targetTab.ActualWidth / 2.0)
                {
                    targetIndex++;
                }
            }

            if (sourceIndex < targetIndex)
                targetIndex--;

            targetIndex =
                Math.Max(
                    0,
                    Math.Min(
                        targetIndex,
                        tabs.Count - 1));

            if (targetIndex == sourceIndex)
            {
                e.Handled = true;
                return;
            }

            TabReorderRequested?.Invoke(
                this,
                new SiteDashboardTabReorderRequestedEventArgs(
                    sessionKey,
                    targetIndex));

            e.Handled =
                true;
        }

        private const string SiteTabDragDataFormat =
            "SmartGridSuite.SiteDashboardTab";

        private static T? FindVisualAncestor<T>(
            DependencyObject? source)
            where T : DependencyObject
        {
            var current =
                source;

            while (current is not null)
            {
                if (current is T match)
                    return match;

                current =
                    VisualTreeHelper.GetParent(
                        current);
            }

            return null;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            if (sender is Button button)
                CloseTabRequested?.Invoke(this, button.Tag as string);
        }

        //Watermark in Search Box Helpers
        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateSearchWatermark();
            if (_settingSearchText)
                return;
            SelectedTowerId = null;
            _ = RefreshSearchSuggestionsAsync();
        }

        private void UpdateSearchWatermark()
        {
            if (SearchWatermarkTextBlock == null || SearchTextBox == null)
                return;

            SearchWatermarkTextBlock.Visibility =
                string.IsNullOrWhiteSpace(SearchTextBox.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        //Pop-Out Button
        private void PopOutButton_Click(object sender, RoutedEventArgs e)
        {
            PopOutRequested?.Invoke(this, EventArgs.Empty);
        }

        public void SetPopOutButtonVisible(bool isVisible)
        {
            if (PopOutButton is null)
                return;

            PopOutButton.Visibility = isVisible
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        // Copy Buttons
        private const string TopBarCopyGlyph = "\uE8C8";   // Copy
        private const string TopBarCheckGlyph = "\uE73E";  // Check

        private async void CopyAddressButton_Click(object sender, RoutedEventArgs e)
        {
            await CopyTopBarValueWithFeedbackAsync(
                sender,
                AddressTextBlock?.Text,
                "Copy address");
        }

        private async void CopyCoordinatesButton_Click(object sender, RoutedEventArgs e)
        {
            await CopyTopBarValueWithFeedbackAsync(
                sender,
                CoordinatesTextBlock?.Text,
                "Copy coordinates");
        }

        private async Task CopyTopBarValueWithFeedbackAsync(object sender, string? value, string defaultToolTip)
        {
            var cleanValue = (value ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(cleanValue) || cleanValue == "—")
                return;

            if (sender is not Button button)
                return;

            try
            {
                Clipboard.SetText(cleanValue);
            }
            catch
            {
                button.ToolTip = "Could not copy. Try again.";
                return;
            }

            if (button.Content is not TextBlock glyphBlock)
                return;

            var originalToolTip = button.ToolTip;

            glyphBlock.Text = TopBarCheckGlyph;
            button.ToolTip = "Copied!";

            await Task.Delay(TimeSpan.FromSeconds(3));

            glyphBlock.Text = TopBarCopyGlyph;
            button.ToolTip = originalToolTip ?? defaultToolTip;
        }
    }

    public sealed class SiteDashboardTabReorderRequestedEventArgs
        : EventArgs
    {
        public SiteDashboardTabReorderRequestedEventArgs(
            string sessionKey,
            int targetIndex)
        {
            SessionKey =
                sessionKey;

            TargetIndex =
                targetIndex;
        }

        public string SessionKey { get; }

        public int TargetIndex { get; }
    }
}