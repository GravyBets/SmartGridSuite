using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartGridSuite.Api.Data;
using SmartGridSuite.Api.Data.Entities;
using SmartGridSuite.Contracts.SiteDashboard;

namespace SmartGridSuite.Api.Controllers
{
    [ApiController]
    [Route("api/site-equipment")]
    public sealed class SupplementalSiteEquipmentController : ControllerBase
    {
        private readonly SmartGridDbContext _db;

        public SupplementalSiteEquipmentController(SmartGridDbContext db) => _db = db;

        private IQueryable<SupplementalEquipmentTypeDto> TypeDtos(bool activeOnly)
        {
            var types = _db.SupplementalEquipmentTypes.AsNoTracking();
            if (activeOnly)
                types = types.Where(x => x.IsActive);

            return types.Select(x => new SupplementalEquipmentTypeDto
            {
                Id = x.Id,
                DisplayName = x.DisplayName,
                IsActive = x.IsActive,
                InstalledCount = _db.SupplementalSiteEquipment.Count(d => d.DeviceTypeId == x.Id && d.IsActive),
                HasBeenUsed = _db.SupplementalSiteEquipment.Any(d => d.DeviceTypeId == x.Id)
            });
        }

        [HttpGet("types")]
        [HttpGet("~/api/admin/general-settings/supplemental-device-types")]
        public async Task<ActionResult<List<SupplementalEquipmentTypeDto>>> GetTypes(
            [FromQuery] bool activeOnly = true, CancellationToken ct = default)
        {
            return Ok(await TypeDtos(activeOnly).OrderBy(x => x.DisplayName).ToListAsync(ct));
        }

