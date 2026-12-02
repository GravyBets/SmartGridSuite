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
        private bool _supplementalLoaded;
        private bool _supplementalLoading;
        private bool _supplementalMutating;
        private List<SupplementalSiteEquipmentDto> _supplementalDevices = new();
        private readonly Dictionary<string, AddSupplementalSiteEquipmentRequest> _pendingDeviceAdds =
            new(StringComparer.OrdinalIgnoreCase);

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
            _supplementalLoaded = false;
            _supplementalLoading = false;
            if (NewSerializedDeviceEditor == null)
                return;

            NewSerializedDeviceEditor.Visibility = Visibility.Collapsed;
            NewSerializedDeviceType.ItemsSource = null;
            NewSerializedDeviceSerial.Clear();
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
            NewSerializedDeviceEditor.IsEnabled = !_supplementalMutating;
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
                _supplementalLoaded = true;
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
            if (!CanModifySupplemental || _supplementalMutating || _supplementalLoading)
                return;

            var generation = _supplementalGeneration;
            var site = _supplementalSite;
            if (!_supplementalLoaded)
                await RefreshSupplementalEquipmentAsync();
            if (generation != _supplementalGeneration || !_supplementalLoaded)
                return;
            if (NewSerializedDeviceEditor.Visibility == Visibility.Visible)
            {
                NewSerializedDeviceEditor.BringIntoView();
                return;
            }

            _supplementalLoading = true;
            UpdateSupplementalControls();
            RefreshEquipmentCards();
            try
            {
                var types = await _supplementalApi!.GetSupplementalEquipmentTypesAsync();
                if (generation != _supplementalGeneration)
                    return;
                if (_pendingDeviceAdds.TryGetValue(site, out var pending))
                {
                    // A prior response may have been lost; retry the original payload.
                    if (!types.Any(t => t.Id == pending.DeviceTypeId))
                        types.Add(new SupplementalEquipmentTypeDto { Id = pending.DeviceTypeId,
                            DisplayName = "Previous device type (retry)" });
                    NewSerializedDeviceType.ItemsSource = types;
                    NewSerializedDeviceType.SelectedItem = types.First(t => t.Id == pending.DeviceTypeId);
                    NewSerializedDeviceSerial.Text = pending.SerialNumber;
                    NewSerializedDeviceType.IsEnabled = false;
                    NewSerializedDeviceSerial.IsReadOnly = true;
                    SetSupplementalStatus("Previous save not confirmed. Retry the same device to avoid duplicates.");
                }
                else
                {
                    NewSerializedDeviceType.ItemsSource = types;
                    NewSerializedDeviceType.SelectedIndex = -1;
                    NewSerializedDeviceSerial.Clear();
                    NewSerializedDeviceType.IsEnabled = true;
                    NewSerializedDeviceSerial.IsReadOnly = false;
                    SetSupplementalStatus(types.Count == 0
                        ? "No active device types. Configure them in Administration." : "");
                }
                NewSerializedDeviceEditor.Visibility = Visibility.Visible;
                NewSerializedDeviceEditor.BringIntoView();
                NewSerializedDeviceType.Focus();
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

        private void CancelSerializedDevice_Click(object sender, RoutedEventArgs e)
        {
            if (_supplementalMutating)
                return;
            NewSerializedDeviceEditor.Visibility = Visibility.Collapsed;
            // Keep an uncertain request for a later retry in this dashboard instance.
            if (!_pendingDeviceAdds.ContainsKey(_supplementalSite))
                SetSupplementalStatus("");
        }

        private async void SaveSerializedDevice_Click(object sender, RoutedEventArgs e)
        {
            if (!CanModifySupplemental || _supplementalMutating || _supplementalLoading)
                return;

            var site = _supplementalSite;
            var generation = _supplementalGeneration;
            if (!_pendingDeviceAdds.TryGetValue(site, out var request))
            {
                if (NewSerializedDeviceType.SelectedItem is not SupplementalEquipmentTypeDto type)
                {
                    SetSupplementalStatus("Select a device type.");
                    NewSerializedDeviceType.Focus();
                    return;
                }

                var serial = NewSerializedDeviceSerial.Text.Trim();
                var actor = _supplementalActor?.Invoke()?.Trim() ?? "";
                if (serial.Length == 0 || actor.Length == 0)
                {
                    SetSupplementalStatus("Serial number and technician identity are required.");
                    NewSerializedDeviceSerial.Focus();
                    return;
                }
                request = new AddSupplementalSiteEquipmentRequest
                {
                    ClientRequestId = Guid.NewGuid(), DeviceTypeId = type.Id,
                    SerialNumber = serial, UpdatedBy = actor
                };
                _pendingDeviceAdds[site] = request;
            }

            _supplementalMutating = true;
            UpdateSupplementalControls();
            RefreshEquipmentCards();
            try
            {
                var saved = await _supplementalApi!.AddSupplementalSiteEquipmentAsync(site, request);
                if (saved == null)
                    throw new InvalidOperationException("The server returned no saved device.");
                _pendingDeviceAdds.Remove(site);
                if (generation == _supplementalGeneration)
                {
                    NewSerializedDeviceEditor.Visibility = Visibility.Collapsed;
                    _supplementalDevices.RemoveAll(x => x.Id == saved.Id);
                    _supplementalDevices.Add(saved);
                    _supplementalLoaded = true;
                    SetSupplementalStatus("");
                    RefreshEquipmentCards();
                }
            }
            catch (ApiClient.ApiException ex) when (ex.StatusCode == 400 || ex.StatusCode == 409)
            {
                // Server explicitly rejected the request. Refresh before allowing new work.
                _pendingDeviceAdds.Remove(site);
                if (generation == _supplementalGeneration)
                {
                    NewSerializedDeviceEditor.Visibility = Visibility.Collapsed;
                    SetSupplementalStatus(ex.Body ?? ex.Message);
                }
            }
            catch (Exception ex)
            {
                if (generation == _supplementalGeneration)
                {
                    NewSerializedDeviceType.IsEnabled = false;
                    NewSerializedDeviceSerial.IsReadOnly = true;
                    SetSupplementalStatus("Save not confirmed. Retry the same device. " + ex.Message);
                }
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

        private async void RemoveSupplementalDevice_Click(object sender, RoutedEventArgs e)
        {
            if (!CanModifySupplemental || _supplementalMutating || _supplementalLoading ||
                sender is not Button button || button.Tag is not SupplementalSiteEquipmentDto device)
                return;
            var site = _supplementalSite;
            var generation = _supplementalGeneration;
            if (_activeReplacementEntryKeys.Contains(SupplementalReplacementKey(device.Id)))
            {
                SetSupplementalStatus("Remove the pending replacement entry before deleting this device.");
                return;
            }

            if (MessageBox.Show($"Remove {device.DeviceName} ({device.SerialNumber}) from this site?\n\nHistory will be retained.",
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
                if (generation == _supplementalGeneration)
                {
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
