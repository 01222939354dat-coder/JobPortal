using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JobPortal.Data;
using JobPortal.Models.Entities;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CategoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==================== UC05: QUẢN LÝ NGÀNH NGHỀ (M14) ====================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            // Đếm số tin tuyển dụng đang sử dụng từng ngành nghề (kể cả đã xóa mềm)
            ViewBag.JobCounts = await _context.Jobs
                .IgnoreQueryFilters()
                .GroupBy(j => j.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

            return View(categories);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Tên ngành nghề không được để trống!";
                return RedirectToAction(nameof(Index));
            }

            var trimmedName = name.Trim();
            var exists = await _context.Categories
                .AnyAsync(c => c.Name.ToLower() == trimmedName.ToLower());

            if (exists)
            {
                TempData["Error"] = $"Ngành nghề \"{trimmedName}\" đã tồn tại!";
                return RedirectToAction(nameof(Index));
            }

            _context.Categories.Add(new Category { Name = trimmedName });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm ngành nghề thành công!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Không tìm thấy ngành nghề cần cập nhật!";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Tên ngành nghề không được để trống!";
                return RedirectToAction(nameof(Index));
            }

            var trimmedName = name.Trim();
            var exists = await _context.Categories
                .AnyAsync(c => c.Id != id && c.Name.ToLower() == trimmedName.ToLower());

            if (exists)
            {
                TempData["Error"] = $"Tên ngành nghề \"{trimmedName}\" đã tồn tại!";
                return RedirectToAction(nameof(Index));
            }

            category.Name = trimmedName;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật ngành nghề thành công!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Không tìm thấy ngành nghề cần xóa!";
                return RedirectToAction(nameof(Index));
            }

            // Ràng buộc UC05: Không xóa được danh mục đang có tin tuyển dụng sử dụng
            var inUseCount = await _context.Jobs
                .IgnoreQueryFilters()
                .CountAsync(j => j.CategoryId == id);

            if (inUseCount > 0)
            {
                TempData["Error"] = $"Không thể xóa ngành nghề \"{category.Name}\" vì đang có {inUseCount} tin tuyển dụng sử dụng!";
                return RedirectToAction(nameof(Index));
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Xóa ngành nghề thành công!";
            return RedirectToAction(nameof(Index));
        }
    }
}