using SmartGridSuite.Client.Services;
using SmartGridSuite.Contracts.SiteDashboard;
using System.Windows;
using System.Windows.Controls;
using System.Linq;

namespace SmartGridSuite.Client.Views.Dispatcher.Panes.SiteDashboard
{
    public partial class SiteDashboardWorkspaceView
    {
        private ApiClient? _supplementalApi;
        private Func<string>? _supplementalActor;
        private string _supplementalSite = "";
        private int _supplementalGeneration;
        private bool _supplementalLoading;
        private bool _supplementalMutating;
        private readonly HashSet<Guid> _confirmedStandaloneInstalls = new();
        private readonly HashSet<long> _confirmedRemovedDevices = new();
        private List<SupplementalSiteEquipmentDto> _supplementalDevices = new();

        public void ConfigureSupplementalEquipment(ApiClient api, Func<string> actor)
        {
            _supplementalApi = api;
            _supplementalActor = actor;
        }

        public void SetSupplementalEquipmentSite(string? site)
        {
            _supplementalGeneration++;
            _supplementalSite = (site ?? "").Trim().ToUpperInvariant();
            _supplementalDevices.Clear();
            _supplementalLoading = false;
            SetSupplementalStatus("");
            UpdateSupplementalControls();
        }

        private bool CanModifySupplemental =>
            !IsLinemanAccessMode && _supplementalApi != null && _supplementalSite.Length > 0;

