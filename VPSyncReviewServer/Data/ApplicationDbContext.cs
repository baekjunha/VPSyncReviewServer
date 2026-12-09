using Microsoft.EntityFrameworkCore;
using VPSyncReviewServer.Models;

namespace VPSyncReviewServer.Data
{
    /// <summary>
    /// C# 코드와 SQL Server 사이에서 리뷰를 읽고 저장하는 EF Core의 작업 창구입니다.
    /// Controller는 Reviews를 통해 조회하고 SaveChanges로 변경을 DB에 반영합니다.
    /// </summary>
    public class ApplicationDbContext : DbContext
    {
        // Program.cs에서 등록한 SQL Server 연결 옵션을 DI로 받아 부모 DbContext에 전달합니다.
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options
        ) : base(options)
        {
        }

        // Review 객체들이 대응하는 테이블의 조회·변경 시작점입니다. 마이그레이션의 테이블 이름은 Reviews입니다.
        // LINQ로 조회한 엔터티는 기본적으로 변경 추적 대상입니다. 값을 수정하고 SaveChanges하면 UPDATE됩니다.
        // Add/Remove는 변경 대상을 등록하는 동작이고, 실제 DB 반영 시점은 SaveChanges입니다.
        public DbSet<Review> Reviews { get; set; }
    }
}