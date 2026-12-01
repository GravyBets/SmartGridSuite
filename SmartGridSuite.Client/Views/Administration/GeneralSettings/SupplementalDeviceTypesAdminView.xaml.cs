using SmartGridSuite.Client.Services;
using SmartGridSuite.Contracts.SiteDashboard;
using System.Windows;
using System.Windows.Controls;

namespace SmartGridSuite.Client.Views.Administration.GeneralSettings
{
    public partial class SupplementalDeviceTypesAdminView : UserControl
    {
        private ApiClient? _api;
        private SupplementalEquipmentTypeDto? _editing;
        private bool _busy;

        public SupplementalDeviceTypesAdminView() => InitializeComponent();

        public void SetApi(ApiClient api) => _api = api;

        public async Task ReloadAsync()
        {
            if (_api == null || _busy)
                return;
            await RunAsync(LoadRowsAsync);
        }

        private async Task LoadRowsAsync()
        {
            var items = await _api!.GetSupplementalEquipmentTypesAsync(activeOnly: false);
            TypesGrid.ItemsSource = items;
            StatusText.Text = $"{items.Count} supplemental device type(s). Used types can be deactivated, not deleted.";
        }

        private async Task RunAsync(Func<Task> action)
        {
            if (_busy || _api == null)
                return;
            _busy = true;
            IsEnabled = false;
            try { await action(); }
            catch (ApiClient.ApiException ex) { StatusText.Text = ex.Body ?? ex.Message; }
            catch (Exception ex) { StatusText.Text = ex.Message; }
            finally
            {
                _busy = false;
                IsEnabled = true;
                UpdateButtons();
            }
        }

        private void UpdateButtons()
        {
            var selected = TypesGrid?.SelectedItem as SupplementalEquipmentTypeDto;
            if (EditButton != null)
                EditButton.IsEnabled = !_busy && selected != null;
            if (DeleteButton != null)
                DeleteButton.IsEnabled = !_busy && selected != null && !selected.HasBeenUsed;
        }

        private async void Reload_Click(object sender, RoutedEventArgs e) => await ReloadAsync();

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            _editing = null;
            EditorTitle.Text = "Add Device Type";
            NameBox.Text = "";
            ActiveBox.IsChecked = true;
            Editor.Visibility = Visibility.Visible;
            NameBox.Focus();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (TypesGrid.SelectedItem is not SupplementalEquipmentTypeDto type)
                return;
            _editing = type;
            EditorTitle.Text = "Edit Device Type";
            NameBox.Text = type.DisplayName;
            ActiveBox.IsChecked = type.IsActive;
            Editor.Visibility = Visibility.Visible;
            NameBox.Focus();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            _editing = null;
            Editor.Visibility = Visibility.Collapsed;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            var name = NameBox.Text.Trim();
            if (name.Length == 0)
            {
                StatusText.Text = "Device name is required.";
                NameBox.Focus();
                return;
            }

            var editing = _editing;
            if (editing is { HasBeenUsed: true } &&
                !string.Equals(editing.DisplayName, name, StringComparison.Ordinal))
            {
                var confirm = MessageBox.Show(
                    $"Rename {editing.DisplayName} to {name}?\n\n" +
                    $"{editing.InstalledCount} currently installed device(s) will display the new name. Historical records remain unchanged.",
                    "Rename Device Type", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes)
                    return;
            }

            var request = new SaveSupplementalEquipmentTypeRequest
            {
                DisplayName = name,
                IsActive = ActiveBox.IsChecked == true
            };
            await RunAsync(async () =>
            {
                var saved = editing == null
                    ? await _api!.CreateSupplementalEquipmentTypeAsync(request)
                    : await _api!.UpdateSupplementalEquipmentTypeAsync(editing.Id, request);
                if (saved == null)
                    throw new InvalidOperationException("The API returned no saved device type.");
                _editing = null;
                Editor.Visibility = Visibility.Collapsed;
                await LoadRowsAsync();
                StatusText.Text = $"Saved {saved.DisplayName}.";
            });
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (TypesGrid.SelectedItem is not SupplementalEquipmentTypeDto type || type.HasBeenUsed)
                return;
            if (MessageBox.Show($"Permanently delete unused device type {type.DisplayName}?",
                    "Delete Unused Device Type", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            await RunAsync(async () =>
            {
                await _api!.DeleteSupplementalEquipmentTypeAsync(type.Id);
                if (_editing?.Id == type.Id)
                {
                    _editing = null;
                    Editor.Visibility = Visibility.Collapsed;
                }
                await LoadRowsAsync();
                StatusText.Text = $"Deleted unused type {type.DisplayName}.";
            });
        }

        private void TypesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();
    }
}
