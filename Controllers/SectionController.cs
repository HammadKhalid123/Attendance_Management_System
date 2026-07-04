using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AttendanceManagementSystem.Models;

namespace AttendanceManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SectionController : Controller
    {
        private readonly AppDbContext _context;

        public SectionController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Section
        [HttpGet]
        public IActionResult GetByBatch(int batchId)
        {
            try
            {
                Console.WriteLine("GetByBatch called with batchId: " + batchId);
                var sections = _context.Sections
                    .Where(s => s.BatchId == batchId)  // Removed IsActive filter
                    .Select(s => new
                    {
                        sectionId = s.SectionId,
                        sectionName = s.SectionName
                    }).ToList();

                Console.WriteLine("Found " + sections.Count + " sections for batch " + batchId);
                return Json(sections);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error in GetByBatch: " + ex.Message);
                return StatusCode(500, "Internal server error");
            }
        }

        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.Sections.Include(s => s.Batch);
            return View(await appDbContext.ToListAsync());
        }

        // GET: Section/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var section = await _context.Sections
                .Include(s => s.Batch)
                .FirstOrDefaultAsync(m => m.SectionId == id);
            if (section == null)
            {
                return NotFound();
            }

            return View(section);
        }

        // GET: Section/Create
        public IActionResult Create()
        {
            ViewData["BatchId"] = new SelectList(_context.Batches, "BatchId", "BatchName");
            return View();
        }

        // POST: Section/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("SectionId,SectionName,BatchId")] Section section)
        {
            if (ModelState.IsValid)
            {
                section.CreatedAt = DateTime.Now;

                try
                {
                    _context.Add(section);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Section created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    // Agar database-level error aaye (jaise length ya duplicate), user ko friendly message dikhayen
                    ModelState.AddModelError(string.Empty, "Section create nahi ho saki. Name ki length ya duplicate check karein.");
                }
            }

            ViewData["BatchId"] = new SelectList(_context.Batches, "BatchId", "BatchName", section.BatchId);
            return View(section);
        }

        // GET: Section/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var section = await _context.Sections.FindAsync(id);
            if (section == null)
            {
                return NotFound();
            }
            ViewData["BatchId"] = new SelectList(_context.Batches, "BatchId", "BatchName", section.BatchId);
            return View(section);
        }

        // POST: Section/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("SectionId,SectionName,BatchId")] Section section)
        {
            if (id != section.SectionId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewData["BatchId"] = new SelectList(_context.Batches, "BatchId", "BatchName", section.BatchId);
                return View(section);
            }

            var existingSection = await _context.Sections.FirstOrDefaultAsync(s => s.SectionId == id);
            if (existingSection == null)
            {
                return NotFound();
            }

            existingSection.SectionName = section.SectionName;
            existingSection.BatchId = section.BatchId;

            try
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Section updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SectionExists(section.SectionId))
                {
                    return NotFound();
                }

                throw;
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Section update nahi ho saki. Name ki length ya duplicate check karein.");
                ViewData["BatchId"] = new SelectList(_context.Batches, "BatchId", "BatchName", section.BatchId);
                return View(section);
            }
        }

        // GET: Section/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var section = await _context.Sections
                .Include(s => s.Batch)
                .FirstOrDefaultAsync(m => m.SectionId == id);
            if (section == null)
            {
                return NotFound();
            }

            return View(section);
        }

        // POST: Section/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var section = await _context.Sections.FindAsync(id);
            if (section != null)
            {
                _context.Sections.Remove(section);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Section deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Section not found.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool SectionExists(int id)
        {
            return _context.Sections.Any(e => e.SectionId == id);
        }
    }
}
