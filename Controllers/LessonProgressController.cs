using CourseManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
// 🔥 التصليح الأول: إضافة الـ Namespace ده ضروري جداً عشان الـ Async Methods تشتغل
using Microsoft.EntityFrameworkCore;

namespace CourseManagementSystem.Controllers
{
    [Authorize(Roles = "Student")]
    public class LessonProgressController : Controller
    {
        // 🔥 التصليح الثاني: توحيد أسماء المتغيرات لتطابق الـ Files القديمة عندك (بدون شرطة سفلية)
        private readonly ApplicationDbContext context;
        private readonly UserManager<ApplicationUser> userManager;

        public LessonProgressController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            this.context = context;
            this.userManager = userManager;
        }

        // ==========================================================================
        // 1. تدوير حالة الدرس: تحديث حالة اكتمال الدرس وحساب النسبة المئوية تلقائياً
        // ==========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleComplete(int lessonId, int courseId)
        {
            var userId = userManager.GetUserId(User);

            // 1. الحماية الأمنية: التأكد أن الطالب مسجل في هذا الكورس أصلاً 
            var enrollment = await context.Enrollments
                .FirstOrDefaultAsync(e => e.CourseId == courseId && e.StudentId == userId);

            if (enrollment == null)
            {
                return Forbid();
            }

            // 2. البحث هل الدرس ده تم تعليمه كمكتمل قبل كده ولا لأ
            // 💡 ملاحظة هندسية: تأكدي أن اسم الجدول في الـ DbContext هو LessonProgresses
            var progress = await context.LessonProgresses
                .FirstOrDefaultAsync(p => p.LessonId == lessonId && p.StudentId == userId);

            if (progress == null)
            {
                // إذا لم يكن مكتمل، نقوم بإضافته في قاعدة البيانات
                var newProgress = new LessonProgress
                {
                    LessonId = lessonId,
                    StudentId = userId,
                    IsCompleted = true,
                    WatchedAt = DateTime.Now
                };
                context.LessonProgresses.Add(newProgress);
            }
            else
            {
                // إذا ضغط عليه مرة أخرى، نقوم بإزالته (تراجع عن الاكتمال)
                context.LessonProgresses.Remove(progress);
            }

            await context.SaveChangesAsync();

            // ==========================================================================
            // حساب النسبة المئوية الكلية للكورس وتحديث الـ Enrollment
            // ==========================================================================

            // جلب إجمالي عدد الدروس الموجودة في الكورس بالكامل
            var totalLessonsCount = await context.Lessons
                .CountAsync(l => l.Section.CourseId == courseId);

            if (totalLessonsCount > 0)
            {
                // جلب عدد الدروس التي أنجزها الطالب في هذا الكورس فعلياً
                var completedLessonsCount = await context.LessonProgresses
                    .CountAsync(p => p.StudentId == userId && p.Lesson.Section.CourseId == courseId);

                // حساب النسبة المئوية الحسابية
                double percentage = ((double)completedLessonsCount / totalLessonsCount) * 100;

                // تحديث بيانات الـ Enrollment
                enrollment.ProgressPercentage = (int)Math.Round(percentage);
                enrollment.IsCompleted = enrollment.ProgressPercentage == 100;

                context.Enrollments.Update(enrollment);
                await context.SaveChangesAsync();
            }

            TempData["Success"] = "Progress updated successfully!";

            // إعادت الطالب إلى شاشة عرض محتوى الكورس المفتوح
            return RedirectToAction("Watch", "Course", new { id = courseId, currentLessonId = lessonId });
        }
    }
}