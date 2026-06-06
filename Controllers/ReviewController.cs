using CourseManagementSystem.Models;
using CourseManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagementSystem.Controllers
{
    [Authorize(Roles = "Student")]
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly UserManager<ApplicationUser> userManager;

        public ReviewController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            this.context = context;
            this.userManager = userManager;
        }

        // ==========================================================================
        // 1. شاشة إضافة تقييم جديد (GET)
        // ==========================================================================
        [HttpGet]
        public async Task<IActionResult> Create(int courseId)
        {
            var course = await context.Courses
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
            {
                return NotFound();
            }

            var userId = userManager.GetUserId(User);

            bool enrolled = await context.Enrollments
                .AnyAsync(e =>
                    e.CourseId == courseId &&
                    e.StudentId == userId);

            if (!enrolled)
            {
                return Forbid();
            }

            bool reviewExists = await context.Reviews
                .AnyAsync(r =>
                    r.CourseId == courseId &&
                    r.StudentId == userId);

            if (reviewExists)
            {
                TempData["Warning"] = "You already reviewed this course.";

                // 🔥 تعديل: تمت إزالة حرف الـ s ليصبح التوجيه إلى Course المفرد
                return RedirectToAction(
                    "Details",
                    "Course",
                    new { id = courseId });
            }

            ReviewVM vm = new()
            {
                CourseId = courseId
            };

            return View(vm);
        }

        // ==========================================================================
        // 2. استقبال وحفظ التقييم (POST)
        // ==========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewVM vm)
        {
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            var userId = userManager.GetUserId(User);

            bool enrolled = await context.Enrollments
                .AnyAsync(e =>
                    e.CourseId == vm.CourseId &&
                    e.StudentId == userId);

            if (!enrolled)
            {
                return Forbid();
            }

            bool reviewExists = await context.Reviews
                .AnyAsync(r =>
                    r.CourseId == vm.CourseId &&
                    r.StudentId == userId);

            if (reviewExists)
            {
                TempData["Warning"] = "You already reviewed this course.";

                return RedirectToAction(
                    "Details",
                    "Course",
                    new { id = vm.CourseId });
            }

            Review review = new()
            {
                CourseId = vm.CourseId,
                StudentId = userId,
                Comment = vm.Comment,
                Rate = vm.Rating,
                CreatedAt = DateTime.Now
            };
            // 1. حفظ المراجعة الجديدة
            context.Reviews.Add(review);
            await context.SaveChangesAsync();

            // 2. تحديث بيانات الكورس (إعادة الحساب)
            var course = await context.Courses
                .Include(c => c.Reviews) // لازم نعمل Include للـ Reviews عشان يحسبهم صح
                .FirstOrDefaultAsync(c => c.Id == vm.CourseId);

            if (course != null)
            {
                // تحديث عدد التقييمات
                course.ReviewsCount = course.Reviews.Count;

                // تحديث متوسط التقييم (بنتأكد إنه مش null وبنحسب المتوسط)
                course.AverageRating = course.Reviews.Any()
                    ? Math.Round(course.Reviews.Average(r => (double)r.Rate), 1)
                    : 0;

                await context.SaveChangesAsync();
            }

            TempData["Success"] = "Review added successfully.";
            return RedirectToAction("Details", "Course", new { id = vm.CourseId });
        }

        // ==========================================================================
        // 3. عرض تقييمات الطالب الحالي (MyReviews)
        // ==========================================================================
        public async Task<IActionResult> MyReviews()
        {
            var userId = userManager.GetUserId(User);

            var reviews = await context.Reviews
                .Include(r => r.Course)
                .Where(r => r.StudentId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reviews);
        }

        // ==========================================================================
        // 4. حذف التقييم (Delete)
        // ==========================================================================
        public async Task<IActionResult> Delete(int id)
        {
            var userId = userManager.GetUserId(User);

            var review = await context.Reviews
                .FirstOrDefaultAsync(r => r.Id == id);

            if (review == null)
            {
                return NotFound();
            }

            if (review.StudentId != userId)
            {
                return Forbid();
            }

            context.Reviews.Remove(review);
            await context.SaveChangesAsync();

            TempData["Success"] = "Review deleted successfully.";

            return RedirectToAction(nameof(MyReviews));
        }
    }
}