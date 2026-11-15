
using Microsoft.AspNetCore.Mvc;
using System.IO;
using VPSyncReviewServer.Data;
using VPSyncReviewServer.Models;

namespace VPSyncReviewServer.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ReviewsController> _logger;

        public ReviewsController(
            ApplicationDbContext context,
            IConfiguration configuration,
            ILogger<ReviewsController> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        // 1. 전체 Review 조회 (GET)
        [HttpGet]
        public List<Review> GetReviews()
        {
            return _context.Reviews
                .OrderByDescending(item => item.CreatedAt)
                .ToList();
        }

        // 2. 특정 Review 조회 (GET)
        [HttpGet("{id:int}")]
        public ActionResult<Review> GetReview(int id)
        {
            Review? review = _context.Reviews
                .FirstOrDefault(item => item.Id == id);

            if (review == null)
                return NotFound();

            return Ok(review);
        }

        // 3. 새로운 Review 저장 (POST)
        [HttpPost]
        public bool AddReview([FromBody] Review review)
        {
            review.Id = 0;
            review.CreatedAt = DateTime.UtcNow;
            review.ScreenshotFileName = null;

            _context.Reviews.Add(review);

            string? destinationPath = null;
            bool copyAttempted = false;

            using var transaction =
                _context.Database.BeginTransaction();

            try
            {
                // ① SQL INSERT 및 ID 확보
                if (_context.SaveChanges() <= 0)
                {
                    throw new InvalidOperationException(
                        "Review INSERT 실패");
                }

                // ② ID 기반 파일명 생성
                string fileName = $"review_{review.Id}.png";

                // ③ 저장 경로 조회
                string saveDirectory =
                    _configuration["ReviewStorage:ReviewImagesDirectory"]
                    ?? throw new InvalidOperationException(
                        "ReviewImagesDirectory 설정이 없습니다.");

                string sourcePath =
                    _configuration["ReviewStorage:CaptureSourcePath"]
                    ?? throw new InvalidOperationException(
                        "CaptureSourcePath 설정이 없습니다.");

                destinationPath =
                    Path.Combine(saveDirectory, fileName);

                // ④ 원본 PNG 확인
                if (!System.IO.File.Exists(sourcePath))
                {
                    throw new FileNotFoundException(
                        "원본 스크린샷이 없습니다.",
                        sourcePath);
                }

                // ⑤ 저장 폴더 준비
                Directory.CreateDirectory(saveDirectory);

                if (System.IO.File.Exists(destinationPath))
                {
                    throw new IOException(
                        "저장 대상 파일이 이미 존재합니다.");
                }

                // ⑥ PNG 복사
                copyAttempted = true;
                System.IO.File.Copy(
                    sourcePath, destinationPath);

                // ⑦ 복사된 파일명 SQL에 기록
                review.ScreenshotFileName = fileName;
                _context.SaveChanges();

                // ⑧ 모든 작업 성공 시 확정
                transaction.Commit();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Review 저장 실패. ID: {ReviewId}",
                    review.Id);

                try
                {
                    transaction.Rollback();
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(
                        rollbackEx,
                        "Review Rollback 실패");
                }

                // 복사 과정에서 생성된 파일 정리
                if (copyAttempted && destinationPath != null)
                {
                    try
                    {
                        if (System.IO.File.Exists(destinationPath))
                        {
                            System.IO.File.Delete(destinationPath);
                        }
                    }
                    catch (Exception deleteEx)
                    {
                        _logger.LogError(
                            deleteEx,
                            "이미지 정리 실패: {Path}",
                            destinationPath);
                    }
                }

                return false;
            }
        }

        // 4. 기존 Review 수정 (PUT)
        [HttpPut]
        public bool UpdateReview([FromBody] Review review)
        {
            Review? findReview = _context.Reviews
                .FirstOrDefault(item => item.Id == review.Id);

            if (findReview == null)
                return false;

            findReview.ShotName = review.ShotName;
            findReview.DrawingData = review.DrawingData;

            _context.SaveChanges();

            return true;
        }

        // 5. 기존 Review 삭제 (DELETE)
        [HttpDelete("{id}")]
        public bool DeleteReview(int id)
        {
            Review? findReview = _context.Reviews
                .FirstOrDefault(item => item.Id == id);

            if (findReview == null)
                return false;

            _context.Reviews.Remove(findReview);
            _context.SaveChanges();

            return true;
        }

        // 6. Review 이미지 조회 (GET)
        [HttpGet("{id:int}/image")]
        public IActionResult GetReviewImage(int id)
        {
            // ① SQL에서 Review 조회
            Review? review = _context.Reviews
                .FirstOrDefault(item => item.Id == id);

            if (review == null)
                return NotFound();

            // ② 연결된 이미지 파일명 확인
            if (string.IsNullOrWhiteSpace(
                review.ScreenshotFileName))
            {
                return NotFound();
            }

            string fileName = review.ScreenshotFileName;

            // 파일명이 경로를 포함하지 않도록 검사
            if (fileName.Contains('/') ||
                fileName.Contains('\\') ||
                fileName != Path.GetFileName(fileName))
            {
                return NotFound();
            }

            // ③ 저장 디렉터리 조회
            string saveDirectory =
                _configuration["ReviewStorage:ReviewImagesDirectory"]
                ?? throw new InvalidOperationException(
                    "ReviewImagesDirectory 설정이 없습니다.");

            // ④ 이미지의 전체 경로 생성
            string imagePath =
                Path.Combine(saveDirectory, fileName);

            // ⑤ 실제 PNG 존재 확인
            if (!System.IO.File.Exists(imagePath))
            {
                return NotFound();
            }

            // ⑥ 이미지 파일을 HTTP 응답으로 반환
            return PhysicalFile(imagePath, "image/png");
        }
    }
}
