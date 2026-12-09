
using Microsoft.AspNetCore.Mvc;
using System.IO;
using VPSyncReviewServer.Data;
using VPSyncReviewServer.Models;

namespace VPSyncReviewServer.Controllers
{
    // [제공하는 HTTP 주소와 역할]
    // GET    /api/reviews             : 최신 순 전체 목록
    // GET    /api/reviews/{id}        : 한 건의 리뷰 데이터
    // POST   /api/reviews             : DB 기록 + 서버의 캡처 PNG를 새 리뷰로 보관
    // PUT    /api/reviews             : 기존 리뷰의 샷 이름·필기 문자열 수정
    // DELETE /api/reviews/{id}        : DB 리뷰 기록 삭제
    // GET    /api/reviews/{id}/image  : 해당 리뷰의 PNG 반환
    // [controller]는 클래스 이름에서 Controller를 뺀 Reviews로 치환됩니다.
    // [ApiController]는 요청 본문 바인딩·검증 등 Web API용 기본 동작을 적용합니다.
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        // 생성자로 전달받는 의존성입니다. readonly는 받은 참조를 나중에 다시 대입하지 못하게 합니다.
        // _context: DB 작업 / _configuration: 파일 경로 설정 / _logger: 실패 원인을 서버 로그에 남기기
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ReviewsController> _logger;

