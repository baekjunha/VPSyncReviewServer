// [전체 코드를 읽는 순서]
// 1) Program.cs: 서버에 필요한 Controller와 SQL Server 연결을 등록하고 HTTP 서버를 실행합니다.
// 2) Controllers/ReviewsController.cs: /api/reviews 요청을 받아 리뷰 저장·조회·수정·삭제를 처리합니다.
// 3) Data/ApplicationDbContext.cs: C#의 Review 객체와 DB 테이블을 연결합니다.
// 4) Models/Review.cs: 리뷰 한 건에 어떤 값이 들어가는지 정의합니다.
// 리뷰 JSON은 DB에, 캡처 PNG는 설정된 폴더의 파일로 보관하는 구조입니다.

using Microsoft.EntityFrameworkCore;
using VPSyncReviewServer.Data;

// [1. 서버 준비]
// 실행 인자, 환경 변수, appsettings.json 등에서 설정을 읽고 서비스 등록을 준비합니다.
// Development 환경에서는 appsettings.Development.json의 설정도 추가로 읽습니다.
// 개발용 실행 환경과 접속 주소는 Properties/launchSettings.json에서 확인합니다.
var builder = WebApplication.CreateBuilder(args);
// [2. HTTP 요청을 처리할 Controller 등록]
// 요청을 받으면 Controller를 만들고 생성자에 DB 작업 창구·설정·로그를 전달할 수 있게 준비합니다.
// 실제 URL과 GET/POST 구분은 Controller에 붙인 Route, HttpGet 등의 특성이 결정합니다.
builder.Services.AddControllers();
// [3. DB 접속 정보 읽기]
// GetConnectionString("DefaultConnection")은 ConnectionStrings:DefaultConnection을 읽습니다.
// 설정이 없으면 뒤의 예외로 서버 시작을 중단하여 연결 설정 누락을 바로 알립니다.
// 이 줄은 설정을 읽는 단계이며, 실제 SQL 조회·저장은 Controller의 DB 작업에서 발생합니다.
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection을 찾을 수 없습니다."
    );
// [4. DB 작업 창구를 DI(의존성 주입)에 등록]
// UseSqlServer는 EF Core가 SQL Server용 기능을 사용하도록 지정합니다.
// AddDbContext의 기본 수명은 HTTP 요청 단위입니다. 같은 요청 안의 코드가 DB 작업 창구를 쓰고,
// 요청이 끝나면 프레임워크가 정리하므로 Controller에서 매번 new로 만들 필요가 없습니다.
// Migrations 폴더는 DB 구조 변경 이력입니다. 이 시작 코드에서 마이그레이션을 자동 실행하지는 않습니다.
builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString)
);
// [5. 등록한 서비스와 설정을 묶어 서버 애플리케이션 생성]
var app = builder.Build();
// [6. Controller에 적힌 URL을 실제 요청 처리 경로로 연결]
// 예: ReviewsController의 [Route("api/[controller]")] → /api/reviews
// 현재 시작 코드에는 Swagger UI를 등록하는 코드가 없습니다. launchUrl의 swagger 설정과 구분합니다.
app.MapControllers();
// [7. 서버 실행]
// 지정된 주소에서 HTTP 요청을 기다립니다. 프로그램을 종료할 때까지 서버가 계속 동작합니다.
// ReviewStorage의 캡처 원본·보관 폴더 경로는 저장 또는 이미지 조회 시 Controller에서 따로 읽습니다.
app.Run();