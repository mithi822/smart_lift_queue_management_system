using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using SmartLiftQueueSystem.Data;
using SmartLiftQueueSystem.Models;

namespace SmartLiftQueueSystem.Controllers
{
    public class QueueController : Controller
    {
        private readonly ApplicationDbContext _context;

        public QueueController(ApplicationDbContext context)
        {
            _context = context;
        }
        private async Task ExpireOldQueues()
        {
            var cutoffTime = DateTime.Now.AddMinutes(-30);

            var staleQueues = await _context.Queues
                .Where(q => q.Status == "Waiting" && q.JoinedAt < cutoffTime)
                .ToListAsync();

            foreach (var q in staleQueues)
            {
                q.Status = "Expired";
            }

            if (staleQueues.Any())
            {
                await _context.SaveChangesAsync();
            }
        }

        // GET: /Queue/Join
        public async Task<IActionResult> Join()
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var lifts = await _context.Lifts.ToListAsync();
            return View(lifts);
        }

        // POST: /Queue/Join
        [HttpPost]
        public async Task<IActionResult> Join(int destinationFloor)
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null)
            {
                return RedirectToAction("Login", "Account");
            }
            var currentTime = DateTime.Now.TimeOfDay;
            var openingTime = new TimeSpan(8, 0, 0);
            var closingTime = new TimeSpan(17, 25, 0);

            if (currentTime < openingTime || currentTime > closingTime)
            {
                TempData["Error"] = "Queue joining is only available between 8:00 AM and 5:25 PM.";
                return RedirectToAction("Dashboard");
            }
            await ExpireOldQueues();
            // Check if the student already has an active queue entry
            bool alreadyInQueue = await _context.Queues
                .AnyAsync(q => q.StudentId == studentId.Value && (q.Status == "Waiting" || q.Status == "Boarding"));

            if (alreadyInQueue)
            {
                TempData["Error"] = "You already have an active queue. Please cancel it first or wait until it completes.";
                return RedirectToAction("Dashboard");
            }

            // Find all active lifts that serve the destination floor
            var activeLifts = await _context.Lifts
                .Where(l => l.IsActive)
                .ToListAsync();

            var candidateLifts = activeLifts
                .Where(l => l.FloorsServed.Split(',').Contains(destinationFloor.ToString()))
                .ToList();

            if (!candidateLifts.Any())
            {
                TempData["Error"] = "No active lift currently serves this floor. Please try again later.";
                return RedirectToAction("Dashboard");
            }

            // Pick the lift with the shortest current waiting queue
            int bestLiftId = 0;
            int shortestQueue = int.MaxValue;

            foreach (var lift in candidateLifts)
            {
                int queueCount = await _context.Queues
                    .CountAsync(q => q.LiftId == lift.LiftId && q.Status == "Waiting");

                if (queueCount < shortestQueue)
                {
                    shortestQueue = queueCount;
                    bestLiftId = lift.LiftId;
                }
            }

            // Create the queue entry
            var queueEntry = new Queue
            {
                StudentId = studentId.Value,
                DestinationFloor = destinationFloor,
                LiftId = bestLiftId,
                Status = "Waiting",
                JoinedAt = DateTime.Now
            };

            _context.Queues.Add(queueEntry);
            await _context.SaveChangesAsync();

            return RedirectToAction("Dashboard");
        }

        // GET: /Queue/MyQueue
        public async Task<IActionResult> MyQueue()
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            await ExpireOldQueues();

            // ... rest stays the same

            // Get the student's current active queue entry
            var myQueue = await _context.Queues
                .Include(q => q.Lift)
                .Where(q => q.StudentId == studentId.Value && (q.Status == "Waiting" || q.Status == "Boarding"))
                .OrderByDescending(q => q.JoinedAt)
                .FirstOrDefaultAsync();

            if (myQueue == null)
            {
                // Check the student's most recent queue entry (any status) for an accurate message
                var lastEntry = await _context.Queues
                    .Where(q => q.StudentId == studentId.Value)
                    .OrderByDescending(q => q.JoinedAt)
                    .FirstOrDefaultAsync();

                if (lastEntry != null)
                {
                    switch (lastEntry.Status)
                    {
                        case "Completed":
                            TempData["Message"] = "Your last trip was completed successfully!";
                            break;
                        case "Expired":
                            TempData["Message"] = "Your last queue entry expired (no action taken in time). You can join a new queue below.";
                            break;
                        case "Cancelled":
                            TempData["Message"] = "Your last queue was cancelled. You can join a new queue below.";
                            break;
                    }
                }

                return RedirectToAction("Join");
            }

            // Calculate position: how many people are ahead in the SAME lift's queue, joined earlier
            int position = await _context.Queues
                .CountAsync(q => q.LiftId == myQueue.LiftId
                               && q.Status == "Waiting"
                               && q.JoinedAt < myQueue.JoinedAt);

            position += 1; // include the student themself as position 1 if no one is ahead

            // Estimated wait time: 2 minutes per person ahead
            int estimatedMinutes = (position - 1) * 2;

            ViewBag.QueueId = myQueue.QueueId;
            ViewBag.DestinationFloor = myQueue.DestinationFloor;
            ViewBag.LiftName = myQueue.Lift.Name;
            ViewBag.Position = position;
            ViewBag.EstimatedMinutes = estimatedMinutes;
            ViewBag.Status = myQueue.Status;

            return View();
        }
        // POST: /Queue/Cancel
        [HttpPost]
        public async Task<IActionResult> Cancel(int queueId)
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var queueEntry = await _context.Queues
                .FirstOrDefaultAsync(q => q.QueueId == queueId && q.StudentId == studentId.Value);

            if (queueEntry != null && queueEntry.Status == "Waiting")
            {
                queueEntry.Status = "Cancelled";
                await _context.SaveChangesAsync();
                
            }

            return RedirectToAction("Dashboard");
        }
        // GET: /Queue/History
        public async Task<IActionResult> History()
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var history = await _context.Queues
                .Include(q => q.Lift)
                .Where(q => q.StudentId == studentId.Value)
                .OrderByDescending(q => q.JoinedAt)
                .ToListAsync();

            return View(history);
        }
        public async Task<IActionResult> Dashboard()
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            await ExpireOldQueues();

            // Check for an active queue entry (Waiting or Boarding)
            var myQueue = await _context.Queues
                .Include(q => q.Lift)
                .Where(q => q.StudentId == studentId.Value && (q.Status == "Waiting" || q.Status == "Boarding"))
                .OrderByDescending(q => q.JoinedAt)
                .FirstOrDefaultAsync();

            if (myQueue != null)
            {
                // Student has an active queue - show status
                int position = await _context.Queues
                    .CountAsync(q => q.LiftId == myQueue.LiftId
                                   && q.Status == "Waiting"
                                   && q.JoinedAt < myQueue.JoinedAt);
                position += 1;

                int estimatedMinutes = (position - 1) * 2;

                ViewBag.HasActiveQueue = true;
                ViewBag.QueueId = myQueue.QueueId;
                ViewBag.DestinationFloor = myQueue.DestinationFloor;
                ViewBag.LiftName = myQueue.Lift.Name;
                ViewBag.Position = position;
                ViewBag.EstimatedMinutes = estimatedMinutes;
                ViewBag.Status = myQueue.Status;
            }
            else
            {
                // No active queue - show join form + lift status
                ViewBag.HasActiveQueue = false;

                // Check last entry for a status message (Completed/Expired/Cancelled)
                var lastEntry = await _context.Queues
                    .Where(q => q.StudentId == studentId.Value)
                    .OrderByDescending(q => q.JoinedAt)
                    .FirstOrDefaultAsync();

                if (lastEntry != null)
                {
                    switch (lastEntry.Status)
                    {
                        case "Completed":
                            ViewBag.LastMessage = "Your last trip was completed successfully!";
                            break;
                        case "Expired":
                            ViewBag.LastMessage = "Your last queue entry expired (no action taken in time).";
                            break;
                        case "Cancelled":
                            ViewBag.LastMessage = "Your last queue was cancelled.";
                            break;
                    }
                }
            }

      

            var lifts = await _context.Lifts.ToListAsync();
            return View(lifts);
        }
        public async Task<IActionResult> NowBoarding()
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var nowBoarding = await _context.Queues
                .Include(q => q.Lift)
                .Include(q => q.Student)
                .Where(q => q.Status == "Boarding")
                .ToListAsync();

            return View(nowBoarding);
        }
        public async Task<IActionResult> ExportHistoryPdf()
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var history = await _context.Queues
                .Include(q => q.Lift)
                .Where(q => q.StudentId == studentId.Value)
                .OrderByDescending(q => q.JoinedAt)
                .ToListAsync();

            var studentName = HttpContext.Session.GetString("StudentName");

            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            var document = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);
                    page.Header().Text($"Queue History - {studentName}")
                        .FontSize(16).Bold();

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Queue ID").Bold();
                            header.Cell().Text("Floor").Bold();
                            header.Cell().Text("Lift").Bold();
                            header.Cell().Text("Status").Bold();
                            header.Cell().Text("Joined At").Bold();
                        });

                        foreach (var item in history)
                        {
                            table.Cell().Text(item.QueueId.ToString());
                            table.Cell().Text(item.DestinationFloor.ToString());
                            table.Cell().Text(item.Lift.Name);
                            table.Cell().Text(item.Status);
                            table.Cell().Text(item.JoinedAt.ToString());
                        }
                    });
                });
            });

            var pdfBytes = document.GeneratePdf();
            return File(pdfBytes, "application/pdf", "MyQueueHistory.pdf");
        }
    }
}