        [HttpPost("~/api/admin/general-settings/supplemental-device-types")]
        public async Task<ActionResult<SupplementalEquipmentTypeDto>> CreateType(
            SaveSupplementalEquipmentTypeRequest request, CancellationToken ct)
        {
            var name = (request.DisplayName ?? "").Trim();
            if (name.Length == 0 || name.Length > 100)
                return BadRequest("Device name must contain 1–100 characters.");

            var now = DateTime.UtcNow;
            var type = new SupplementalEquipmentTypeEntity
            {
                DisplayName = name,
                IsActive = request.IsActive,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            _db.SupplementalEquipmentTypes.Add(type);
            try { await _db.SaveChangesAsync(ct); }
            catch (DbUpdateException ex) when (HasMySqlError(ex, 1062))
            {
                return Conflict("A device type with that name already exists.");
            }

            return Ok(await TypeDtos(false).SingleAsync(x => x.Id == type.Id, ct));
        }

        [HttpPut("~/api/admin/general-settings/supplemental-device-types/{id:long}")]
        public async Task<ActionResult<SupplementalEquipmentTypeDto>> UpdateType(
            long id, SaveSupplementalEquipmentTypeRequest request, CancellationToken ct)
        {
            var name = (request.DisplayName ?? "").Trim();
            if (name.Length == 0 || name.Length > 100)
                return BadRequest("Device name must contain 1–100 characters.");

            var type = await _db.SupplementalEquipmentTypes.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (type == null)
                return NotFound();

            type.DisplayName = name;
            type.IsActive = request.IsActive;
            type.UpdatedAtUtc = DateTime.UtcNow;
            try { await _db.SaveChangesAsync(ct); }
            catch (DbUpdateException ex) when (HasMySqlError(ex, 1062))
            {
                return Conflict("A device type with that name already exists.");
            }

            return Ok(await TypeDtos(false).SingleAsync(x => x.Id == id, ct));
        }

        [HttpDelete("~/api/admin/general-settings/supplemental-device-types/{id:long}")]
        public async Task<IActionResult> DeleteType(long id, CancellationToken ct)
        {
            var type = await _db.SupplementalEquipmentTypes.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (type == null)
                return NotFound();

            // Includes removed devices. A type that has ever been used cannot be deleted.
            if (await _db.SupplementalSiteEquipment.AnyAsync(x => x.DeviceTypeId == id, ct))
                return Conflict("This device type has been used. Deactivate it instead.");

            _db.SupplementalEquipmentTypes.Remove(type);
            try { await _db.SaveChangesAsync(ct); }
            catch (DbUpdateException ex) when (HasMySqlError(ex, 1451))
            {
                return Conflict("This device type is in use. Deactivate it instead.");
            }
            return NoContent();
        }

        [HttpGet("{siteId}")]
        public async Task<ActionResult<List<SupplementalSiteEquipmentDto>>> GetSiteDevices(
            string siteId, CancellationToken ct)
        {
            var site = NormalizeSite(siteId);
            if (site == null)
                return BadRequest("A valid site ID is required.");

            // Do NOT filter on DeviceType.IsActive: deactivated types remain installed.
            return Ok(await _db.SupplementalSiteEquipment.AsNoTracking()
                .Where(x => x.SiteId == site && x.IsActive)
                .OrderBy(x => x.DeviceType.DisplayName).ThenBy(x => x.Id)
                .Select(x => new SupplementalSiteEquipmentDto
                {
                    Id = x.Id, DeviceTypeId = x.DeviceTypeId,
                    DeviceName = x.DeviceType.DisplayName, SerialNumber = x.SerialNumber,
                    Version = x.Version,
                    CreatedAtUtc = x.CreatedAtUtc
                }).ToListAsync(ct));
        }

        [HttpPost("{siteId}")]
        public async Task<ActionResult<SupplementalSiteEquipmentDto>> AddDevice(
            string siteId, AddSupplementalSiteEquipmentRequest request, CancellationToken ct)
        {
            var site = NormalizeSite(siteId);
            var serial = (request.SerialNumber ?? "").Trim();
            var found = (request.FoundSerial ?? "").Trim();
            var actor = (request.UpdatedBy ?? "").Trim();
            if (site == null || request.DeviceTypeId <= 0 || request.ClientRequestId == Guid.Empty ||
                serial.Length == 0 || serial.Length > 255 || found.Length > 255 || actor.Length == 0 || actor.Length > 100)
                return BadRequest("Site, device type, request ID, serial number and technician are required.");

            var key = request.ClientRequestId.ToString("D");
            var previous = await _db.SupplementalSiteEquipment.AsNoTracking()
                .Include(x => x.DeviceType).SingleOrDefaultAsync(x => x.ClientRequestId == key, ct);
            if (previous != null)
                return ReplayAdd(previous, site, request.DeviceTypeId, serial);

            // Keep type validation and installation together; deactivation/deletion
            // cannot race past this transaction's read of the selected type.
            await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            var type = await _db.SupplementalEquipmentTypes
                .SingleOrDefaultAsync(x => x.Id == request.DeviceTypeId && x.IsActive, ct);
            if (type == null)
                return Conflict("This device type is not active. Refresh the device list.");

            var now = DateTime.UtcNow;
            var device = new SupplementalSiteEquipmentEntity
            {
                SiteId = site, ClientRequestId = key, DeviceTypeId = type.Id,
                DeviceType = type, SerialNumber = serial, IsActive = true, Version = 1,
                CreatedAtUtc = now, UpdatedAtUtc = now, CreatedBy = actor, UpdatedBy = actor
            };
            _db.SupplementalSiteEquipment.Add(device);
            _db.SupplementalEquipmentHistory.Add(new SupplementalEquipmentHistoryEntity
            {
                Device = device, EventType = "Added", DeviceNameSnapshot = type.DisplayName,
                OldSerialNumber = found.Length == 0 ? null : found,
                NewSerialNumber = serial, ChangedAtUtc = now, ChangedBy = actor
            });

            try
            {
                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch (DbUpdateException ex) when (HasMySqlError(ex, 1062))
            {
                await tx.RollbackAsync(ct);
                await tx.DisposeAsync();
                _db.ChangeTracker.Clear();
                var replay = await _db.SupplementalSiteEquipment.AsNoTracking()
                    .Include(x => x.DeviceType).SingleOrDefaultAsync(x => x.ClientRequestId == key, ct);
                if (replay != null)
                    return ReplayAdd(replay, site, request.DeviceTypeId, serial);
                throw;
            }

            return Ok(ToDeviceDto(device));
        }

        [HttpPost("{siteId}/{id:long}/remove")]
        public async Task<IActionResult> RemoveDevice(
            string siteId, long id, RemoveSupplementalSiteEquipmentRequest request, CancellationToken ct)
        {
            var site = NormalizeSite(siteId);
            var actor = (request.UpdatedBy ?? "").Trim();
            if (site == null || request.ExpectedVersion <= 0 || actor.Length == 0 || actor.Length > 100)
                return BadRequest("A valid site, device version and technician are required.");

            var device = await _db.SupplementalSiteEquipment.Include(x => x.DeviceType)
                .SingleOrDefaultAsync(x => x.Id == id && x.SiteId == site, ct);
            if (device == null)
                return NotFound();
            if (!device.IsActive)
                return NoContent();
            if (device.Version != request.ExpectedVersion)
                return Conflict("This device has changed. Refresh the equipment list.");

            var now = DateTime.UtcNow;
            device.IsActive = false;
            device.Version++;
            device.UpdatedAtUtc = now;
            device.UpdatedBy = actor;
            _db.SupplementalEquipmentHistory.Add(new SupplementalEquipmentHistoryEntity
            {
                DeviceId = device.Id, EventType = "Removed", DeviceNameSnapshot = device.DeviceType.DisplayName,
                OldSerialNumber = device.SerialNumber, ChangedAtUtc = now, ChangedBy = actor
            });
            try { await _db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict("This device changed during removal. Refresh the equipment list.");
            }
            return NoContent();
        }

        private ActionResult<SupplementalSiteEquipmentDto> ReplayAdd(
            SupplementalSiteEquipmentEntity device, string site, long typeId, string serial)
        {
            if (!string.Equals(device.SiteId, site, StringComparison.OrdinalIgnoreCase) ||
                device.DeviceTypeId != typeId || !string.Equals(device.SerialNumber, serial, StringComparison.Ordinal))
                return Conflict("This request ID belongs to another device installation.");
            if (!device.IsActive)
                return Conflict("This installation was already removed. Start a new installation if appropriate.");
            return Ok(ToDeviceDto(device));
        }

        private static SupplementalSiteEquipmentDto ToDeviceDto(SupplementalSiteEquipmentEntity device) => new()
        {
            Id = device.Id, DeviceTypeId = device.DeviceTypeId,
            DeviceName = device.DeviceType.DisplayName, SerialNumber = device.SerialNumber,
            Version = device.Version,
            CreatedAtUtc = device.CreatedAtUtc
        };

        private static string? NormalizeSite(string? value)
        {
            var site = (value ?? "").Trim().ToUpperInvariant();
            return site.Length is > 0 and <= 50 ? site : null;
        }

        private static bool HasMySqlError(DbUpdateException ex, int number)
            => ex.InnerException is MySqlConnector.MySqlException mysql && mysql.Number == number;
    }
}
