using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using SmartLiftQueueSystem.Data;
using SmartLiftQueueSystem.Models;

namespace SmartLiftQueueSystem.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var adminId = HttpContext.Session.GetInt32("AdminId");
            if (adminId == null)
            {
                return RedirectToAction("AdminLogin", "Account");
            }

            ViewBag.AdminName = HttpContext.Session.GetString("AdminName");

            var lifts = await _context.Lifts.ToListAsync();
            ViewBag.GuardCodes = await _context.GuardCodes.OrderByDescending(c => c.GeneratedAt).ToListAsync();
            return View(lifts);

        }
        [HttpPost]
        public async Task<IActionResult> ToggleMaintenance(int liftId)
        {
            var adminId = HttpContext.Session.GetInt32("AdminId");
            if (adminId == null)
            {
                return RedirectToAction("AdminLogin", "Account");
            }

            var lift = await _context.Lifts.FindAsync(liftId);
            if (lift != null)
            {
                // If trying to set an active lift to maintenance, check for active queues first
                if (lift.IsActive)
                {
                    bool hasActiveQueue = await _context.Queues
                        .AnyAsync(q => q.LiftId == liftId && (q.Status == "Waiting" || q.Status == "Boarding"));

                    if (hasActiveQueue)
                    {
                        TempData["Error"] = $"Cannot set {lift.Name} under maintenance — it currently has students waiting or boarding.";
                        return RedirectToAction("Dashboard");
                    }
                }

                lift.IsActive = !lift.IsActive;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard");
        }
        [HttpPost]
        public async Task<IActionResult> GenerateGuardCode()
        {
            var adminId = HttpContext.Session.GetInt32("AdminId");
            if (adminId == null)
            {
                return RedirectToAction("AdminLogin", "Account");
            }

            string newCode = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();

            var guardCode = new GuardCode
            {
                Code = newCode,
                IsUsed = false,
                GeneratedAt = DateTime.Now
            };

            _context.GuardCodes.Add(guardCode);
            await _context.SaveChangesAsync();

            TempData["NewCode"] = newCode;

            return RedirectToAction("Dashboard");
        }
        public async Task<IActionResult> Overview()
{
    var adminId = HttpContext.Session.GetInt32("AdminId");
    if (adminId == null)
    {
        return RedirectToAction("AdminLogin", "Account");
    }

    ViewBag.CurrentlyWaiting = await _context.Queues.CountAsync(q => q.Status == "Waiting");
    ViewBag.CurrentlyBoarding = await _context.Queues.CountAsync(q => q.Status == "Boarding");
    ViewBag.TotalCompleted = await _context.Queues.CountAsync(q => q.Status == "Completed");
    ViewBag.TotalCancelled = await _context.Queues.CountAsync(q => q.Status == "Cancelled");
    ViewBag.TotalExpired = await _context.Queues.CountAsync(q => q.Status == "Expired");

    return View();
}

public async Task<IActionResult> LiftBreakdown()
{
    var adminId = HttpContext.Session.GetInt32("AdminId");
    if (adminId == null)
    {
        return RedirectToAction("AdminLogin", "Account");
    }

    var lifts = await _context.Lifts.ToListAsync();
    var liftStats = new List<object>();

    foreach (var lift in lifts)
    {
        int waiting = await _context.Queues.CountAsync(q => q.LiftId == lift.LiftId && q.Status == "Waiting");
        int boarding = await _context.Queues.CountAsync(q => q.LiftId == lift.LiftId && q.Status == "Boarding");

        liftStats.Add(new
        {
            LiftName = lift.Name,
            Waiting = waiting,
            Boarding = boarding
        });
    }

    ViewBag.LiftStats = liftStats;
    return View();
}

public async Task<IActionResult> History()
{
    var adminId = HttpContext.Session.GetInt32("AdminId");
    if (adminId == null)
    {
        return RedirectToAction("AdminLogin", "Account");
    }

    var fullHistory = await _context.Queues
        .Include(q => q.Student)
        .Include(q => q.Lift)
        .OrderByDescending(q => q.JoinedAt)
        .ToListAsync();

    return View(fullHistory);
}
        public async Task<IActionResult> ExportHistoryPdf()
        {
            var adminId = HttpContext.Session.GetInt32("AdminId");
            if (adminId == null)
            {
                return RedirectToAction("AdminLogin", "Account");
            }

            var history = await _context.Queues
                .Include(q => q.Student)
                .Include(q => q.Lift)
                .OrderByDescending(q => q.JoinedAt)
                .ToListAsync();

            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            var document = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);
                    page.Header().Text("Smart Lift Queue - Full History Report")
                        .FontSize(16).Bold();

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn(2);
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("ID").Bold();
                            header.Cell().Text("Student").Bold();
                            header.Cell().Text("Floor").Bold();
                            header.Cell().Text("Lift").Bold();
                            header.Cell().Text("Status").Bold();
                            header.Cell().Text("Joined At").Bold();
                        });

                        foreach (var item in history)
                        {
                            table.Cell().Text(item.QueueId.ToString());
                            table.Cell().Text(item.Student.FullName);
                            table.Cell().Text(item.DestinationFloor.ToString());
                            table.Cell().Text(item.Lift.Name);
                            table.Cell().Text(item.Status);
                            table.Cell().Text(item.JoinedAt.ToString());
                        }
                    });
                });
            });

            var pdfBytes = document.GeneratePdf();
            return File(pdfBytes, "application/pdf", "QueueHistory.pdf");
        }
    }
}