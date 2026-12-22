using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InternalEmployeePortal.BLL.Common;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.BLL.Services;
using InternalEmployeePortal.DAL.Entities;
using InternalEmployeePortal.DAL.Enums;
using InternalEmployeePortal.Web.Infrastructure;
using InternalEmployeePortal.Web.Models;

namespace InternalEmployeePortal.Web.Controllers;

[Authorize]
public class TicketsController : Controller
{
    private const int MaxAttachments = 5;
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".png", ".jpg", ".jpeg", ".gif", ".txt", ".zip" };

    private readonly ITicketService _ticketService;
    private readonly IWebHostEnvironment _environment;

    public TicketsController(ITicketService ticketService, IWebHostEnvironment environment)
    {
        _ticketService = ticketService;
        _environment = environment;
    }

    public async Task<IActionResult> Index(TicketCategory? category, TicketStatus? status, TicketPriority? priority, string? search, int page = 1)
    {
        var model = new TicketIndexViewModel
        {
            Category = category,
            Status = status,
            Priority = priority,
            Search = search,
            Tickets = await _ticketService.GetVisibleTicketsAsync(User.ToViewer(), new TicketFilterDto
            {
                Category = category,
                Status = status,
                Priority = priority,
                Search = search,
                Page = page,
                PageSize = 10
            })
        };
        return View(model);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TicketCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var attachments = await SaveAttachmentsAsync(model.Attachments);
        if (attachments == null)
        {
            return View(model);
        }

        var result = await _ticketService.CreateAsync(new TicketCreateDto
        {
            Title = model.Title,
            Description = model.Description,
            Category = model.Category,
            Priority = model.Priority,
            IsConfidential = model.IsConfidential,
            CreatedById = User.ToViewer().UserId
        }, attachments);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not submit the ticket.");
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Details), new { id = result.ResultId });
    }

    public async Task<IActionResult> Details(int id)
    {
        var viewer = User.ToViewer();
        var ticket = await _ticketService.GetTicketDetailsAsync(id, viewer);
        if (ticket == null)
        {
            return NotFound();
        }

        var model = new TicketDetailsViewModel
        {
            Ticket = ticket,
            IsStaff = viewer.IsTicketStaff,
            IsCreator = ticket.CreatedById == viewer.UserId,
            AllowedStatuses = _ticketService.GetAllowedTransitions(ticket.Status).ToList(),
            AssignableStaff = viewer.IsTicketStaff
                ? await _ticketService.GetAssignableStaffAsync(ticket.Category)
                : new List<UserPickDto>()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMessage(TicketMessageViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Reply cannot be empty.";
            return RedirectToAction(nameof(Details), new { id = model.TicketId });
        }

        var attachments = await SaveAttachmentsAsync(model.Attachments);
        if (attachments == null)
        {
            return RedirectToAction(nameof(Details), new { id = model.TicketId });
        }

        var result = await _ticketService.AddMessageAsync(new TicketMessageCreateDto
        {
            TicketId = model.TicketId,
            SenderId = User.ToViewer().UserId,
            MessageBody = model.MessageBody,
            IsInternalNote = model.IsInternalNote
        }, User.ToViewer(), attachments);

        this.SetResultMessage(result);
        return RedirectToAction(nameof(Details), new { id = model.TicketId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatus status)
    {
        var result = await _ticketService.ChangeStatusAsync(id, status, User.ToViewer());
        this.SetResultMessage(result);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, string staffId)
    {
        var result = await _ticketService.AssignAsync(id, staffId, User.ToViewer());
        this.SetResultMessage(result);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Escalate(int id, bool escalate)
    {
        var result = await _ticketService.SetEscalatedAsync(id, escalate, User.ToViewer());
        this.SetResultMessage(result);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rate(TicketRateViewModel model)
    {
        var result = await _ticketService.RateAsync(new TicketRateDto
        {
            TicketId = model.TicketId,
            UserId = User.ToViewer().UserId,
            Rating = model.Rating,
            Feedback = model.Feedback
        });

        this.SetResultMessage(result);
        return RedirectToAction(nameof(Details), new { id = model.TicketId });
    }

    private async Task<List<TicketAttachment>?> SaveAttachmentsAsync(List<IFormFile>? files)
    {
        var list = files?.Where(f => f.Length > 0).ToList() ?? new List<IFormFile>();
        if (list.Count == 0)
        {
            return new List<TicketAttachment>();
        }
        if (list.Count > MaxAttachments)
        {
            ModelState.AddModelError(string.Empty, $"A maximum of {MaxAttachments} files can be attached.");
            return null;
        }

        var entities = new List<TicketAttachment>();
        var relativeFolder = Path.Combine("uploads", "tickets", DateTime.Now.ToString("yyyy"), DateTime.Now.ToString("MM"));
        var absoluteFolder = Path.Combine(_environment.WebRootPath, relativeFolder);
        Directory.CreateDirectory(absoluteFolder);

        foreach (var file in list)
        {
            var extension = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(string.Empty, $"File type '{extension}' is not allowed: {file.FileName}");
                return null;
            }
            if (file.Length > MaxFileSizeBytes)
            {
                ModelState.AddModelError(string.Empty, $"File is larger than 5 MB: {file.FileName}");
                return null;
            }

            var storedName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            using (var stream = System.IO.File.Create(Path.Combine(absoluteFolder, storedName)))
            {
                await file.CopyToAsync(stream);
            }

            entities.Add(new TicketAttachment
            {
                FileName = Path.GetFileName(file.FileName),
                FilePath = $"/{relativeFolder.Replace('\\', '/')}/{storedName}",
                FileSize = file.Length,
                UploadedAt = DateTime.Now
            });
        }

        return entities;
    }
}
