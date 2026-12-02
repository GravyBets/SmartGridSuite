using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using SmartGridSuite.Contracts.SiteDashboard;

namespace SmartGridSuite.Client.Views.Dispatcher.Panes.SiteDashboard
{
    public partial class SiteDashboardTopBarView
    {
        public Func<Task<List<SiteSearchIndexItemDto>>>? SearchIndexProvider { get; set; }
        public int? SelectedTowerId { get; private set; }

        private List<SiteSearchIndexItemDto>? _searchIndex;
        private Task<List<SiteSearchIndexItemDto>>? _searchIndexTask;
        private DateTime _searchIndexLoadedAt;
        private DateTime _searchIndexRetryAfter;
        private bool _settingSearchText;
        private int _suggestionGeneration;

        private async Task EnsureSearchIndexAsync()
        {
            if (SearchIndexProvider == null ||
                DateTime.UtcNow < _searchIndexRetryAfter ||
                (_searchIndex != null && DateTime.UtcNow - _searchIndexLoadedAt < TimeSpan.FromMinutes(15)))
                return;

            try
            {
                var task = _searchIndexTask ??= SearchIndexProvider();
                try
                {
                    var items = await task;
                    _searchIndex = items;
                    _searchIndexLoadedAt = DateTime.UtcNow;
                }
                finally
                {
                    if (ReferenceEquals(_searchIndexTask, task))
                        _searchIndexTask = null;
                }
            }
            catch
            {
                // Keep previously loaded suggestions when connectivity is weak.
                // Manual site loading remains available even without suggestions.
                _searchIndexRetryAfter = DateTime.UtcNow.AddSeconds(30);
            }
        }

        private void CloseSearchSuggestions()
        {
            _suggestionGeneration++;
            if (SearchSuggestionsPopup != null)
                SearchSuggestionsPopup.IsOpen = false;
            if (SearchSuggestionsList != null)
                SearchSuggestionsList.Items.Clear();
        }

        private void SetSearchTextWithoutSuggestions(string value)
        {
            CloseSearchSuggestions();
            SelectedTowerId = null;
            _settingSearchText = true;
            try { SearchTextBox.Text = value; }
            finally { _settingSearchText = false; }
        }

        private async Task RefreshSearchSuggestionsAsync()
        {
            if (_settingSearchText || SearchTextBox == null || SearchSuggestionsPopup == null)
                return;

            var generation = ++_suggestionGeneration;
            var term = SearchTextBox.Text.Trim();
            if (term.Length == 0 || !SearchTextBox.IsKeyboardFocused || !SearchTextBox.IsEnabled)
            {
                CloseSearchSuggestions();
                return;
            }

            if (_searchIndex != null)
                RenderSearchSuggestions(term);
            else
                SearchSuggestionsPopup.IsOpen = false;

            await EnsureSearchIndexAsync();
            if (generation != _suggestionGeneration || !SearchTextBox.IsKeyboardFocused ||
                !SearchTextBox.IsEnabled || !string.Equals(term, SearchTextBox.Text.Trim(), StringComparison.Ordinal))
                return;

            RenderSearchSuggestions(term);
        }

        private static bool IsTowerSeparator(char c) => c == '-' || c == '_' || char.IsWhiteSpace(c);

        private static int MatchLength(SiteSearchIndexItemDto item, string term)
        {
            if (item.SiteId.StartsWith(term, StringComparison.OrdinalIgnoreCase))
                return term.Length;

            if (!item.TowerId.HasValue)
                return 0;

            var normalizedTerm = new string(term.Where(c => !IsTowerSeparator(c)).ToArray());
            var normalizedId = new string(item.SiteId.Where(c => !IsTowerSeparator(c)).ToArray());
            if (normalizedTerm.Length == 0 || !normalizedId.StartsWith(normalizedTerm, StringComparison.OrdinalIgnoreCase))
                return 0;

            var matched = 0;
            for (var i = 0; i < item.SiteId.Length; i++)
                if (!IsTowerSeparator(item.SiteId[i]) && ++matched == normalizedTerm.Length)
                    return i + 1;
            return 0;
        }

