using CourseManagementSystem.Models;
using CourseManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CourseManagementSystem.Controllers
{
    // تأمين الكنترولر ليكون خاص بالمدرس أو المسؤول عن إدارة المحتوى
    [Authorize(Roles = "Instructor,Admin")]
    public class LessonController : Controller
    {
        private readonly ApplicationDbContext context;

        public LessonController(ApplicationDbContext context)
        {
            this.context = context;
        }

        // Helper Method للتحقق من الملكية لتقليل التكرار
        private async Task<bool> IsAuthorized(int sectionId)
        {
            var section = await context.Sections
                .Include(s => s.Course)
                .FirstOrDefaultAsync(s => s.Id == sectionId);

            if (section == null) return false;

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            return isAdmin || section.Course?.InstructorId == currentUserId;
        }


        // ==========================================================================
        // 1. عرض جميع دروس سيكشن معين (Index)
        // ==========================================================================
        public async Task<IActionResult> Index(int sectionId)
        {
            if (!await IsAuthorized(sectionId)) return Forbid();

            ViewBag.SectionId = sectionId;
            var lessons = await context.Lessons.Where(l => l.SectionId == sectionId).ToListAsync();
            return View(lessons);
        }

        // ==========================================================================
        // 2. شاشة إنشاء درس جديد - GET
        // ==========================================================================
        [HttpGet]
        public async Task<IActionResult> Create(int sectionId)
        {
            if (!await IsAuthorized(sectionId)) return Forbid();

            LessonViewModel vm = new() { SectionId = sectionId };
            return View(vm);
        }

        // ==========================================================================
        // 3. استقبال بيانات الدرس الجديد وحفظها - POST
        // ==========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LessonViewModel vm)
        {
            if (!await IsAuthorized(vm.SectionId)) return Forbid();

            if (!ModelState.IsValid) return View(vm);

            Lesson lesson = new()
            {
                Title = vm.Title,
                VideoUrl = vm.VideoUrl,
                IsFreePreview = vm.IsFreePreview,
                SectionId = vm.SectionId
            };

            context.Lessons.Add(lesson);
            await context.SaveChangesAsync();

            TempData["Success"] = "Lesson created successfully.";
            return RedirectToAction(nameof(Index), new { sectionId = vm.SectionId });
        }

        // ==========================================================================
        // 4. شاشة تعديل درس حالي - GET
        // ==========================================================================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var lesson = await context.Lessons.Include(l => l.Section).ThenInclude(s => s.Course).FirstOrDefaultAsync(l => l.Id == id);
            if (lesson == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin && lesson.Section.Course?.InstructorId != currentUserId) return Forbid();

            LessonViewModel vm = new()
            {
                Id = lesson.Id,
                Title = lesson.Title,
                VideoUrl = lesson.VideoUrl,
                IsFreePreview = lesson.IsFreePreview,
                SectionId = lesson.SectionId
            };

            return View(vm);
        }

        // ==========================================================================
        // 5. استقبال وحفظ التعديلات - POST
        // ==========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(LessonViewModel vm)
        {
            var lesson = await context.Lessons.Include(l => l.Section).ThenInclude(s => s.Course).FirstOrDefaultAsync(l => l.Id == vm.Id);
            if (lesson == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin && lesson.Section.Course?.InstructorId != currentUserId) return Forbid();

            if (!ModelState.IsValid) return View(vm);

            lesson.Title = vm.Title;
            lesson.VideoUrl = vm.VideoUrl;
            lesson.IsFreePreview = vm.IsFreePreview;

            context.Lessons.Update(lesson);
            await context.SaveChangesAsync();

            TempData["Success"] = "Lesson updated successfully.";
            return RedirectToAction(nameof(Index), new { sectionId = lesson.SectionId });
        }

        // ==========================================================================
        // 6. شاشة تأكيد حذف الدرس - GET
        // ==========================================================================
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var lesson = await context.Lessons.Include(l => l.Section).ThenInclude(s => s.Course).FirstOrDefaultAsync(l => l.Id == id);
            if (lesson == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin && lesson.Section.Course?.InstructorId != currentUserId) return Forbid();

            return View(lesson);
        }

        // ==========================================================================
        // 7. تنفيذ حذف الدرس فعلياً من قاعدة البيانات - POST
        // ==========================================================================
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lesson = await context.Lessons.Include(l => l.Section).ThenInclude(s => s.Course).FirstOrDefaultAsync(l => l.Id == id);
            if (lesson == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            if (!isAdmin && lesson.Section.Course?.InstructorId != currentUserId) return Forbid();

            int savedSectionId = lesson.SectionId;

            context.Lessons.Remove(lesson);
            await context.SaveChangesAsync();

            TempData["Success"] = "Lesson deleted successfully.";

            return RedirectToAction(nameof(Index), new { sectionId = savedSectionId });
        }
    }
}