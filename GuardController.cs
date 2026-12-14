using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLiftQueueSystem.Data;

namespace SmartLiftQueueSystem.Controllers
{
    public class GuardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GuardController(ApplicationDbContext context)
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
        public async Task<IActionResult> Dashboard()
        {
            var guardId = HttpContext.Session.GetInt32("GuardId");
            if (guardId == null)
            {
                return RedirectToAction("GuardLogin", "Account");
            }
            await ExpireOldQueues();
            ViewBag.GuardName = HttpContext.Session.GetString("GuardName");

            var waitingQueues = await _context.Queues
                .Include(q => q.Student)
                .Include(q => q.Lift)
                .Where(q => q.Status == "Waiting" || q.Status == "Boarding")
                .OrderBy(q => q.JoinedAt)
                .ToListAsync();

            return View(waitingQueues);
        }
        [HttpPost]
        public async Task<IActionResult> StartBoarding(int queueId)
        {
            var guardId = HttpContext.Session.GetInt32("GuardId");
            if (guardId == null)
            {
                return RedirectToAction("GuardLogin", "Account");
            }

            var queueEntry = await _context.Queues.FindAsync(queueId);
            if (queueEntry != null && queueEntry.Status == "Waiting")
            {
                queueEntry.Status = "Boarding";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> CompleteBoarding(int queueId)
        {
            var guardId = HttpContext.Session.GetInt32("GuardId");
            if (guardId == null)
            {
                return RedirectToAction("GuardLogin", "Account");
            }

            var queueEntry = await _context.Queues.FindAsync(queueId);
            if (queueEntry != null && queueEntry.Status == "Boarding")
            {
                queueEntry.Status = "Completed";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> SkipQueue(int queueId)
        {
            var guardId = HttpContext.Session.GetInt32("GuardId");
            if (guardId == null)
            {
                return RedirectToAction("GuardLogin", "Account");
            }

            var queueEntry = await _context.Queues.FindAsync(queueId);
            if (queueEntry != null && queueEntry.Status == "Waiting")
            {
                queueEntry.Status = "Expired";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard");
        }
    }
}