        private void RenderSearchSuggestions(string term)
        {
            var list = SearchSuggestionsList;
            var selected = (list.SelectedItem as ListBoxItem)?.Tag as SiteSearchIndexItemDto;
            list.Items.Clear();
            if (_searchIndex == null)
            {
                SearchSuggestionsPopup.IsOpen = false;
                return;
            }

            var matches = _searchIndex
                .Select(item => (Item: item, Length: MatchLength(item, term),
                    FormalMatchIndex: item.TowerId.HasValue
                        ? (item.TowerFormalName ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase)
                        : -1))
                .Where(x => x.Length > 0 || x.FormalMatchIndex >= 0)
                .OrderByDescending(x => string.Equals(x.Item.SiteId, term, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(x => x.Item.TowerId.HasValue &&
                    string.Equals(x.Item.TowerFormalName, term, StringComparison.OrdinalIgnoreCase))
                .ThenBy(x => x.Item.SiteId, StringComparer.OrdinalIgnoreCase)
                .Take(50);

            foreach (var match in matches)
            {
                var item = match.Item;
                var text = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
                text.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
                if (match.Length > 0)
                {
                    var prefix = new Run(item.SiteId.Substring(0, match.Length)) { FontWeight = FontWeights.Bold };
                    prefix.SetResourceReference(TextElement.ForegroundProperty, "InputBorderFocus");
                    text.Inlines.Add(prefix);
                }
                text.Inlines.Add(new Run(item.SiteId.Substring(match.Length)) { FontWeight = FontWeights.SemiBold });
                if (!string.IsNullOrWhiteSpace(item.SiteType))
                    text.Inlines.Add(new Run("  |  " + item.SiteType));
                var formalName = item.TowerId.HasValue ? item.TowerFormalName : "";
                if (!string.IsNullOrWhiteSpace(formalName) &&
                    !string.Equals(formalName, item.SiteId, StringComparison.OrdinalIgnoreCase))
                {
                    text.Inlines.Add(new Run("  |  "));
                    if (match.FormalMatchIndex >= 0)
                    {
                        var start = match.FormalMatchIndex;
                        text.Inlines.Add(new Run(formalName.Substring(0, start)));
                        var nameMatch = new Run(formalName.Substring(start, term.Length)) { FontWeight = FontWeights.Bold };
                        nameMatch.SetResourceReference(TextElement.ForegroundProperty, "InputBorderFocus");
                        text.Inlines.Add(nameMatch);
                        text.Inlines.Add(new Run(formalName.Substring(start + term.Length)));
                    }
                    else
                        text.Inlines.Add(new Run(formalName));
                }
                else
                    formalName = "";
                if (!string.IsNullOrWhiteSpace(item.Address))
                    text.Inlines.Add(new Run("  |  " + item.Address));

                var row = new ListBoxItem { Content = text, Tag = item,
                    ToolTip = string.Join("  |  ", new[] { item.SiteId, item.SiteType, formalName, item.Address }
                        .Where(value => !string.IsNullOrWhiteSpace(value))) };
                list.Items.Add(row);
                if (selected != null && selected.SiteId == item.SiteId && selected.TowerId == item.TowerId)
                    list.SelectedItem = row;
            }

            SearchSuggestionsPopup.IsOpen = list.Items.Count > 0;
        }

        private void SelectSearchSuggestion(ListBoxItem row)
        {
            if (row.Tag is not SiteSearchIndexItemDto item)
                return;
            SetSearchTextWithoutSuggestions(item.SiteId);
            SelectedTowerId = item.TowerId;
            SearchTextBox.CaretIndex = SearchTextBox.Text.Length;
            LoadRequested?.Invoke(this, EventArgs.Empty);
        }

        private bool HandleSuggestionKey(KeyEventArgs e)
        {
            if (!SearchSuggestionsPopup.IsOpen)
                return false;

            var list = SearchSuggestionsList;
            if (e.Key == Key.Escape)
            {
                CloseSearchSuggestions();
                return true;
            }
            if (e.Key == Key.Down || e.Key == Key.Up)
            {
                var index = list.SelectedIndex;
                if (index < 0)
                    index = e.Key == Key.Down ? 0 : list.Items.Count - 1;
                else
                    index = Math.Max(0, Math.Min(list.Items.Count - 1, index + (e.Key == Key.Down ? 1 : -1)));
                list.SelectedIndex = index;
                list.ScrollIntoView(list.SelectedItem);
                return true;
            }
            if (e.Key == Key.Enter && list.SelectedItem is ListBoxItem row)
            {
                SelectSearchSuggestion(row);
                return true;
            }
            return false;
        }

        private void SearchSuggestionsList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(SearchSuggestionsList, source) is ListBoxItem row)
            {
                e.Handled = true;
                SelectSearchSuggestion(row);
            }
        }

        private void SearchTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (!_settingSearchText)
                _ = RefreshSearchSuggestionsAsync();
        }

        private void SearchTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
            => CloseSearchSuggestions();
    }
}
