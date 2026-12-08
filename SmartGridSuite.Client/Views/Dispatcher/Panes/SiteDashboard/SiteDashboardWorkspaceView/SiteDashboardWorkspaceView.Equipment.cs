using SmartGridSuite.Contracts.SiteDashboard;
using SmartGridSuite.Contracts.Settings;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SmartGridSuite.Client.Views.Dispatcher.Panes.SiteDashboard
{
    public partial class SiteDashboardWorkspaceView
    {
        private int _serializedDeviceSectionCount;
        private readonly HashSet<string> _activeReplacementEntryKeys = new(StringComparer.OrdinalIgnoreCase);
        private const int MaxReplacementEntries = 15;
        private bool _showSensitiveEquipmentValues;
        private static readonly string[] FallbackCommunicationDeviceTypes =
        {
            "Radio",
            "PMR",
            "LTE Modem",
            "Cell Modem",
            "AP",
            "Router",
            "Other"
        };

        private List<CommunicationDeviceTypeDto> _communicationDeviceTypes = new();
        private string _equipmentText = string.Empty;

        private sealed class SerializedDeviceInfo
        {
            public string Label { get; set; } = string.Empty;
            public string OldSerial { get; set; } = string.Empty;
            public string ReplacementKey { get; set; } = string.Empty;
            public long? SupplementalDeviceId { get; set; }
            public int SupplementalDeviceVersion { get; set; }
            public bool UsesCommunicationDeviceTypePicker { get; set; }
        }

        private sealed class ReplacementEntryRowTag
        {
            public Guid? InstallationRequestId { get; set; }
            public bool StandaloneUnconfirmed { get; set; }
            public ComboBox? InstallationTypePicker { get; set; }
            public TextBox? InstallationSerialBox { get; set; }
            public TextBox? InstallationFoundSerialBox { get; set; }
            public bool BadFromStock { get; set; }
            public bool StockFromSwap { get; set; }
            public string? ParentReplacementKey { get; set; }
            public long? SupplementalDeviceId { get; set; }
            public int SupplementalDeviceVersion { get; set; }
            public string Label { get; set; } = string.Empty;
            public bool UsesCommunicationDeviceTypePicker { get; set; }
            public string? ReplacementKey { get; set; }
        }

        private sealed class EquipmentReplacementWriteUpEntry
        {
            public bool IsInstallation { get; set; }
            public bool BadFromStock { get; set; }
            public string SlotLabel { get; set; } = string.Empty;
            public string Item { get; set; } = string.Empty;
            public string OldSerial { get; set; } = string.Empty;
            public string NewSerial { get; set; } = string.Empty;
            public bool UsesCommunicationDeviceTypePicker { get; set; }
        }

        public void ClearSubmittedEquipmentReplacements()
        {
            ReplacementEntriesPanel.Children.Clear();
            _activeReplacementEntryKeys.Clear();
            RefreshEquipmentCards();
        }

        public void RefreshEquipmentDisplay()
        {
            RefreshEquipmentCards();
        }

        private void RefreshEquipmentCards()
        {
            if (SerializedDevicesPanel is null || AccessSecuritySectionPanel is null)
                return;

            SerializedDevicesPanel.Children.Clear();
            AccessSecuritySectionPanel.Children.Clear();
            _serializedDeviceSectionCount = 0;

            var isIgsd = string.Equals(
                EquipmentDashboardKind,
                SmartGridSuite.Contracts.SiteDashboard.SiteDashboardKinds.Igsd,
                StringComparison.OrdinalIgnoreCase);

            var isAmsMr = string.Equals(
                EquipmentDashboardKind,
                SmartGridSuite.Contracts.SiteDashboard.SiteDashboardKinds.AmsMr,
                StringComparison.OrdinalIgnoreCase);

            var isDacs = string.Equals(
                EquipmentDashboardKind,
                SmartGridSuite.Contracts.SiteDashboard.SiteDashboardKinds.Dacs,
                StringComparison.OrdinalIgnoreCase);

            var isTower = string.Equals(
                EquipmentDashboardKind,
                SmartGridSuite.Contracts.SiteDashboard.SiteDashboardKinds.Tower,
                StringComparison.OrdinalIgnoreCase);

            var isRx = IsRangeExtenderDashboard;

            if (AccessSecurityCard is not null)
                AccessSecurityCard.Visibility =
                    (isRx || isDacs || isTower)
                        ? Visibility.Collapsed
                        : Visibility.Visible;

            if (isRx)
            {
                AddSerializedDeviceSection(
                    title: "Range Extender",
                    model: null,
                    serial: GetEquipmentValue("Range Extender SN", "Meter Number"),
                    swapLabel: "Range Extender");

                AppendSupplementalDeviceSections();
                return;
            }

            if (isTower)
            {
                AddSerializedDeviceSection(
                    title: "Base Station",
                    model: null,
                    serial: null,
                    swapLabel: "Base Station");

                AddSerializedDeviceSection(
                    title: "Duplexer",
                    model: null,
                    serial: null,
                    swapLabel: "Duplexer");

                AppendSupplementalDeviceSections();
                return;
            }

            if (isDacs)
            {
                AddSerializedDeviceSection(
                    title: "Primary Communications",
                    model: null,
                    serial: GetEquipmentValue("Primary SN", "Primary Communications SN", "Radio SN"),
                    swapLabel: "Primary Communications",
                    usesCommunicationDeviceTypePicker: true);

                AddSerializedDeviceSection(
                    title: "Antenna",
                    model: null,
                    serial: GetEquipmentValue("Antenna SN"),
                    swapLabel: "Antenna");

                AppendSupplementalDeviceSections();
                return;
            }

            AddSerializedDeviceSection(
                title: "Enclosure",
                model: GetEquipmentValue("Enclosure Model"),
                serial: GetEquipmentValue("Enclosure SN"),
                swapLabel: "Enclosure",
                showModelBesideSerial: true);

            AddSerializedDeviceSection(
                title: "Primary Communications",
                model: null,
                serial: GetEquipmentValue("Primary SN"),
                swapLabel: "Primary Communications",
                usesCommunicationDeviceTypePicker: true);

            AddSerializedDeviceSection(
                title: "Secondary Communications",
                model: null,
                serial: GetEquipmentValue("Secondary SN"),
                swapLabel: "Secondary Communications",
                usesCommunicationDeviceTypePicker: true);

            AddSerializedDeviceSection(
                title: "Antenna",
                model: null,
                serial: GetEquipmentValue("Antenna SN"),
                swapLabel: "Antenna");

            if (isIgsd)
            {
                AddSerializedDeviceSection(
                    title: "Cyberlock",
                    model: null,
                    serial: GetEquipmentValue("Cyberlock SN"),
                    swapLabel: "Cyberlock");
            }

            AppendSupplementalDeviceSections();

            var hasSensitiveRows = false;

            if (isIgsd)
            {
                hasSensitiveRows |= AddSensitiveEquipmentRow(
                    "Tunnel PSK",
                    GetEquipmentValue("Tunnel PSK"));
            }

            if (isAmsMr)
            {
                hasSensitiveRows |= AddSensitiveEquipmentRow(
                    "AT&T SIM",
                    GetEquipmentValue("AT&T SIM #"),
                    isSensitive: false);

                hasSensitiveRows |= AddSensitiveEquipmentRow(
                    "Verizon SIM",
                    GetEquipmentValue("Verizon SIM #"),
                    isSensitive: false);

                hasSensitiveRows |= AddSensitiveEquipmentRow(
                    "Secondary WiFi SSID",
                    GetEquipmentValue("Secondary WiFi SSID", "Secondary SSID"));

                hasSensitiveRows |= AddSensitiveEquipmentRow(
                    "Secondary WiFi Password",
                    GetEquipmentValue("Secondary WiFi Password", "Secondary Password"));
            }

            if (!hasSensitiveRows)
            {
                AccessSecuritySectionPanel.Children.Add(new TextBlock
                {
                    Text = "No data",
                    FontStyle = FontStyles.Italic,
                    Foreground = TryFindResource("TextSecondary") as Brush
                });
            }
        }

        private void AddSerializedDeviceSection(
            string title,
            string? model,
            string? serial,
            string swapLabel,
            bool showModelBesideSerial = false,
            bool usesCommunicationDeviceTypePicker = false,
            SupplementalSiteEquipmentDto? supplementalDevice = null)
        {
            if (_serializedDeviceSectionCount > 0)
                SerializedDevicesPanel.Children.Add(CreateSerializedDeviceSeparator());

            var oldSerial = string.IsNullOrWhiteSpace(serial)
                ? string.Empty
                : serial.Trim();

            var replacementKey = supplementalDevice == null
                ? BuildReplacementEntryKey(swapLabel, oldSerial)
                : SupplementalReplacementKey(supplementalDevice.Id);
            var replacementAlreadyAdded = _activeReplacementEntryKeys.Contains(replacementKey);

            var section = new StackPanel();

            var headerGrid = new Grid
            {
                Margin = new Thickness(0, 0, 0, 6)
            };

            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleBlock = new TextBlock
            {
                Text = title,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = TryFindResource("TextPrimary") as Brush,
                VerticalAlignment = VerticalAlignment.Center
            };

            Grid.SetColumn(titleBlock, 0);

            var swapButton = new Button
            {
                Content = CreateSwapButtonContent(),
                Style = (Style)FindResource("SecondaryButtonStyle"),
                Height = 26,
                MinWidth = 82,
                Padding = new Thickness(10, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsEnabled = !replacementAlreadyAdded &&
                    (supplementalDevice == null || (CanModifySupplemental && !_supplementalMutating && !_supplementalLoading)),
                ToolTip = replacementAlreadyAdded
                    ? "A replacement entry already exists for this device."
                    : "Create replacement entry",
                Tag = new SerializedDeviceInfo
                {
                    Label = swapLabel,
                    OldSerial = oldSerial,
                    ReplacementKey = replacementKey,
                    SupplementalDeviceId = supplementalDevice?.Id,
                    SupplementalDeviceVersion = supplementalDevice?.Version ?? 0,
                    UsesCommunicationDeviceTypePicker = usesCommunicationDeviceTypePicker
                }
            };

            swapButton.Click += SwapSerializedDeviceButton_Click;
            Grid.SetColumn(swapButton, 1);

            headerGrid.Children.Add(titleBlock);
            headerGrid.Children.Add(swapButton);

            section.Children.Add(headerGrid);

            if (showModelBesideSerial)
            {
                section.Children.Add(CreateSideBySideEquipmentValues(
                    "Model",
                    string.IsNullOrWhiteSpace(model) ? "No data" : model.Trim(),
                    "Serial Number",
                    string.IsNullOrWhiteSpace(oldSerial) ? "No data" : oldSerial));
            }
            else
            {
                var serialValue = CreateStackedEquipmentValue(
                    "Serial Number",
                    string.IsNullOrWhiteSpace(oldSerial)
                        ? "Not returned by database"
                        : oldSerial);
                if (supplementalDevice != null)
                {
                    var serialGrid = new Grid();
                    serialGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    serialGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    serialGrid.Children.Add(serialValue);

                    var footerActions = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        HorizontalAlignment = HorizontalAlignment.Right
                    };

                    // Retain the original installation date, not the last swap date.
                    if (supplementalDevice.CreatedAtUtc is DateTime createdAt)
                    {
                        var localSavedAt = DateTime.SpecifyKind(createdAt, DateTimeKind.Utc).ToLocalTime();
                        var savedDate = new TextBlock
                        {
                            Text = localSavedAt.ToString("MM/dd/yyyy"),
                            FontSize = 10,
                            Margin = new Thickness(6, 0, 4, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            ToolTip = $"Device first saved: {localSavedAt:g}"
                        };
                        savedDate.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
                        footerActions.Children.Add(savedDate);
                    }

                    if (!IsLinemanAccessMode)
                    {
                        var removeButton = CreateEquipmentTrashButton("Remove technician-added device; retain history");
                        removeButton.Tag = supplementalDevice;
                        void UpdateRemoveButtonState()
                        {
                            var swapPending = _activeReplacementEntryKeys.Contains(replacementKey);
                            removeButton.IsEnabled = !swapPending && CanModifySupplemental &&
                                !_supplementalMutating && !_supplementalLoading;
                            removeButton.Opacity = removeButton.IsEnabled ? 1.0 : 0.4;
                            removeButton.Cursor = removeButton.IsEnabled ? Cursors.Hand : Cursors.Arrow;
                            removeButton.ToolTip = swapPending
                                ? "Remove the pending Swap entry before deleting this device."
                                : "Remove technician-added device; retain history";
                        }

                        ToolTipService.SetShowOnDisabled(removeButton, true);
                        UpdateRemoveButtonState();
                        // The existing Swap handler runs first and records the active key.
                        // Update only this device's trash button without rebuilding the list.
                        swapButton.Click += (_, _) => UpdateRemoveButtonState();
                        removeButton.VerticalAlignment = VerticalAlignment.Center;
                        removeButton.Click += RemoveSupplementalDevice_Click;
                        footerActions.Children.Add(removeButton);
                    }

                    Grid.SetColumn(footerActions, 1);
                    serialGrid.Children.Add(footerActions);
                    section.Children.Add(serialGrid);
                }
                else
                    section.Children.Add(serialValue);
            }

            SerializedDevicesPanel.Children.Add(section);
            _serializedDeviceSectionCount++;
        }

        private FrameworkElement CreateSerializedDeviceSeparator()
        {
            return new Border
            {
                Height = 1,
                Margin = new Thickness(0, 10, 0, 10),
                Background = TryFindResource("SurfaceBorder") as Brush
            };
        }

        private FrameworkElement CreateSideBySideEquipmentValues(string leftLabel, string leftValue, string rightLabel, string rightValue)
        {
            var grid = new Grid
            {
                Margin = new Thickness(0, 0, 0, 2)
            };

            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var left = CreateValueStack(leftLabel, leftValue);
            Grid.SetColumn(left, 0);

            var right = CreateValueStack(rightLabel, rightValue);
            Grid.SetColumn(right, 2);

            grid.Children.Add(left);
            grid.Children.Add(right);

            return grid;
        }

        private FrameworkElement CreateStackedEquipmentValue(string label, string value)
        {
            return CreateValueStack(label, value, new Thickness(0, 0, 0, 2));
        }

        private bool AddSensitiveEquipmentRow(string label, string? rawValue, bool isSensitive = true)
        {
            if (string.IsNullOrWhiteSpace(rawValue))
                return false;

            var cleanValue = rawValue.Trim();

            var displayValue = !isSensitive || _showSensitiveEquipmentValues
                ? cleanValue
                : MaskSensitiveValue(cleanValue);

            var border = new Border
            {
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(0, 0, 0, 8),
                BorderBrush = TryFindResource("SurfaceBorder") as Brush,
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            var stack = new StackPanel();

            stack.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = TryFindResource("TextSecondary") as Brush
            });

            var valuePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 3, 0, 0)
            };

            valuePanel.Children.Add(new TextBlock
            {
                Text = displayValue,
                FontSize = 13,
                FontWeight = FontWeights.Normal,
                Foreground = TryFindResource("TextPrimary") as Brush,
                VerticalAlignment = VerticalAlignment.Center
            });

            var copyIcon = CreateTinyInlineCopyIcon($"Copy {label}");
            var copyVisualVersion = 0;

            copyIcon.MouseLeftButtonUp += async (_, _) =>
            {
                var copied = await TryCopyToClipboardAsync(cleanValue);

                if (!copied)
                {
                    copyIcon.ToolTip = "Could not copy. Try again.";
                    return;
                }

                var thisVersion = ++copyVisualVersion;

                copyIcon.Text = CheckGlyph;
                copyIcon.ToolTip = "Copied!";

                await Task.Delay(TimeSpan.FromSeconds(3));

                if (copyVisualVersion == thisVersion)
                {
                    copyIcon.Text = CopyGlyph;
                    copyIcon.ToolTip = $"Copy {label}";
                }
            };

            valuePanel.Children.Add(copyIcon);
            stack.Children.Add(valuePanel);

            border.Child = stack;
            AccessSecuritySectionPanel.Children.Add(border);

            return true;
        }

        private void AddReplacementEntryRow(string? label = null, string? oldSerial = null, bool allowCustomLabel = true, bool usesCommunicationDeviceTypePicker = false,
            string? replacementKey = null, bool badFromStock = false,
            bool stockFromSwap = false, string? initialNewSerial = null,
            long? supplementalDeviceId = null, int supplementalDeviceVersion = 0,
            string? parentReplacementKey = null)
        {
            if (ReplacementEntriesPanel is null)
                return;

            if (!CanAddReplacementEntry())
                return;

            var cleanLabel = (label ?? string.Empty).Trim();
            var cleanOldSerial = (oldSerial ?? string.Empty).Trim();

            var outerBorder = new Border
            {
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(10),
                CornerRadius = new CornerRadius(8),
                BorderBrush = TryFindResource("SurfaceBorder") as Brush,
                BorderThickness = new Thickness(1),
                Background = TryFindResource("SurfaceBg") as Brush
            };

            outerBorder.Tag = new ReplacementEntryRowTag
            {
                Label = cleanLabel,
                StockFromSwap = stockFromSwap,
                ParentReplacementKey = parentReplacementKey,
                SupplementalDeviceId = supplementalDeviceId,
                SupplementalDeviceVersion = supplementalDeviceVersion,
                UsesCommunicationDeviceTypePicker = usesCommunicationDeviceTypePicker,
                ReplacementKey = replacementKey
            };

            var root = new Grid();

            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Header
            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var headerText = usesCommunicationDeviceTypePicker && !string.IsNullOrWhiteSpace(cleanLabel)
                ? $"{cleanLabel} Replacement"
                : "Replacement Entry";

            var titleBlock = new TextBlock
            {
                Text = headerText,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = TryFindResource("TextPrimary") as Brush,
                VerticalAlignment = VerticalAlignment.Center
            };

            Grid.SetColumn(titleBlock, 0);

            var removeButton = CreateEquipmentTrashButton("Remove entry");

            removeButton.Click += (_, _) =>
            {
                // Cancel the entire pending swap, including its defective-stock rows.
                // Removing just a stock row leaves the parent swap and siblings intact.
                if (!string.IsNullOrWhiteSpace(replacementKey))
                {
                    foreach (var stockRow in ReplacementEntriesPanel.Children.OfType<Border>()
                        .Where(row => row.Tag is ReplacementEntryRowTag tag && tag.StockFromSwap &&
                            string.Equals(tag.ParentReplacementKey, replacementKey, StringComparison.OrdinalIgnoreCase))
                        .ToList())
                    {
                        ReplacementEntriesPanel.Children.Remove(stockRow);
                    }
                }

                ReplacementEntriesPanel.Children.Remove(outerBorder);

                if (!string.IsNullOrWhiteSpace(replacementKey))
                {
                    _activeReplacementEntryKeys.Remove(replacementKey);
                    RefreshEquipmentCards();
                }
            };

            Grid.SetColumn(removeButton, 1);

            headerGrid.Children.Add(titleBlock);
            headerGrid.Children.Add(removeButton);

            Grid.SetRow(headerGrid, 0);
            root.Children.Add(headerGrid);

            // Fields
            var fieldsGrid = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            /*
             * Swap rows:
             * Device Type, Old Serial, and New Serial share the width evenly.
             *
             * Blank/manual rows:
             * Item is slightly narrower, giving Old/New Serial more room.
             *
             * Every column remains proportional, so all three controls shrink
             * together on laptop screens instead of being cut off.
             */
            var firstFieldWeight =
                usesCommunicationDeviceTypePicker
                    ? 1.0
                    : 0.75;

            var serialFieldWeight =
                usesCommunicationDeviceTypePicker
                    ? 1.0
                    : 1.125;

            fieldsGrid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(
                        firstFieldWeight,
                        GridUnitType.Star)
                });

            fieldsGrid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(4)
                });

            fieldsGrid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(
                        serialFieldWeight,
                        GridUnitType.Star)
                });

            fieldsGrid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(4)
                });

            fieldsGrid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(
                        serialFieldWeight,
                        GridUnitType.Star)
                });

            /*
             * Keep user-facing wording separate from the stable internal field
             * keys used by write-up generation and tab/session persistence.
             */
            var firstField = usesCommunicationDeviceTypePicker
                ? CreateCommunicationDeviceTypePicker("Equipment Type")
                : CreateReplacementField(
                    "Equipment Type",
                    cleanLabel,
                    isReadOnly: !allowCustomLabel || supplementalDeviceId.HasValue,
                    fieldKey: "ReplacementItem",
                    watermark: "Equipment Type");

            Grid.SetColumn(firstField, 0);

            var oldSerialField = CreateReplacementField(
                "Found Serial #",
                cleanOldSerial,
                isReadOnly: supplementalDeviceId.HasValue,
                fieldKey: "ReplacementOldSerial",
                watermark: "Found Serial #",
                labelToolTip: "Leave blank if not applicable.");

            Grid.SetColumn(oldSerialField, 2);

            var newSerialField = CreateReplacementField(
                "Left Serial #",
                initialNewSerial ?? string.Empty,
                isReadOnly: false,
                fieldKey: "ReplacementNewSerial",
                watermark: "Left Serial #",
                labelToolTip: "Leave blank if not applicable.");

            Grid.SetColumn(newSerialField, 4);

            fieldsGrid.Children.Add(firstField);
            fieldsGrid.Children.Add(oldSerialField);
            fieldsGrid.Children.Add(newSerialField);

            Grid.SetRow(fieldsGrid, 2);
            root.Children.Add(fieldsGrid);

            // Swap cards retain their replacement key when restored from a tab.
            // Do not infer this from allowCustomLabel alone: restoration allows editing.
            var canMarkBadFromStock = !stockFromSwap && allowCustomLabel &&
                !usesCommunicationDeviceTypePicker && string.IsNullOrWhiteSpace(replacementKey);
            var badFromStockCheckBox = new CheckBox
            {
                Content = "Bad From Stock",
                IsChecked = canMarkBadFromStock && badFromStock,
                Visibility = canMarkBadFromStock ? Visibility.Visible : Visibility.Collapsed,
                Margin = new Thickness(0, 10, 0, 0),
                Foreground = TryFindResource("TextPrimary") as Brush,
                ToolTip = "Record a defective stock unit using the serial number shown on this card."
            };
            var normalFoundGapWidth =
                fieldsGrid.ColumnDefinitions[1].Width;

            var normalFoundWidth =
                fieldsGrid.ColumnDefinitions[2].Width;

            void ApplyBadFromStockState()
            {
                var isBad =
                    stockFromSwap || (canMarkBadFromStock &&
                    badFromStockCheckBox.IsChecked == true);

                ((ReplacementEntryRowTag)outerBorder.Tag).BadFromStock =
                    isBad;

                // Stock serials are recorded separately, never as the installed serial.
                // Keep the internal NewSerial field key for existing write-up persistence.
                titleBlock.Text = isBad ? "Bad From Stock" : headerText;
                if (newSerialField is StackPanel serialPanel)
                {
                    if (serialPanel.Children[0] is TextBlock serialLabel)
                        serialLabel.Text = isBad ? "Bad From Stock Serial #" : "Left Serial #";
                    if (serialPanel.Children[1] is TextBox serialBox)
                        serialBox.Tag = isBad ? "Bad From Stock Serial #" : "Left Serial #";
                }
                oldSerialField.Visibility =
                    isBad
                        ? Visibility.Collapsed
                        : Visibility.Visible;

                fieldsGrid.ColumnDefinitions[1].Width =
                    isBad
                        ? new GridLength(0)
                        : normalFoundGapWidth;

                fieldsGrid.ColumnDefinitions[2].Width =
                    isBad
                        ? new GridLength(0)
                        : normalFoundWidth;

                newSerialField.Visibility =
                    Visibility.Visible;
            }
            badFromStockCheckBox.Checked += (_, _) => ApplyBadFromStockState();
            badFromStockCheckBox.Unchecked += (_, _) => ApplyBadFromStockState();
            ApplyBadFromStockState();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(badFromStockCheckBox, 3);
            root.Children.Add(badFromStockCheckBox);

            if (!stockFromSwap && !badFromStock && !string.IsNullOrWhiteSpace(replacementKey))
            {
                var stockButton = new Button
                {
                    Content = "Bad From Stock",
                    Height = 30,
                    Padding = new Thickness(12, 0, 12, 0),
                    Margin = new Thickness(0, 10, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Style = (Style)FindResource("SecondaryButtonStyle")
                };

                stockButton.Click += (_, _) =>
                {
                    if (!CanAddReplacementEntry())
                        return;

                    var rowTag = (ReplacementEntryRowTag)outerBorder.Tag;
                    // Preserve the selected communication type rather than recording the slot name.
                    var entry = GetEquipmentReplacementEntry(outerBorder, rowTag);
                    if (string.IsNullOrWhiteSpace(entry.Item))
                    {
                        MessageBox.Show("Select the equipment type before recording Bad From Stock.",
                            "Equipment Type Required", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    if (newSerialField is not StackPanel serialPanel ||
                        serialPanel.Children[1] is not TextBox serialBox)
                        return;

                    var originalIndex = ReplacementEntriesPanel.Children.IndexOf(outerBorder);
                    if (originalIndex < 0) return;
                    var originalCount = ReplacementEntriesPanel.Children.Count;
                    AddReplacementEntryRow(label: entry.Item, allowCustomLabel: false,
                        badFromStock: true, stockFromSwap: true, initialNewSerial: serialBox.Text,
                        supplementalDeviceId: rowTag.SupplementalDeviceId,
                        supplementalDeviceVersion: rowTag.SupplementalDeviceVersion,
                        parentReplacementKey: replacementKey);
                    if (ReplacementEntriesPanel.Children.Count != originalCount + 1)
                        return;

                    // Keep the original swap first and its stock entries together,
                    // in the order they were recorded. Only clear Left after creation.
                    var stockRow = ReplacementEntriesPanel.Children[originalCount];
                    ReplacementEntriesPanel.Children.RemoveAt(originalCount);
                    var insertIndex = originalIndex + 1;
                    while (insertIndex < ReplacementEntriesPanel.Children.Count &&
                        ReplacementEntriesPanel.Children[insertIndex] is Border sibling &&
                        sibling.Tag is ReplacementEntryRowTag siblingTag && siblingTag.StockFromSwap &&
                        string.Equals(siblingTag.ParentReplacementKey, replacementKey, StringComparison.OrdinalIgnoreCase))
                    {
                        insertIndex++;
                    }
                    ReplacementEntriesPanel.Children.Insert(insertIndex, stockRow);
                    serialBox.Clear();
                };

                Grid.SetRow(stockButton, 3);
                root.Children.Add(stockButton);
            }

            outerBorder.Child = root;
            ReplacementEntriesPanel.Children.Add(outerBorder);
        }

        private FrameworkElement CreateReplacementField(
            string label,
            string value,
            bool isReadOnly,
            string? fieldKey = null,
            string? watermark = null,
            string? labelToolTip = null)
        {
            var stack = new StackPanel
            {
                MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            stack.Children.Add(
                new TextBlock
                {
                    Text = label,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground =
                        TryFindResource("TextSecondary") as Brush,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 4),
                    ToolTip = string.IsNullOrWhiteSpace(labelToolTip)
                        ? null
                        : labelToolTip
                });

            var textBox = new TextBox
            {
                Text = value,

                /*
                 * ModernWatermarkTextBox uses Tag for the text shown inside an
                 * empty box. Uid carries the stable internal field key so changing
                 * user-facing wording cannot break write-up extraction/persistence.
                 */
                Tag = string.IsNullOrWhiteSpace(watermark)
                    ? label
                    : watermark,

                Uid = fieldKey ?? string.Empty,
                IsReadOnly = isReadOnly,
                Style = (Style)FindResource("ModernWatermarkTextBox"),
                Height = 30,
                Width = double.NaN,
                MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(10, 0, 10, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };

            if (string.Equals(
                    fieldKey,
                    "ReplacementItem",
                    StringComparison.Ordinal))
            {
                textBox.TextChanged += (_, _) =>
                {
                    ClearRequiredFieldWarning(textBox);
                };
            }

            stack.Children.Add(textBox);

            return stack;
        }

        private FrameworkElement CreateCommunicationDeviceTypePicker(string label)
        {
            var stack = new StackPanel
            {
                MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            stack.Children.Add(
                new TextBlock
                {
                    Text = label,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground =
                        TryFindResource("TextSecondary") as Brush,
                    Margin = new Thickness(0, 0, 0, 4)
                });

            var comboBox = new ComboBox
            {
                Height = 30,

                /*
                 * Force the ComboBox to fill its entire proportional
                 * Grid column instead of retaining the narrow width
                 * supplied by the shared style.
                 */
                Width = double.NaN,
                MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch,

                VerticalContentAlignment =
                    VerticalAlignment.Center,

                IsEditable = false,

                // Tag is user-facing; Uid is the stable internal lookup key.
                Tag = "Equipment Type",
                Uid = "ReplacementDeviceType",

                ToolTip =
                    "Select a device type before submitting this replacement."
            };

            if (TryFindResource("ModernComboBoxStyle") is Style comboStyle)
            {
                comboBox.Style = comboStyle;
            }

            var names = _communicationDeviceTypes
                .Where(
                    x =>
                        x.IsActive &&
                        !string.IsNullOrWhiteSpace(
                            x.DisplayName))
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.DisplayName)
                .Select(x => x.DisplayName.Trim())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (names.Count == 0)
            {
                names =
                    FallbackCommunicationDeviceTypes
                        .ToList();
            }

            foreach (var name in names)
            {
                comboBox.Items.Add(name);
            }

            // Required selection remains blank until the user chooses.
            comboBox.SelectedIndex = -1;

            /*
             * The shared ComboBox template does not have a watermark layer,
             * so add a lightweight non-interactive placeholder over this one
             * picker to match the replacement TextBoxes.
             */
            var pickerGrid = new Grid();

            var watermarkText = new TextBlock
            {
                Text = "Equipment Type",
                Foreground =
                    TryFindResource("WatermarkText") as Brush,
                Margin = new Thickness(12, 0, 44, 0),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                IsHitTestVisible = false,
                Visibility = Visibility.Visible
            };

            comboBox.SelectionChanged += (_, _) =>
            {
                ClearRequiredFieldWarning(comboBox);

                watermarkText.Visibility =
                    comboBox.SelectedItem is null
                        ? Visibility.Visible
                        : Visibility.Collapsed;
            };

            pickerGrid.Children.Add(comboBox);
            pickerGrid.Children.Add(watermarkText);

            stack.Children.Add(pickerGrid);

            return stack;
        }

        private void SwapSerializedDeviceButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not SerializedDeviceInfo info)
                return;

            if (!CanAddReplacementEntry())
                return;

            var replacementKey = string.IsNullOrWhiteSpace(info.ReplacementKey)
                ? BuildReplacementEntryKey(info.Label, info.OldSerial)
                : info.ReplacementKey;

            if (_activeReplacementEntryKeys.Contains(replacementKey))
                return;

            _activeReplacementEntryKeys.Add(replacementKey);

            button.IsEnabled = false;
            button.ToolTip = "A replacement entry already exists for this device.";
            button.Content = CreateAddedReplacementButtonContent();

            AddReplacementEntryRow(
                label: info.Label,
                oldSerial: info.OldSerial,
                allowCustomLabel: false,
                usesCommunicationDeviceTypePicker: info.UsesCommunicationDeviceTypePicker,
                replacementKey: replacementKey,
                supplementalDeviceId: info.SupplementalDeviceId,
                supplementalDeviceVersion: info.SupplementalDeviceVersion);
        }

        private void ToggleSensitiveEquipmentButton_Click(object sender, RoutedEventArgs e)
        {
            _showSensitiveEquipmentValues = !_showSensitiveEquipmentValues;

            if (ToggleSensitiveEquipmentButton is not null)
                ToggleSensitiveEquipmentButton.Content = _showSensitiveEquipmentValues ? "Hide" : "View";

            RefreshEquipmentCards();
        }

        private string? GetEquipmentValue(params string[] labels)
        {
            if (labels is null || labels.Length == 0)
                return null;

            var lines = SplitEquipmentLines(_equipmentText);

            foreach (var line in lines)
            {
                var parsed = ParseEquipmentEntry(line);
                if (!parsed.HasValue)
                    continue;

                foreach (var label in labels)
                {
                    if (string.Equals(parsed.Value.Label, label, StringComparison.OrdinalIgnoreCase))
                        return string.IsNullOrWhiteSpace(parsed.Value.Value) ? null : parsed.Value.Value.Trim();
                }
            }

            return null;
        }

        private static List<string> SplitEquipmentLines(string? text)
        {
            return (text ?? string.Empty)
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();
        }

        private static (string Label, string Value)? ParseEquipmentEntry(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return null;

            var idx = line.IndexOf(':');

            if (idx <= 0 || idx >= line.Length - 1)
                return null;

            var label = line[..idx].Trim();
            var value = line[(idx + 1)..].Trim();

            if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(value))
                return null;

            return (label, value);
        }

        private static string MaskSensitiveValue(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return new string('•', Math.Max(8, value.Length));
        }

        public void SetCommunicationDeviceTypes(IEnumerable<CommunicationDeviceTypeDto>? deviceTypes)
        {
            _communicationDeviceTypes = (deviceTypes ?? Enumerable.Empty<CommunicationDeviceTypeDto>())
                .Where(x => x.IsActive && !string.IsNullOrWhiteSpace(x.DisplayName))
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.DisplayName)
                .ToList();
        }

        private object CreateSwapButtonContent()
        {
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            panel.Children.Add(new TextBlock
            {
                Text = "⇄",
                FontSize = 13,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            });

            panel.Children.Add(new TextBlock
            {
                Text = "Swap",
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });

            return panel;
        }

        private object CreateAddedReplacementButtonContent()
        {
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            panel.Children.Add(new TextBlock
            {
                Text = "\uE73E",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 12,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            });

            panel.Children.Add(new TextBlock
            {
                Text = "Added",
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });

            return panel;
        }

        private Button CreateEquipmentTrashButton(string toolTip)
        {
            var removeButton = new Button
            {
                Content = CreateTrashButtonContent(),
                Height = 30,
                Width = 30,
                MinWidth = 0,
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = toolTip,
                Cursor = Cursors.Hand
            };

            removeButton.MouseEnter += (_, _) =>
            {
                removeButton.Background =
                    TryFindResource("DangerBgHover") as Brush
                    ?? new SolidColorBrush(
                        Color.FromArgb(
                            24,
                            220,
                            80,
                            80));

                if (removeButton.Content is Path icon)
                {
                    icon.Stroke =
                        TryFindResource("DangerText") as Brush
                        ?? new SolidColorBrush(
                            Color.FromRgb(
                                220,
                                80,
                                80));
                }
            };

            removeButton.MouseLeave += (_, _) =>
            {
                removeButton.Background =
                    Brushes.Transparent;

                if (removeButton.Content is Path icon)
                {
                    icon.Stroke =
                        TryFindResource("TextSecondary") as Brush;
                }
            };

            return removeButton;
        }

        private object CreateTrashButtonContent()
        {
            return new Path
            {
                Width = 16,
                Height = 16,

                Data = Geometry.Parse(
                    "M4,6 L20,6 " +
                    "M9,6 L9,4 " +
                    "C9,2.9 9.9,2 11,2 " +
                    "L13,2 " +
                    "C14.1,2 15,2.9 15,4 " +
                    "L15,6 " +
                    "M6,6 L7,21 L17,21 L18,6 " +
                    "M10,10 L10,17 " +
                    "M14,10 L14,17"),

                Fill = Brushes.Transparent,
                Stroke = TryFindResource("TextSecondary") as Brush,
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.Uniform,

                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static string BuildReplacementEntryKey(string? label, string? oldSerial)
        {
            var cleanLabel = (label ?? string.Empty).Trim();
            var cleanOldSerial = (oldSerial ?? string.Empty).Trim();

            return $"{cleanLabel}|{cleanOldSerial}";
        }

        public bool TryValidateEquipmentReplacementEntriesForSubmit()
        {
            if (ReplacementEntriesPanel is null)
                return true;

            if (_supplementalMutating)
            {
                MessageBox.Show("Finish the pending device save or removal before submitting.", "Equipment Update Pending", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }

            var rowNumber = 0;

            foreach (var rowBorder in
                     ReplacementEntriesPanel.Children.OfType<Border>())
            {
                rowNumber++;

                if (rowBorder.Tag is not ReplacementEntryRowTag rowTag)
                    continue;

                if (rowTag.StockFromSwap &&
                    (string.IsNullOrWhiteSpace(rowTag.ParentReplacementKey) ||
                    !ReplacementEntriesPanel.Children.OfType<Border>().Any(row =>
                        row.Tag is ReplacementEntryRowTag parent && !parent.BadFromStock &&
                        string.Equals(parent.ReplacementKey, rowTag.ParentReplacementKey, StringComparison.OrdinalIgnoreCase))))
                {
                    MessageBox.Show("A Bad From Stock entry no longer has its original Swap card. Remove that entry and record it from the correct Swap before submitting.",
                        "Equipment Replacement Required", MessageBoxButton.OK, MessageBoxImage.Information);
                    return false;
                }

                if (rowTag.InstallationRequestId.HasValue)
                {
                    if (rowTag.StandaloneUnconfirmed || _supplementalMutating)
                    {
                        MessageBox.Show("Confirm the standalone device save before submitting this write-up.", "Device Save Pending", MessageBoxButton.OK, MessageBoxImage.Information);
                        return false;
                    }
                    var found = rowTag.InstallationFoundSerialBox?.Text?.Trim() ?? "";
                    var left = rowTag.InstallationSerialBox?.Text?.Trim() ?? "";
                    if (rowTag.InstallationTypePicker?.SelectedItem is not SupplementalEquipmentTypeDto type || !type.IsActive ||
                        (found.Length == 0 && left.Length == 0) || found.Length > 255 || left.Length > 255)
                    {
                        MessageBox.Show("Select an active device type and enter at least one Found or Left serial number before submitting the write-up.",
                            "New Serialized Device Required", MessageBoxButton.OK, MessageBoxImage.Information);
                        return false;
                    }
                    continue;
                }

                if (rowTag.SupplementalDeviceId.HasValue && !rowTag.BadFromStock)
                {
                    var replacement = GetEquipmentReplacementEntry(rowBorder, rowTag);
                    if (string.IsNullOrWhiteSpace(replacement.NewSerial) ||
                        replacement.NewSerial.Trim().Length > 255 ||
                        string.Equals(replacement.NewSerial.Trim(), replacement.OldSerial.Trim(), StringComparison.Ordinal))
                    {
                        MessageBox.Show($"Enter a different installed serial number for {rowTag.Label}.",
                            "Serialized Device Replacement Required", MessageBoxButton.OK, MessageBoxImage.Information);
                        return false;
                    }
                }

                if (rowTag.UsesCommunicationDeviceTypePicker)
                {
                    var comboBox =
                        FindVisualChildByFieldKey<ComboBox>(
                            rowBorder,
                            "ReplacementDeviceType");

                    if (comboBox is null)
                        continue;

                    var selectedDeviceType =
                        GetComboBoxSelectedText(comboBox);

                    if (!string.IsNullOrWhiteSpace(selectedDeviceType))
                    {
                        ClearRequiredFieldWarning(comboBox);
                        continue;
                    }

                    MarkRequiredFieldWarning(comboBox);

                    var rowLabel =
                        string.IsNullOrWhiteSpace(rowTag.Label)
                            ? $"replacement row {rowNumber}"
                            : $"{rowTag.Label} replacement";

                    MessageBox.Show(
                        $"Select a Device Type for the {rowLabel} before submitting the write-up.",
                        "Equipment Replacement Required",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    comboBox.Focus();
                    return false;
                }

                /*
                 * Manually added replacement rows require an Item description.
                 * Old Serial and New Serial remain optional.
                 */
                var itemTextBox =
                    FindVisualChildByFieldKey<TextBox>(
                        rowBorder,
                        "ReplacementItem");

                if (itemTextBox is null)
                    continue;

                if (!string.IsNullOrWhiteSpace(itemTextBox.Text))
                {
                    ClearRequiredFieldWarning(itemTextBox);
                    continue;
                }

                MarkRequiredFieldWarning(itemTextBox);

                MessageBox.Show(
                    $"Enter an Item for replacement row {rowNumber} before submitting the write-up.",
                    "Equipment Replacement Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                itemTextBox.Focus();
                return false;
            }

            return true;
        }

        private static string GetComboBoxSelectedText(ComboBox comboBox)
        {
            if (comboBox.SelectedItem is ComboBoxItem item)
                return item.Content?.ToString()?.Trim() ?? string.Empty;

            return comboBox.SelectedItem?.ToString()?.Trim()
                   ?? comboBox.Text?.Trim()
                   ?? string.Empty;
        }

        private void MarkRequiredFieldWarning(Control control)
        {
            control.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 80, 80));
            control.BorderThickness = new Thickness(1.5);
        }

        private static void ClearRequiredFieldWarning(Control control)
        {
            control.ClearValue(Control.BorderBrushProperty);
            control.ClearValue(Control.BorderThicknessProperty);
        }

        private static T? FindVisualChildByFieldKey<T>(
            DependencyObject root,
            string fieldKey)
            where T : FrameworkElement
        {
            var childCount = VisualTreeHelper.GetChildrenCount(root);

            for (var i = 0; i < childCount; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);

                if (child is T typedChild &&
                    string.Equals(
                        typedChild.Uid,
                        fieldKey,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return typedChild;
                }

                var nested =
                    FindVisualChildByFieldKey<T>(
                        child,
                        fieldKey);

                if (nested is not null)
                    return nested;
            }

            return null;
        }

        private bool CanAddReplacementEntry(bool showMessage = true)
        {
            var currentCount = ReplacementEntriesPanel?.Children.Count ?? 0;

            if (currentCount < MaxReplacementEntries)
                return true;

            if (showMessage)
            {
                MessageBox.Show(
                    $"You can only add up to {MaxReplacementEntries} replacement entries at one time.",
                    "Replacement Entries Limit",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            return false;
        }
    }
}