        // ASP.NET Core가 요청을 처리할 Controller를 만들면서 아래 객체들을 DI로 전달합니다.
        public ReviewsController(
            ApplicationDbContext context,
            IConfiguration configuration,
            ILogger<ReviewsController> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }
        /// <summary>GET /api/reviews: 저장 시간이 최근인 순서로 리뷰 목록을 반환합니다.</summary>
        // OrderByDescending으로 정렬 조건을 만들고 ToList에서 SQL 조회를 실행합니다.
        // List는 JSON 배열로 응답됩니다. 저장된 리뷰가 없으면 빈 배열이 됩니다.
        [HttpGet]
        public List<Review> GetReviews()
        {
            return _context.Reviews
                .OrderByDescending(item => item.CreatedAt)
                .ToList();
        }
        /// <summary>GET /api/reviews/{id}: 리뷰 번호로 한 건을 찾습니다.</summary>
        /// <param name="id">주소에 넣은 리뷰 번호입니다. :int는 정수에 맞는 경로를 선택하도록 합니다.</param>
        /// <returns>찾으면 200과 리뷰 JSON, 없으면 404를 반환합니다.</returns>
        [HttpGet("{id:int}")]
        public ActionResult<Review> GetReview(int id)
        {
            Review? review = _context.Reviews
                .FirstOrDefault(item => item.Id == id);

            if (review == null)
                return NotFound();

            return Ok(review);
        }
        /// <summary>POST /api/reviews: 리뷰 정보와 서버에 있는 캡처 PNG를 한 건의 기록으로 보관합니다.</summary>
        /// <param name="review">본문 JSON의 샷 이름, 필기 문자열, 샷 내부 프레임 등을 받습니다.</param>
        /// <returns>try 내부 저장이 끝나면 true, 잡아서 처리한 실패는 false를 응답 본문으로 반환합니다.</returns>
        // [저장 순서] ① DB INSERT로 ID 발급 → ② review_{ID}.png로 캡처 복사
        //             → ③ DB에 파일 이름 기록 → ④ DB 트랜잭션 확정
        // 업로드된 이미지 바이트를 받는 형태가 아니라, 설정된 원본 PNG를 서버 PC 안에서 복사합니다.
        // 정상 반환의 bool은 JSON 본문의 true/false입니다. 호출 측은 HTTP 상태와 본문 결과를 함께 확인합니다.
        [HttpPost]
        public bool AddReview([FromBody] Review review)
        {
            // [1. 새 기록의 서버 관리 값 설정]
            // 전달받은 ID로 기존 리뷰를 덮어쓰지 않고 새 번호를 발급받도록 합니다.
            // 시간·이미지 이름도 서버 기준으로 결정하며, 샷 이름·필기·Frame은 요청 값을 사용합니다.
            review.Id = 0;
            review.CreatedAt = DateTime.UtcNow;
            review.ScreenshotFileName = null;

            // 아직 INSERT를 보내지 않습니다. 이 객체를 새 엔터티로 변경 추적 목록에 등록합니다.
            _context.Reviews.Add(review);

            // 실패 시 정리할 복사 대상의 전체 경로와 복사 시도 여부를 기억합니다.
            // copyAttempted는 실제 복사 직전에만 true가 됩니다. 미리 존재하던 파일은 정리 대상으로 삼지 않습니다.
            string? destinationPath = null;
            bool copyAttempted = false;

            // [2. DB 트랜잭션 시작]
            // 두 번의 SaveChanges를 Commit 전까지 한 묶음으로 다루고, 실패하면 Rollback을 시도합니다.
            // using var는 메서드를 떠날 때 트랜잭션 자원을 정리합니다.
            // 파일 시스템은 DB 트랜잭션에 포함되지 않으므로 PNG는 catch에서 별도로 정리해야 합니다.
            // BeginTransaction은 try 바깥입니다. 여기서 발생한 예외는 아래의 false 반환 경로에 들지 않습니다.
            using var transaction =
                _context.Database.BeginTransaction();

            try
            {
                // [3. 첫 DB 저장: 리뷰 행 생성과 ID 발급]
                // 반환값은 저장한 엔터티 수이며 새 ID 자체가 아닙니다.
                // DB가 발급한 ID는 저장 후 review.Id에 채워집니다. 아직 Commit 전 상태입니다.
                if (_context.SaveChanges() <= 0)
                {
                    throw new InvalidOperationException(
                        "Review INSERT 실패");
                }
                // [4. DB 번호와 PNG를 연결할 이름 생성]
                // ID가 12라면 review_12.png입니다. 번호로 리뷰 데이터와 캡처 파일을 대응시킵니다.
                string fileName = $"review_{review.Id}.png";
                // [5. 경로 설정 읽기]
                // ReviewImagesDirectory: 리뷰별 PNG 보관 폴더
                // CaptureSourcePath: 캡처 기능이 미리 만든 원본 PNG 한 장의 전체 경로
                // 콜론은 appsettings의 중첩 키를 뜻합니다. 현재 경로는 Development 설정에 들어 있습니다.
                // 설정이 없으면 예외를 던져 아래 실패 처리로 넘어갑니다.
                string saveDirectory =
                    _configuration["ReviewStorage:ReviewImagesDirectory"]
                    ?? throw new InvalidOperationException(
                        "ReviewImagesDirectory 설정이 없습니다.");

                string sourcePath =
                    _configuration["ReviewStorage:CaptureSourcePath"]
                    ?? throw new InvalidOperationException(
                        "CaptureSourcePath 설정이 없습니다.");

                // 폴더와 파일 이름을 운영체제의 경로 규칙에 맞춰 합칩니다.
                destinationPath =
                    Path.Combine(saveDirectory, fileName);
                // [6. 복사 전 확인]
                // 원본 캡처가 없으면 이미지와 연결할 수 없으므로 저장 처리를 실패시킵니다.
                if (!System.IO.File.Exists(sourcePath))
                {
                    throw new FileNotFoundException(
                        "원본 스크린샷이 없습니다.",
                        sourcePath);
                }
                // 폴더가 없으면 만듭니다. 이미 있는 폴더에 호출해도 그대로 사용할 수 있습니다.
                Directory.CreateDirectory(saveDirectory);

                // 기존 PNG를 덮어쓰지 않도록 확인합니다.
                // 이때는 copyAttempted가 false이므로 실패 정리에서도 기존 파일을 지우지 않습니다.
                if (System.IO.File.Exists(destinationPath))
                {
                    throw new IOException(
                        "저장 대상 파일이 이미 존재합니다.");
                }
                // [7. 캡처 PNG 복사]
                // 복사 도중 일부 파일만 생긴 경우까지 정리할 수 있도록 먼저 시도 여부를 표시합니다.
                // 이 File.Copy 호출은 기존 파일 덮어쓰기를 허용하지 않습니다.
                copyAttempted = true;
                System.IO.File.Copy(
                    sourcePath, destinationPath);
                // [8. 두 번째 DB 저장: 실제 복사한 파일 이름 연결]
                // 추적 중인 객체의 이름이 바뀌었으므로 SaveChanges에서 UPDATE됩니다.
                // 파일 이름만 보관하고, 조회 시 서버 설정의 보관 폴더와 다시 조합합니다.
                review.ScreenshotFileName = fileName;
                _context.SaveChanges();
                // [9. 성공 확정]
                // 리뷰 기록과 PNG 복사가 진행된 뒤 두 번의 DB 변경을 확정하고 true를 반환합니다.
                transaction.Commit();

                return true;
            }
            // [10. try 내부 실패 처리]
            // 원인을 로그로 남기고 DB 되돌리기와 이번 복사 대상 삭제를 각각 시도합니다.
            // 복구 작업도 실패할 수 있으므로 각 실패를 따로 기록하고 마지막에 false를 반환합니다.
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Review 저장 실패. ID: {ReviewId}",
                    review.Id);