        private void SetSupplementalStatus(string message)
        {
            if (SupplementalEquipmentStatus == null)
                return;
            SupplementalEquipmentStatus.Text = message;
            SupplementalEquipmentStatus.Visibility = string.IsNullOrEmpty(message)
                ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdateSupplementalControls()
        {
            if (AddSerializedDeviceButton == null)
                return;
            AddSerializedDeviceButton.Visibility = IsLinemanAccessMode ? Visibility.Collapsed : Visibility.Visible;
            AddSerializedDeviceButton.IsEnabled = CanModifySupplemental && !_supplementalLoading && !_supplementalMutating;
        }

        public async Task RefreshSupplementalEquipmentAsync()
        {
            if (_supplementalApi == null || _supplementalSite.Length == 0 ||
                _supplementalLoading || _supplementalMutating)
                return;

            var site = _supplementalSite;
            var generation = _supplementalGeneration;
            _supplementalLoading = true;
            UpdateSupplementalControls();
            RefreshEquipmentCards();

            try
            {
                var devices = await _supplementalApi.GetSupplementalSiteEquipmentAsync(site);
                if (generation != _supplementalGeneration)
                    return;
                _supplementalDevices = devices;
                SetSupplementalStatus("");
                RefreshEquipmentCards();
            }
            catch (Exception ex)
            {
                if (generation == _supplementalGeneration)
                    SetSupplementalStatus("Additional devices could not be loaded. Reopen Equipment to retry. " + ex.Message);
            }
            finally
            {
                if (generation == _supplementalGeneration)
                {
                    _supplementalLoading = false;
                    UpdateSupplementalControls();
                    RefreshEquipmentCards();
                }
            }
        }

        private void AppendSupplementalDeviceSections()
        {
            foreach (var device in _supplementalDevices)
                AddSerializedDeviceSection(device.DeviceName, null, device.SerialNumber,
                    device.DeviceName, supplementalDevice: device);
            UpdateSupplementalControls();
        }

        private async void AddSerializedDevice_Click(object sender, RoutedEventArgs e)
        {
            if (!CanModifySupplemental || _supplementalMutating || _supplementalLoading || !CanAddReplacementEntry())
                return;
            var generation = _supplementalGeneration;
            _supplementalLoading = true;
            UpdateSupplementalControls();
            try
            {
                var types = await _supplementalApi!.GetSupplementalEquipmentTypesAsync();
                if (generation != _supplementalGeneration) return;
                types = types.Where(x => x.IsActive).OrderBy(x => x.DisplayName).ToList();
                if (types.Count == 0)
                {
                    SetSupplementalStatus("No active device types. Configure them in Administration.");
                    return;
                }
                AddPendingInstallationRow(Guid.NewGuid(), types);
                SetSupplementalStatus("");
            }
            catch (Exception ex)
            {
                if (generation == _supplementalGeneration)
                    SetSupplementalStatus("Could not load device types: " + ex.Message);
            }
            finally
            {
                if (generation == _supplementalGeneration)
                {
                    _supplementalLoading = false;
                    UpdateSupplementalControls();
                    RefreshEquipmentCards();
                }
            }
        }

        private void AddPendingInstallationRow(Guid requestId,
            IReadOnlyCollection<SupplementalEquipmentTypeDto> types, long? selectedTypeId = null,
            string serial = "", bool focus = true, bool standaloneUnconfirmed = false,
            string foundSerial = "")
        {
            if (!CanAddReplacementEntry()) return;
            var card = new Border
            {
                Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(10),
                CornerRadius = new CornerRadius(8),
                BorderBrush = TryFindResource("SurfaceBorder") as System.Windows.Media.Brush,
                BorderThickness = new Thickness(1),
                Background = TryFindResource("SurfaceBg") as System.Windows.Media.Brush
            };
            var root = new StackPanel();
            var header = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.Children.Add(new TextBlock
            {
                Text = "New Device", FontSize = 12, FontWeight = FontWeights.SemiBold,
                Foreground = TryFindResource("TextPrimary") as System.Windows.Media.Brush,
                VerticalAlignment = VerticalAlignment.Center
            });
            var remove = CreateEquipmentTrashButton("Remove entry");
            Grid.SetColumn(remove, 1);
            header.Children.Add(remove);
            root.Children.Add(header);
            var fields = new Grid();
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) });
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) });
            var typeField = new StackPanel { MinWidth = 0 };
            typeField.Children.Add(new TextBlock
            {
                Text = "Type", FontSize = 11, FontWeight = FontWeights.SemiBold,
                Foreground = TryFindResource("TextSecondary") as System.Windows.Media.Brush,
                Margin = new Thickness(0, 0, 0, 4)
            });
            // The shared ComboBox template presents SelectionBoxItem with its
            // item template. Explicitly bind the name for both selected and open states.
            var nameText = new FrameworkElementFactory(typeof(TextBlock));
            nameText.SetBinding(TextBlock.TextProperty,
                new System.Windows.Data.Binding(nameof(SupplementalEquipmentTypeDto.DisplayName)));
            nameText.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            var nameTemplate = new DataTemplate { VisualTree = nameText };

            var picker = new ComboBox
            {
                Style = (Style)FindResource("ModernComboBox"),
                Height = 30, Width = double.NaN, MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                IsEditable = false, ItemTemplate = nameTemplate,
                ItemsSource = types.ToList(), SelectedValuePath = "Id",
                ToolTip = "Required device type"
            };
            if (selectedTypeId.HasValue) picker.SelectedValue = selectedTypeId.Value;
            else picker.SelectedIndex = -1;
            typeField.Children.Add(picker);
            fields.Children.Add(typeField);
            var foundField = (StackPanel)CreateReplacementField("Found Serial #", foundSerial,
                false, "ReplacementOldSerial", "Found Serial #");
            var foundBox = (TextBox)foundField.Children[1];
            foundBox.MaxLength = 255;
            Grid.SetColumn(foundField, 2);
            fields.Children.Add(foundField);
            var serialField = (StackPanel)CreateReplacementField("Left Serial #", serial,
                false, "ReplacementNewSerial", "Left Serial #");
            var serialBox = (TextBox)serialField.Children[1];
            serialBox.MaxLength = 255;
            Grid.SetColumn(serialField, 4);
            fields.Children.Add(serialField);
            root.Children.Add(fields);
            var save = new Button
            {
                Content = "Save w/o Submitting",
                Style = (Style)FindResource("SecondaryButtonStyle"),
                Height = 30, MinWidth = 0, Padding = new Thickness(12, 0, 12, 0),
                Margin = new Thickness(0, 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            root.Children.Add(save);
            card.Child = root;
            var tag = new ReplacementEntryRowTag
            {
                InstallationRequestId = requestId, InstallationTypePicker = picker,
                InstallationSerialBox = serialBox, InstallationFoundSerialBox = foundBox, StandaloneUnconfirmed = standaloneUnconfirmed
            };
            card.Tag = tag;
            void SetLocked(bool locked)
            {
                picker.IsEnabled = !locked;
                serialBox.IsReadOnly = locked;
                foundBox.IsReadOnly = locked;
                remove.IsEnabled = !locked;
                save.Content = tag.StandaloneUnconfirmed ? "Retry Save w/o Submitting" : "Save w/o Submitting";
            }
            SetLocked(standaloneUnconfirmed);
            remove.Click += (_, _) =>
            {
                if (!_supplementalMutating && !tag.StandaloneUnconfirmed)
                    ReplacementEntriesPanel.Children.Remove(card);
            };
            save.Click += async (_, _) =>
            {
                if (!CanModifySupplemental || _supplementalMutating || _supplementalLoading ||
                    !ReplacementEntriesPanel.Children.Contains(card)) return;
                if (picker.SelectedItem is not SupplementalEquipmentTypeDto type ||
                    (!type.IsActive && !tag.StandaloneUnconfirmed) ||
                    (string.IsNullOrWhiteSpace(serialBox.Text) && string.IsNullOrWhiteSpace(foundBox.Text)))
                {
                    MessageBox.Show("Select a device type and enter a Found or Left serial number.",
                        "New Device Required", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                var found = foundBox.Text.Trim();
                var left = serialBox.Text.Trim();
                var installedSerial = left.Length > 0 ? left : found;
                var actor = _supplementalActor?.Invoke()?.Trim() ?? "";
                if (actor.Length == 0) { SetSupplementalStatus("Technician identity is required."); return; }
                if (MessageBox.Show(
                     $"Save {type.DisplayName} ({installedSerial}) directly to this site's serialized devices?\n\n" +
                    "This will update the equipment inventory immediately. It will NOT appear in the write-up or create a Site History write-up. The device addition will still be recorded in equipment audit history.\n\n" +
                    "Use this only to record equipment already installed or when no write-up is needed. Continue?",
                    "Save Without Submitting", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                    MessageBoxResult.No) != MessageBoxResult.Yes) return;
                var site = _supplementalSite;
                var generation = _supplementalGeneration;
                _supplementalMutating = true;
                tag.StandaloneUnconfirmed = true;
                SetLocked(true);
                save.IsEnabled = false;
                UpdateSupplementalControls();
                try
                {
                    var saved = await _supplementalApi!.AddSupplementalSiteEquipmentAsync(site,
                        new AddSupplementalSiteEquipmentRequest
                        {
                            ClientRequestId = requestId, DeviceTypeId = type.Id,
                            SerialNumber = installedSerial, FoundSerial = found, UpdatedBy = actor
                        });
                    if (saved == null) throw new InvalidOperationException("The server returned no saved device.");
                    tag.StandaloneUnconfirmed = false;
                    _confirmedStandaloneInstalls.Add(requestId);
                    foreach (var pendingCard in ReplacementEntriesPanel.Children.OfType<Border>()
                        .Where(x => x.Tag is ReplacementEntryRowTag t && t.InstallationRequestId == requestId).ToList())
                        ReplacementEntriesPanel.Children.Remove(pendingCard);
                    if (string.Equals(site, _supplementalSite, StringComparison.OrdinalIgnoreCase))
                    {
                        _supplementalDevices.RemoveAll(x => x.Id == saved.Id);
                        _supplementalDevices.Add(saved);
                        SetSupplementalStatus("");
                    }
                }
                catch (ApiClient.ApiException ex) when (ex.StatusCode == 400 || ex.StatusCode == 409)
                {
                    tag.StandaloneUnconfirmed = false;
                    if (generation == _supplementalGeneration) SetSupplementalStatus(ex.Body ?? ex.Message);
                }
                catch (Exception ex)
                {
                    if (generation == _supplementalGeneration)
                        SetSupplementalStatus("Save not confirmed. Retry this same entry before submitting a write-up. " + ex.Message);
                }
                finally
                {
                    _supplementalMutating = false;
                    SetLocked(tag.StandaloneUnconfirmed);
                    save.IsEnabled = true;
                    UpdateSupplementalControls();
                    RefreshEquipmentCards();
                    if (string.Equals(SelectedWorkspaceTabKey, "Equipment", StringComparison.OrdinalIgnoreCase))
                        await RefreshSupplementalEquipmentAsync();
                }
            };
            ReplacementEntriesPanel.Children.Add(card);
            if (focus) { card.BringIntoView(); picker.Focus(); }
        }

        private async void RemoveSupplementalDevice_Click(object sender, RoutedEventArgs e)
        {
            if (!CanModifySupplemental || _supplementalMutating || _supplementalLoading ||
                sender is not Button button || button.Tag is not SupplementalSiteEquipmentDto device)
                return;
            var site = _supplementalSite;
            var generation = _supplementalGeneration;
            var pendingSwap = ReplacementEntriesPanel.Children.OfType<Border>().Any(x =>
                x.Tag is ReplacementEntryRowTag t && t.SupplementalDeviceId == device.Id && (!t.BadFromStock || t.StockFromSwap));
            var warning = pendingSwap
                ? "\n\nThe pending Swap entry and its associated Bad From Stock entries will also be removed."
                : "";
            if (MessageBox.Show($"Remove {device.DeviceName} ({device.SerialNumber}) from this site?\n\nHistory will be retained.{warning}",
                "Remove Serialized Device", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            var actor = _supplementalActor?.Invoke()?.Trim() ?? "";
            if (actor.Length == 0)
            {
                SetSupplementalStatus("Technician identity is required.");
                return;
            }
            _supplementalMutating = true;
            UpdateSupplementalControls();
            RefreshEquipmentCards();
            try
            {
                await _supplementalApi!.RemoveSupplementalSiteEquipmentAsync(site, device.Id,
                    new RemoveSupplementalSiteEquipmentRequest { ExpectedVersion = device.Version, UpdatedBy = actor });
                _confirmedRemovedDevices.Add(device.Id);
                if (string.Equals(site, _supplementalSite, StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var row in ReplacementEntriesPanel.Children.OfType<Border>().Where(x =>
                        x.Tag is ReplacementEntryRowTag t && t.SupplementalDeviceId == device.Id && (!t.BadFromStock || t.StockFromSwap)).ToList())
                        ReplacementEntriesPanel.Children.Remove(row);
                    _activeReplacementEntryKeys.Remove(SupplementalReplacementKey(device.Id));
                    _supplementalDevices.RemoveAll(x => x.Id == device.Id);
                    SetSupplementalStatus("");
                }
            }
            catch (Exception ex)
            {
                if (generation == _supplementalGeneration)
                    SetSupplementalStatus("Removal not confirmed. Reopen Equipment to refresh. " + ex.Message);
            }
            finally
            {
                _supplementalMutating = false;
                UpdateSupplementalControls();
                RefreshEquipmentCards();
                if (generation != _supplementalGeneration &&
                    string.Equals(SelectedWorkspaceTabKey, "Equipment", StringComparison.OrdinalIgnoreCase))
                    await RefreshSupplementalEquipmentAsync();
            }
        }

        private static string SupplementalReplacementKey(long id) => "Supplemental:" + id;
    }
}
