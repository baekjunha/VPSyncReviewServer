// [DB 변경 이력] 첫 리뷰 테이블 생성
// DB 스키마 변경 방법을 기록합니다. 이 파일을 열거나 서버를 실행하는 것만으로 Up/Down이 호출되지는 않습니다.
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VPSyncReviewServer.Migrations
{
    public partial class InitialCreate : Migration
    {
        // Up: 이 마이그레이션을 적용할 때 실행합니다.
        // Id·ShotName·DrawingData·CreatedAt 열과 기본 키를 가진 Reviews 테이블을 만듭니다.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Reviews",
                columns: table => new
                {
                    // Identity(1, 1): 시작 값 1, 증가량 1로 SQL Server가 ID를 발급합니다.
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShotName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DrawingData = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reviews", x => x.Id);
                });
        }
        // Down: 이 마이그레이션을 되돌릴 때 실행합니다.
        // Reviews 테이블을 삭제합니다. 이 되돌리기를 실행하면 테이블의 기록도 사라집니다.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Reviews");
        }
    }
}
