using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartGridSuite.Api.Data;
using SmartGridSuite.Contracts.Dispatcher.DailyAssignments;

namespace SmartGridSuite.Api.Services
{
    public sealed record DailyAssignmentEmailQueueSettings(bool Enabled);

    // Run one enabled worker per database. The atomic claim also prevents two
    // workers from sending the same row if configurations accidentally overlap.
    public sealed class DailyAssignmentEmailOutboxWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<DailyAssignmentEmailOutboxWorker> _logger;

        public DailyAssignmentEmailOutboxWorker(
            IServiceScopeFactory scopes,
            ILogger<DailyAssignmentEmailOutboxWorker> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (!await ProcessNextAsync(stoppingToken))
                        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Assignment email outbox processing failed.");
                    try { await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                }
            }
        }

        private async Task<bool> ProcessNextAsync(CancellationToken ct)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SmartGridDbContext>();

            // A crash during SMTP can leave delivery ambiguous. Never automatically
            // send an abandoned claim again; flag it for reconciliation instead.
            var staleBefore = DateTime.UtcNow.AddMinutes(-10);
            var abandoned = await db.DailyAssignmentEmailOutbox.AsNoTracking()
                .Where(x => x.Status == "Sending" && x.ClaimedAtUtc < staleBefore)
                .OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
            if (abandoned != null)
            {
                await FinishAsync(abandoned.Id, "NeedsReview", null,
                    "Delivery interrupted or outcome unknown. Check email logs before resending.", ct);
                return true;
            }

            var row = await db.DailyAssignmentEmailOutbox.AsNoTracking()
                .Where(x => x.Status == "Queued")
                .OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
            if (row == null)
                return false;

            var claimedAt = DateTime.UtcNow;
            var claimed = await db.DailyAssignmentEmailOutbox
                .Where(x => x.Id == row.Id && x.Status == "Queued")
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, "Sending")
                    .SetProperty(x => x.ClaimedAtUtc, (DateTime?)claimedAt), ct);
            if (claimed != 1)
                return true;

            EmailSendResult result;
            try
            {
                using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
                budget.CancelAfter(TimeSpan.FromSeconds(30));
                var request = JsonSerializer.Deserialize<EmailSendRequest>(row.PayloadJson)
                    ?? throw new InvalidOperationException("Assignment email payload is missing.");
                if (string.IsNullOrWhiteSpace(row.TitleToken) ||
                    !request.Subject.Contains(row.TitleToken, StringComparison.Ordinal) ||
                    !request.Body.Contains(row.TitleToken, StringComparison.Ordinal))
                    throw new InvalidOperationException("Assignment email title token is missing.");

                // Calculate the email title at delivery time, preserving the existing
                // first/Modified(n) sequence even when multiple publishes are queued.
                var sequence = await scope.ServiceProvider
                    .GetRequiredService<DailyAssignmentEmailSequenceService>()
                    .GetNextAsync(row.TargetDisplay, row.WorkDate, budget.Token);
                request.Subject = request.Subject.Replace(row.TitleToken, sequence.Title, StringComparison.Ordinal);
                request.Body = request.Body.Replace(row.TitleToken, System.Net.WebUtility.HtmlEncode(sequence.Title), StringComparison.Ordinal);

                result = await scope.ServiceProvider.GetRequiredService<EmailService>()
                    .SendAsync(request, budget.Token);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Assignment email outbox delivery could not be confirmed. OutboxId={OutboxId}", row.Id);
                result = new EmailSendResult { Status = "NeedsReview", Message = ex.Message };
            }

            var finalStatus = result.Status is "Sent" or "Skipped" or "DryRun"
                ? result.Status : "NeedsReview";
            // Use a fresh scope/token to persist the result even if SMTP was canceled.
            using var finishBudget = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await FinishAsync(row.Id, finalStatus, result.LogId, result.Message, finishBudget.Token);
            return true;
        }

        private async Task FinishAsync(long id, string status, long? emailLogId,
            string message, CancellationToken ct)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SmartGridDbContext>();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var completedAt = DateTime.UtcNow;
            var updated = await db.DailyAssignmentEmailOutbox
                .Where(x => x.Id == id && x.Status == "Sending")
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, status)
                    .SetProperty(x => x.CompletedAtUtc, (DateTime?)completedAt)
                    .SetProperty(x => x.EmailLogId, emailLogId)
                    .SetProperty(x => x.ResultMessage, message), ct);
            if (updated != 1)
            {
                await tx.RollbackAsync(ct);
                return;
            }

            var requestId = await db.DailyAssignmentEmailOutbox.AsNoTracking()
                .Where(x => x.Id == id).Select(x => x.RequestId).SingleAsync(ct);
            if (requestId != null)
            {
                var receipt = await db.DailyAssignmentPublishReceipts
                    .SingleOrDefaultAsync(x => x.RequestId == requestId, ct);
                if (receipt != null)
                {
                    var response = JsonSerializer.Deserialize<PublishDailyAssignmentTargetResponse>(receipt.ResponseJson);
                    if (response != null)
                    {
                        response.EmailStatus = status;
                        response.EmailLogId = emailLogId;
                        response.EmailMessage = message;
                        receipt.ResponseJson = JsonSerializer.Serialize(response);
                    }
                }
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            _logger.LogInformation("Assignment email outbox completed. OutboxId={OutboxId} Status={Status} EmailLogId={EmailLogId}",
                id, status, emailLogId);
        }
    }
}
