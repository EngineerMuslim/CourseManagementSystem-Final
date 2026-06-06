using CourseManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagementSystem.Controllers
{
    public class EnrollmentController : Controller
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly ApplicationDbContext context;

        public EnrollmentController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            this.userManager = userManager;
            this.context = context;
        }

        // ==========================================================================
        // 1. تسجيل الطالب في كورس جديد (Enroll) مع التحقق الصارم منعاً للتكرار
        // ==========================================================================
        [Authorize(Roles = "Student, Admin")]
        public async Task<IActionResult> Enroll(int courseId)
        {
            // التأكد من أن الكورس مطلوب التسجيل فيه موجود فعلياً في قاعدة البيانات
            var course = await context.Courses
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
            {
                return NotFound();
            }

            // جلب الـ ID الخاص بالطالب الحالي المُسجل دخوله
            var userId = userManager.GetUserId(User);

            // الحماية الأمنية: منع الطالب من التسجيل المزدوج (Double Enrollment) في نفس الكورس
            bool alreadyEnrolled =
                await context.Enrollments
                .AnyAsync(e =>
                    e.CourseId == courseId &&
                    e.StudentId == userId);

            if (alreadyEnrolled)
            {
                TempData["Warning"] = "You are already enrolled in this course.";

                return RedirectToAction(
                    "Details",
                    "Course",
                    new { id = courseId });
            }

            // إنشاء كائن التسجيل الجديد وإسناد القيم الابتدائية لنسبة الإنجاز
            Enrollment enrollment = new()
            {
                CourseId = courseId,
                StudentId = userId,
                ProgressPercentage = 0,
                IsCompleted = false
            };

            context.Enrollments.Add(enrollment);
            await context.SaveChangesAsync();

            TempData["Success"] = "Course enrolled successfully.";

            // التوجيه إلى شاشة الكورسات الخاصة بالطالب بعد نجاح العملية
            return RedirectToAction(nameof(MyCourses));
        }

        // ==========================================================================
        // 2. عرض قائمة الكورسات التي اشترك فيها الطالب الحالي (My Courses)
        // ==========================================================================
        [Authorize(Roles = "Student, Admin")]
        public async Task<IActionResult> MyCourses()
        {
            // جلب الهوية الرقمية للطالب الحالي
            var userId = userManager.GetUserId(User);

            // جلب طلبات الاشتراك الخاصة بالطالب مع عمل جلب متلازم (Include) لبيانات الكورس المرتبطة بها
            var enrollments = await context.Enrollments
                .Include(e => e.Course)
                .Where(e => e.StudentId == userId)
                .ToListAsync();

            return View(enrollments);
        }
    }
}