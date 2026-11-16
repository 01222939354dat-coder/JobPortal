using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JobPortal.Data;
using JobPortal.Models.Entities;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class LocationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LocationController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var locations = await _context.Locations
                .AsNoTracking()
                .OrderBy(l => l.Name)
                .ToListAsync();

            // Đếm số tin tuyển dụng (kể cả đã xóa mềm) đang tham chiếu tới từng địa điểm (UC05)
            ViewBag.JobCounts = await _context.Jobs
                .IgnoreQueryFilters()
                .GroupBy(j => j.LocationId)
                .Select(g => new { LocationId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.LocationId, x => x.Count);

            return View(locations);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Tên địa điểm không được để trống!";
                return RedirectToAction(nameof(Index));
            }

            var trimmedName = name.Trim();
            var exists = await _context.Locations
                .AnyAsync(l => l.Name.ToLower() == trimmedName.ToLower());

            if (exists)
            {
                TempData["Error"] = $"Địa điểm \"{trimmedName}\" đã tồn tại!";
                return RedirectToAction(nameof(Index));
            }

            var location = new Location { Name = trimmedName };
            _context.Locations.Add(location);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm địa điểm thành công!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name)
        {
            var location = await _context.Locations.FindAsync(id);
            if (location == null)
            {
                TempData["Error"] = "Không tìm thấy địa điểm cần cập nhật!";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Tên địa điểm không được để trống!";
                return RedirectToAction(nameof(Index));
            }

            var trimmedName = name.Trim();
            var exists = await _context.Locations
                .AnyAsync(l => l.Id != id && l.Name.ToLower() == trimmedName.ToLower());

            if (exists)
            {
                TempData["Error"] = $"Tên địa điểm \"{trimmedName}\" đã tồn tại!";
                return RedirectToAction(nameof(Index));
            }

            location.Name = trimmedName;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật địa điểm thành công!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var location = await _context.Locations.FindAsync(id);
            if (location == null)
            {
                TempData["Error"] = "Không tìm thấy địa điểm cần xóa!";
                return RedirectToAction(nameof(Index));
            }

            // Ràng buộc UC05: Không xóa được danh mục đang có tin tuyển dụng sử dụng
            var inUseCount = await _context.Jobs
                .IgnoreQueryFilters()
                .CountAsync(j => j.LocationId == id);

            if (inUseCount > 0)
            {
                TempData["Error"] = $"Không thể xóa địa điểm \"{location.Name}\" vì đang có {inUseCount} tin tuyển dụng sử dụng!";
                return RedirectToAction(nameof(Index));
            }

            _context.Locations.Remove(location);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Xóa địa điểm thành công!";
            return RedirectToAction(nameof(Index));
        }
    }
}