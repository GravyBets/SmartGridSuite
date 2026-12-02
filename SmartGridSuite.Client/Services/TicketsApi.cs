using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SmartGridSuite.Contracts.Tickets;
using SmartGridSuite.Contracts.Dispatcher;
using SmartGridSuite.Contracts.SiteDashboard;
using System.Security;


namespace SmartGridSuite.Client.Services
{
    public sealed class TicketsApi
    {
        private readonly ApiClient _api;

        public TicketsApi(ApiClient api) => _api = api;

        public async Task<List<TicketListItemDto>> GetTicketsAsync(string? status = null, string? tech = null, DateTime? from = null, DateTime? to = null,
            CancellationToken ct = default)
        {
            var qs = new List<string>();

            if (!string.IsNullOrWhiteSpace(status))
                qs.Add($"status={Uri.EscapeDataString(status)}");

            if (!string.IsNullOrWhiteSpace(tech))
                qs.Add($"tech={Uri.EscapeDataString(tech)}");

            if (from.HasValue)
                qs.Add($"from={from.Value:yyyy-MM-dd}");

            if (to.HasValue)
                qs.Add($"to={to.Value:yyyy-MM-dd}");

            var path = "api/tickets" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");
            return await _api.GetAsync<List<TicketListItemDto>>(path, ct) ?? new();
        }

        public async Task<ResolveSiteTicketResponse> ResolveSiteTicketAsync(
            string site,
            string employeeId,
            long? explicitTicketId = null,
            CancellationToken ct = default)
        {
            var request =
                new ResolveSiteTicketRequest
                {
                    Site =
                        (site ?? string.Empty).Trim(),

                    EmployeeId =
                        (employeeId ?? string.Empty).Trim(),

                    ExplicitTicketId =
                        explicitTicketId.HasValue &&
                        explicitTicketId.Value > 0
                            ? explicitTicketId
                            : null
                };

            return await _api.PostAsync<
                       ResolveSiteTicketRequest,
                       ResolveSiteTicketResponse>(
                           "api/tickets/resolve-site-ticket",
                           request,
                           ct)
                   ?? new ResolveSiteTicketResponse
                   {
                       Resolution = "NoActiveTicket",
                       Message =
                           "The API did not return a ticket resolution."
                   };
        }

        public async Task<TicketSummaryDto> GetSummaryAsync(CancellationToken ct = default)
        {
            return await _api.GetAsync<TicketSummaryDto>("api/tickets/summary", ct)
                   ?? new TicketSummaryDto();
        }

        public async Task<TicketSummaryDto> QuerySummaryAsync(
            TicketQueryRequest req,
            CancellationToken ct = default)
        {
            return await _api.PostAsync<
                       TicketQueryRequest,
                       TicketSummaryDto>(
                           "api/tickets/summary/query",
                           req,
                           ct)
                   ?? new TicketSummaryDto();
        }

        public async Task<TicketQueryResponse> QueryTicketsAsync(TicketQueryRequest req, CancellationToken ct = default)
        {
            return await _api.PostAsync<TicketQueryRequest, TicketQueryResponse>(
                       "api/tickets/query",
                       req,
                       ct)
                   ?? new TicketQueryResponse();
        }

        public async Task<List<TicketListItemDto>> GetTicketsBySiteAsync(string siteId, CancellationToken ct = default)
        {
            siteId = (siteId ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(siteId))
                return new();

            return await _api.GetAsync<List<TicketListItemDto>>(
                       $"api/tickets/by-site/{Uri.EscapeDataString(siteId)}",
                       ct)
                   ?? new();
        }

        public async Task<List<TicketFilterStatusDto>> GetFilterStatusesAsync(CancellationToken ct = default)
        {
            return await _api.GetAsync<List<TicketFilterStatusDto>>(
                       "api/tickets/filter-statuses",
                       ct)
                   ?? new List<TicketFilterStatusDto>();
        }

        public async Task<long> CreateTicketAsync(CreateTicketRequest req, CancellationToken ct = default)
        {
            var res = await _api.PostAsync<CreateTicketRequest, CreateTicketResponse>("api/tickets", req, ct);
            return res?.Id ?? 0;
        }

        public async Task<long> UpdateTicketAsync(long id, UpdateTicketRequest req, CancellationToken ct = default)
        {
            var res = await _api.PostAsync<UpdateTicketRequest, UpdateTicketResponse>(
                $"api/tickets/{id}/update",
                req,
                ct);

            return res?.Id ?? 0;
        }

