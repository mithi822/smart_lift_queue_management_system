using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLiftQueueSystem.Data;

namespace SmartLiftQueueSystem.Controllers
{
    public class LiftsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LiftsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var lifts = await _context.Lifts.ToListAsync();
            return View(lifts);
        }
        
    }
}