using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ProteinOnWheelsAPI.Data;
using ProteinOnWheelsAPI.Models;
using ProteinOnWheelsAPI.DTOs;

namespace ProteinOnWheelsAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class MobileCartsController : ControllerBase
{
    private readonly AppDbContext _context;

    public MobileCartsController(AppDbContext context)
    {
        _context = context;
    }

    // Get all carts - Admin
    [HttpGet]
    public IActionResult GetCarts()
    {
        var carts = _context.MobileCarts
            .OrderBy(c => c.Id)
            .ToList();

        return Ok(carts);
    }

    // Add a new cart - Admin
    [HttpPost]
    public IActionResult AddCart(MobileCartDTO dto)
    {
        var name = dto.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
            return BadRequest("Cart name is required.");

        if (_context.MobileCarts.Any(c =>
            c.Name.ToLower() == name.ToLower()))
        {
            return BadRequest("Cart name already exists.");
        }

        var cart = new MobileCart
        {
            Name = name,
            IsActive = dto.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.MobileCarts.Add(cart);
        _context.SaveChanges();

        return Ok(cart);
    }

    // Update a cart - Admin
    [HttpPut("{id}")]
    public IActionResult UpdateCart(int id, MobileCartDTO dto)
    {
        var cart = _context.MobileCarts.Find(id);

        if (cart == null)
            return NotFound("Cart not found.");

        var name = dto.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
            return BadRequest("Cart name is required.");

        if (_context.MobileCarts.Any(c =>
            c.Id != id &&
            c.Name.ToLower() == name.ToLower()))
        {
            return BadRequest("Cart name already exists.");
        }

        cart.Name = name;
        cart.IsActive = dto.IsActive;

        _context.SaveChanges();

        return Ok(cart);
    }

    // Delete a cart and its schedules - Admin
    [HttpDelete("{id}")]
    public IActionResult DeleteCart(int id)
    {
        var cart = _context.MobileCarts.Find(id);

        if (cart == null)
            return NotFound("Cart not found.");

        var schedules = _context.MobileCartSchedules
            .Where(s => s.MobileCartId == id)
            .ToList();

        _context.MobileCartSchedules.RemoveRange(schedules);
        _context.MobileCarts.Remove(cart);

        _context.SaveChanges();

        return Ok(new
        {
            message = "Cart deleted successfully."
        });
    }

    // Get all schedules - Admin
    [HttpGet("schedules")]
    public IActionResult GetSchedules()
    {
        var schedules = _context.MobileCartSchedules
            .Include(s => s.MobileCart)
            .OrderByDescending(s => s.Date)
            .ThenBy(s => s.OpeningTime)
            .ToList();

        return Ok(schedules);
    }

    // Add a schedule - Admin
    [HttpPost("schedules")]
    public IActionResult AddSchedule(MobileCartScheduleDTO dto)
    {
        var error = ValidateSchedule(dto);

        if (error != null)
            return BadRequest(error);

        var schedule = new MobileCartSchedule
        {
            MobileCartId = dto.MobileCartId,
            LocationName = dto.LocationName.Trim(),
            Address = dto.Address.Trim(),
            GoogleMapsUrl = dto.GoogleMapsUrl.Trim(),
            Date = dto.Date,
            OpeningTime = dto.OpeningTime,
            ClosingTime = dto.ClosingTime,
            IsAvailable = dto.IsAvailable,
            Message = dto.Message
        };

        _context.MobileCartSchedules.Add(schedule);
        _context.SaveChanges();

        return Ok(schedule);
    }

    // Update a schedule - Admin
    [HttpPut("schedules/{id}")]
    public IActionResult UpdateSchedule(
        int id, MobileCartScheduleDTO dto)
    {
        var schedule = _context.MobileCartSchedules.Find(id);

        if (schedule == null)
            return NotFound("Schedule not found.");

        var error = ValidateSchedule(dto, id);

        if (error != null)
            return BadRequest(error);

        schedule.MobileCartId = dto.MobileCartId;
        schedule.LocationName = dto.LocationName.Trim();
        schedule.Address = dto.Address.Trim();
        schedule.GoogleMapsUrl = dto.GoogleMapsUrl.Trim();
        schedule.Date = dto.Date;
        schedule.OpeningTime = dto.OpeningTime;
        schedule.ClosingTime = dto.ClosingTime;
        schedule.IsAvailable = dto.IsAvailable;
        schedule.Message = dto.Message;

        _context.SaveChanges();

        return Ok(schedule);
    }

    // Delete a schedule - Admin
    [HttpDelete("schedules/{id}")]
    public IActionResult DeleteSchedule(int id)
    {
        var schedule = _context.MobileCartSchedules.Find(id);

        if (schedule == null)
            return NotFound("Schedule not found.");

        _context.MobileCartSchedules.Remove(schedule);
        _context.SaveChanges();

        return Ok(new
        {
            message = "Schedule deleted successfully."
        });
    }

    // Get today's cart locations - Public
    [AllowAnonymous]
    [HttpGet("today")]
    public IActionResult GetTodaysCarts()
    {
        var indianTime = GetIndianTime();

        var today = DateOnly.FromDateTime(indianTime);
        var currentTime = TimeOnly.FromDateTime(indianTime);

        var carts = _context.MobileCarts
            .Where(c => c.IsActive)
            .OrderBy(c => c.Id)
            .ToList();

        var schedules = _context.MobileCartSchedules
            .Where(s => s.Date == today)
            .OrderBy(s => s.OpeningTime)
            .ToList();

        var result = carts.Select(cart =>
        {
            var cartSchedules = schedules
                .Where(s => s.MobileCartId == cart.Id)
                .ToList();

            var status = "Unavailable today";

            if (cartSchedules.Any(s =>
                s.IsAvailable &&
                currentTime >= s.OpeningTime &&
                currentTime < s.ClosingTime))
            {
                status = "Open now";
            }
            else if (cartSchedules.Any(s =>
                s.IsAvailable &&
                currentTime < s.OpeningTime))
            {
                status = "Opening soon";
            }
            else if (cartSchedules.Any(s => s.IsAvailable))
            {
                status = "Closed for today";
            }
            else if (cartSchedules.Any())
            {
                status = "Closed";
            }

            return new
            {
                cart.Id,
                cart.Name,
                Date = today,
                Status = status,

                Schedules = cartSchedules.Select(s => new
                {
                    s.Id,
                    s.LocationName,
                    s.Address,
                    s.GoogleMapsUrl,
                    s.OpeningTime,
                    s.ClosingTime,
                    s.IsAvailable,
                    s.Message,

                    Status = !s.IsAvailable
                        ? "Closed"
                        : currentTime < s.OpeningTime
                            ? "Opening soon"
                            : currentTime >= s.ClosingTime
                                ? "Closed"
                                : "Open now"
                })
            };
        }).ToList();

        return Ok(result);
    }

    // Validate schedule information
    private string? ValidateSchedule(
        MobileCartScheduleDTO dto, int? scheduleId = null)
    {
        if (!_context.MobileCarts.Any(c =>
            c.Id == dto.MobileCartId))
        {
            return "Cart not found.";
        }

        if (string.IsNullOrWhiteSpace(dto.LocationName) ||
            string.IsNullOrWhiteSpace(dto.Address))
        {
            return "Location name and address are required.";
        }

        if (!Uri.TryCreate(
                dto.GoogleMapsUrl,
                UriKind.Absolute,
                out var mapsUri) ||
            mapsUri.Scheme != Uri.UriSchemeHttps)
        {
            return "A valid HTTPS Google Maps link is required.";
        }

        var host = mapsUri.Host.ToLowerInvariant();

        if (host != "maps.google.com" &&
            host != "maps.app.goo.gl" &&
            host != "goo.gl" &&
            host != "www.google.com" &&
            host != "google.com" &&
            host != "www.google.co.in")
        {
            return "Please provide a Google Maps link.";
        }

        var today = DateOnly.FromDateTime(GetIndianTime());

        if (dto.Date < today)
            return "Schedule date cannot be in the past.";

        if (dto.OpeningTime >= dto.ClosingTime)
        {
            return "Closing time must be after opening time.";
        }

        var hasOverlap = dto.IsAvailable &&
            _context.MobileCartSchedules.Any(s =>
                s.MobileCartId == dto.MobileCartId &&
                s.Date == dto.Date &&
                s.IsAvailable &&
                (!scheduleId.HasValue || s.Id != scheduleId.Value) &&
                dto.OpeningTime < s.ClosingTime &&
                dto.ClosingTime > s.OpeningTime);

        if (hasOverlap)
        {
            return "This cart already has a schedule during these timings.";
        }

        return null;
    }

    // Get Indian Standard Time
    private static DateTime GetIndianTime()
    {
        return DateTime.UtcNow.AddHours(5).AddMinutes(30);
    }
}