        public async Task<DeleteTicketResponse> DeleteTicketAsync(long id, string deletedBy, CancellationToken ct = default)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(id),
                    "A valid ticket ID is required.");
            }

            var request =
                new DeleteTicketRequest
                {
                    ConfirmPermanentDelete = true,

                    DeletedBy =
                        string.IsNullOrWhiteSpace(deletedBy)
                            ? "Unknown"
                            : deletedBy.Trim()
                };

            return await _api.PostAsync<
                       DeleteTicketRequest,
                       DeleteTicketResponse>(
                           $"api/tickets/{id}/delete",
                           request,
                           ct)
                   ?? throw new InvalidOperationException(
                       "The API did not return a delete result.");
        }

        public async Task<List<SapQueueImportPreviewResultRow>> PreviewSapQueueImportAsync(SapQueueImportPreviewRequest req, CancellationToken ct = default)
        {
            return await _api.PostAsync<SapQueueImportPreviewRequest, List<SapQueueImportPreviewResultRow>>(
                       "api/tickets/sap-import/preview", req, ct)
                   ?? new();
        }

        public async Task<List<TicketFilterStatusDto>> GetSapQueueImportStatusOptionsAsync(CancellationToken ct = default)
        {
            return await _api.GetAsync<List<TicketFilterStatusDto>>(
                       "api/tickets/sap-import/status-options",
                       ct)
                   ?? new List<TicketFilterStatusDto>();
        }

        public async Task<SapQueueImportCommitResponse> CommitSapQueueImportAsync(SapQueueImportCommitRequest req, CancellationToken ct = default)
        {
            return await _api.PostAsync<SapQueueImportCommitRequest, SapQueueImportCommitResponse>(
                       "api/tickets/sap-import/commit", req, ct)
                   ?? new SapQueueImportCommitResponse(0, 0, 0, new());
        }

        public async Task<List<DispatchTaskListItemDto>> GetDispatchTasksAsync(CancellationToken ct = default)
        {
            return await _api.GetAsync<List<DispatchTaskListItemDto>>("api/tickets/dispatch-tasks", ct) ?? new();
        }

        public async Task<DispatchTaskQueryResponse> QueryDispatchTasksAsync(DispatchTaskQueryRequest request, CancellationToken ct = default)
        {
            return await _api.PostAsync<DispatchTaskQueryRequest, DispatchTaskQueryResponse>(
                       "api/tickets/dispatch-tasks/query",
                       request,
                       ct)
                   ?? new DispatchTaskQueryResponse();
        }

        public async Task<TicketListItemDto?> GetTicketByIdAsync(long ticketId, CancellationToken ct = default)
        {
            if (ticketId <= 0)
                return null;

            return await _api.GetAsync<TicketListItemDto>(
                $"api/tickets/{ticketId}",
                ct);
        }

        public async Task<TicketWriteUpHistoryResponse> GetWriteUpHistoryAsync(
            long ticketId,
            CancellationToken ct = default)
        {
            if (ticketId <= 0)
                return new TicketWriteUpHistoryResponse();

            return await _api.GetAsync<TicketWriteUpHistoryResponse>(
                       $"api/tickets/{ticketId}/write-up-history",
                       ct)
                   ?? new TicketWriteUpHistoryResponse();
        }

        public async Task<long> CloseDispatchTaskAsync(long ticketId, CancellationToken ct = default)
        {
            var res = await _api.PostAsync<object, UpdateTicketResponse>(
                $"api/tickets/{ticketId}/close-dispatch-task",
                new { },
                ct);

            return res?.Id ?? 0;
        }

        public async Task<DispatchCloseoutChecklistItemDto?> UpdateDispatchCloseoutChecklistItemAsync(
            long ticketId,
            long itemId,
            bool isCompleted,
            string updatedBy,
            CancellationToken ct = default)
        {
            if (ticketId <= 0 || itemId <= 0)
                return null;

            var request =
                new UpdateDispatchCloseoutChecklistItemRequest
                {
                    IsCompleted =
                        isCompleted,

                    UpdatedBy =
                        string.IsNullOrWhiteSpace(updatedBy)
                            ? "Dispatcher"
                            : updatedBy.Trim()
                };

            return await _api.PutAsync<
                UpdateDispatchCloseoutChecklistItemRequest,
                DispatchCloseoutChecklistItemDto>(
                    $"api/tickets/{ticketId}/" +
                    $"dispatch-closeout-items/{itemId}",
                    request,
                    ct);
        }

        // Request Capital
        public async Task RequestCapitalAsync(long id, string reason, string requestedBy = "Unknown", CancellationToken ct = default)
        {
            await _api.PostAsync<TicketActionReasonRequest, UpdateTicketResponse>(
                $"api/tickets/{id}/request-capital",
                new TicketActionReasonRequest
                {
                    Reason = reason ?? string.Empty,
                    RequestedBy = requestedBy ?? "Unknown"
                },
                ct);
        }

        // Request Maintenance
        public async Task RequestMaintenanceAsync(long id, string reason, string requestedBy = "Unknown", CancellationToken ct = default)
        {
            await _api.PostAsync<TicketActionReasonRequest, UpdateTicketResponse>(
                $"api/tickets/{id}/request-maintenance",
                new TicketActionReasonRequest
                {
                    Reason = reason ?? string.Empty,
                    RequestedBy = requestedBy ?? "Unknown"
                },
                ct);
        }

        // Request Ticket
        public async Task<long> RequestTicketAsync(string site, string reason, string requestedBy = "Unknown", CancellationToken ct = default)
        {
            var cleanSite = (site ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(cleanSite))
                return 0;

            var existingTickets = await GetTicketsBySiteAsync(cleanSite, ct);

            var existingRequest = existingTickets
                .Where(x =>
                    string.Equals(x.NotificationName, "Ticket requested from Site Dashboard", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(x.Status, "Closed", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(x.Status, "Completed", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(x.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(x.Status, "Canceled", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => x.LastActivityAt)
                .FirstOrDefault();

            if (existingRequest is not null)
                return existingRequest.Id;

            var cleanReason = string.IsNullOrWhiteSpace(reason)
                ? "Ticket requested from Site Dashboard."
                : reason.Trim();

            var request = new CreateTicketRequest(
                Site: cleanSite,
                NotificationName: "Ticket requested from Site Dashboard",
                Notification: string.Empty,
                WorkOrder: null,
                WorkOrderClass: string.Empty,
                GroupCode: string.Empty,
                PriorityDays: 0,
                Problem: cleanReason,
                TaskCategoryId: null,
                ActionRequiredOverride: "Review ticket request from Site Dashboard",
                AssignedTech: "(Unassigned)",
                Status: "Needs Review",
                Notes: $"Ticket requested from Site Dashboard.{Environment.NewLine}Reason: {cleanReason}",
                CreatedBy: requestedBy ?? "Unknown"
            );

            return await CreateTicketAsync(request, ct);
        }

        // Submits one confirmed write-up using a client-generated idempotency key so
        // retrying an uncertain request cannot create duplicate History records.
        public async Task SubmitWriteUpAsync(
            long ticketId,
            string site,
            Guid clientSubmissionId,
            string finalWriteUpText,
            string siteHistoryWriteUpText,
            string submittedBy = "Unknown",
            IReadOnlyCollection<uint>? writeUpFlagIds = null,
            IReadOnlyCollection<uint>? referToOptionIds = null,
            IReadOnlyCollection<SubmitTicketWriteUpTechnician>? selectedTechnicians = null,
            bool equipmentWasSwapped = false,
            bool ipAddressWasChanged = false,
            CancellationToken ct = default,
            IReadOnlyCollection<SupplementalEquipmentSwapRequest>? supplementalEquipmentSwaps = null,
            IReadOnlyCollection<SupplementalEquipmentInstallationRequest>? supplementalEquipmentInstallations = null)
        {
            if (clientSubmissionId == Guid.Empty)
            {
                throw new ArgumentException(
                    "A client submission ID is required.",
                    nameof(clientSubmissionId));
            }

            await _api.PostAsync<
                SubmitTicketWriteUpRequest,
                UpdateTicketResponse>(
                    $"api/tickets/{ticketId}/submit-writeup",
                    new SubmitTicketWriteUpRequest
                    {
                        ClientSubmissionId = clientSubmissionId,
                        Site = (site ?? string.Empty).Trim(),
                        FinalWriteUpText = finalWriteUpText ?? string.Empty,
                        SiteHistoryWriteUpText = siteHistoryWriteUpText ?? string.Empty,
                        SubmittedBy = submittedBy ?? "Unknown",

                        WriteUpFlagIds =
                            new List<uint>(
                                writeUpFlagIds ??
                                Array.Empty<uint>()),

                        ReferToOptionIds =
                            new List<uint>(
                                referToOptionIds ??
                                Array.Empty<uint>()),

                        SelectedTechnicians =
                            new List<SubmitTicketWriteUpTechnician>(
                                selectedTechnicians ??
                                Array.Empty<SubmitTicketWriteUpTechnician>()),

                        SupplementalEquipmentInstallations = new List<SupplementalEquipmentInstallationRequest>(
                            supplementalEquipmentInstallations ?? Array.Empty<SupplementalEquipmentInstallationRequest>()),
                        SupplementalEquipmentSwaps = new List<SupplementalEquipmentSwapRequest>(
                            supplementalEquipmentSwaps ?? Array.Empty<SupplementalEquipmentSwapRequest>()),
                        EquipmentWasSwapped = equipmentWasSwapped,
                        IpAddressWasChanged = ipAddressWasChanged
                    },
                    ct);
        }

        public async Task<List<SiteHistoryPreviewDto>> GetSiteHistoryAsync(string siteId, CancellationToken ct = default)
        {
            siteId = (siteId ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(siteId))
                return new List<SiteHistoryPreviewDto>();

            return await _api.GetAsync<List<SiteHistoryPreviewDto>>(
                       $"api/tickets/site-history/{Uri.EscapeDataString(siteId)}",
                       ct)
                   ?? new List<SiteHistoryPreviewDto>();
        }

        public async Task<SiteHistoryPreviewDto> UpdateSiteHistoryAsync(
            long historyId,
            UpdateSiteHistoryRequest request,
            CancellationToken ct = default)
        {
            if (historyId <= 0)
                throw new ArgumentOutOfRangeException(nameof(historyId));

            return await _api.PostAsync<
                           UpdateSiteHistoryRequest,
                           SiteHistoryPreviewDto>(
                               $"api/tickets/site-history/{historyId}/update",
                               request,
                               ct)
                   ?? throw new InvalidOperationException(
                       "The API did not return the updated Site History entry.");
        }

        public async Task<SubmittedWriteUpMutationResponse> UpdateSubmittedWriteUpAsync(long submissionId,
            UpdateSubmittedWriteUpRequest request, CancellationToken ct = default)
        {
            return await _api.PostAsync<UpdateSubmittedWriteUpRequest, SubmittedWriteUpMutationResponse>(
                       $"api/tickets/writeups/{submissionId}/update",
                       request,
                       ct)
                   ?? new SubmittedWriteUpMutationResponse();
        }

        public async Task<SubmittedWriteUpMutationResponse> DeleteSubmittedWriteUpAsync(long submissionId,
            DeleteSubmittedWriteUpRequest request, CancellationToken ct = default)
        {
            return await _api.PostAsync<DeleteSubmittedWriteUpRequest, SubmittedWriteUpMutationResponse>(
                       $"api/tickets/writeups/{submissionId}/delete",
                       request,
                       ct)
                   ?? new SubmittedWriteUpMutationResponse();
        }

        public async Task<BulkTicketUpdateResponse> BulkAssignTicketsAsync(BulkAssignTicketsRequest request, CancellationToken ct = default)
        {
            return await _api.PostAsync<BulkAssignTicketsRequest, BulkTicketUpdateResponse>(
                       "api/tickets/bulk-assign",
                       request,
                       ct)
                   ?? new BulkTicketUpdateResponse();
        }

        public async Task<BulkTicketUpdateResponse> BulkSetProblemAsync(BulkSetProblemRequest request, CancellationToken ct = default)
        {
            return await _api.PostAsync<BulkSetProblemRequest, BulkTicketUpdateResponse>(
                       "api/tickets/bulk-set-problem",
                       request,
                       ct)
                   ?? new BulkTicketUpdateResponse();
        }

        public async Task<BulkTicketUpdateResponse> BulkSetStatusAsync(BulkSetStatusRequest request, CancellationToken ct = default)
        {
            return await _api.PostAsync<BulkSetStatusRequest, BulkTicketUpdateResponse>(
                       "api/tickets/bulk-set-status",
                       request,
                       ct)
                   ?? new BulkTicketUpdateResponse();
        }

        public async Task<BulkTicketUpdateResponse> BulkSetWorkOrderTypeAsync(BulkSetWorkOrderTypeRequest request,
            CancellationToken ct = default)
        {
            return await _api.PostAsync<BulkSetWorkOrderTypeRequest, BulkTicketUpdateResponse>(
                       "api/tickets/bulk-set-work-order-type",
                       request,
                       ct)
                   ?? new BulkTicketUpdateResponse();
        }

        public async Task<SapQueueImportLastImportDto> GetLastSapQueueImportAsync(
            CancellationToken ct = default)
        {
            return await _api.GetAsync<SapQueueImportLastImportDto>(
                       "api/tickets/sap-import/last",
                       ct)
                   ?? new SapQueueImportLastImportDto();
        }
    }
}