                try
                {
                    // INSERT와 파일 이름 UPDATE를 함께 되돌리려고 시도합니다.
                    // DB Rollback은 PNG를 지우지 않으므로 아래 파일 정리도 필요합니다.
                    transaction.Rollback();
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(
                        rollbackEx,
                        "Review Rollback 실패");
                }
                // 실제 복사를 시도한 대상만 정리합니다. 원본 캡처를 삭제하는 동작은 아닙니다.
                // 복사가 중간에 실패하면 대상 파일이 없을 수도 있어 Exists를 확인한 뒤 삭제합니다.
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
        /// <summary>PUT /api/reviews: 본문의 Id에 해당하는 샷 이름과 필기 문자열을 수정합니다.</summary>
        // Frame·CreatedAt·ScreenshotFileName은 이 메서드의 대입 대상에 포함되지 않습니다.
        // 조회한 객체의 두 값을 바꾸고 SaveChanges하면 변경 추적을 통해 DB에 반영됩니다.
        // 없는 ID는 본문 false를 반환합니다. 이 메서드는 NotFound(404)를 반환하는 형태가 아닙니다.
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
        /// <summary>DELETE /api/reviews/{id}: 해당 번호의 DB 기록을 삭제합니다.</summary>
        // Remove로 대상을 등록하고 SaveChanges에서 DB DELETE를 실행합니다.
        // 현재 이 메서드에는 PNG를 지우는 호출이 없습니다. DB 기록 삭제와 파일 정리의 범위를 구분합니다.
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
        /// <summary>GET /api/reviews/{id}/image: 연결된 PNG를 HTTP 응답으로 보냅니다.</summary>
        // [조회 순서] 리뷰 확인 → 파일 이름 확인 → 이름 형식 확인 → 실제 파일 확인 → PNG 반환
        // DB 행과 PNG는 별도로 존재하므로 리뷰 데이터가 있어도 이미지 조회는 404가 될 수 있습니다.
        [HttpGet("{id:int}/image")]
        public IActionResult GetReviewImage(int id)
        {
            Review? review = _context.Reviews
                .FirstOrDefault(item => item.Id == id);

            if (review == null)
                return NotFound();
            // 이름이 null·빈 문자열·공백뿐이면 연결된 이미지가 없는 것으로 처리합니다.
            if (string.IsNullOrWhiteSpace(
                review.ScreenshotFileName))
            {
                return NotFound();
            }

            string fileName = review.ScreenshotFileName;
            // 저장된 값은 파일 이름만 사용하도록 확인합니다. 디렉터리 구분자가 있거나
            // Path.GetFileName 결과와 다르면 경로가 섞인 값이므로 이미지 반환을 중단합니다.
            if (fileName.Contains('/') ||
                fileName.Contains('\\') ||
                fileName != Path.GetFileName(fileName))
            {
                return NotFound();
            }
            // DB의 파일 이름과 서버의 보관 폴더 설정을 조합해 실제 PNG 위치를 찾습니다.
            // 이 경로 설정이 없을 때 던지는 예외는 이 메서드에서 따로 잡지 않습니다.
            string saveDirectory =
                _configuration["ReviewStorage:ReviewImagesDirectory"]
                ?? throw new InvalidOperationException(
                    "ReviewImagesDirectory 설정이 없습니다.");
            string imagePath =
                Path.Combine(saveDirectory, fileName);
            // 파일이 외부에서 삭제되었거나 경로가 달라졌으면 보낼 이미지가 없으므로 404를 반환합니다.
            if (!System.IO.File.Exists(imagePath))
            {
                return NotFound();
            }
            // 리뷰 JSON 대신 파일 내용을 보내는 응답입니다.
            // image/png는 받는 쪽이 이미지 형식을 알 수 있도록 하는 Content-Type입니다.
            return PhysicalFile(imagePath, "image/png");
        }
    }
}
