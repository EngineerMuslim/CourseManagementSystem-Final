using CourseManagementSystem.Models;

namespace CourseManagementSystem.Repository
{
    public interface ICourseRepository : IRepository<Course>
    {
        IEnumerable<Course> GetCoursesWithCategoryAndInstructor();
        IEnumerable<Course> GetCoursesByInstructor(string instructorId);
        IEnumerable<Course> SearchCourses(string? search, int? categoryId);
        //Task<string> UploadCourseImageAsync(IFormFile file, string? oldFileName = null);
        //void DeleteCourseImage(string? fileName);
        Course? GetCourseDetails(int id);
    }
    
}
