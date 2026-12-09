// [DB 변경 이력] 캡처 파일 이름 열 추가
// DB 스키마 변경 방법을 기록합니다. 이 파일을 열거나 서버를 실행하는 것만으로 Up/Down이 호출되지는 않습니다.
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VPSyncReviewServer.Migrations
{
    public partial class AddScreenshotFileName : Migration
    {
        // Up: 이 마이그레이션을 적용할 때 실행합니다.
        // null을 허용하는 ScreenshotFileName 열을 추가합니다. PNG 자체를 DB에 넣지는 않습니다.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ScreenshotFileName",
                table: "Reviews",
                type: "nvarchar(max)",
                nullable: true);
        }
        // Down: 이 마이그레이션을 되돌릴 때 실행합니다.
        // 파일 이름 열을 제거합니다. 디스크의 PNG를 삭제하는 동작은 포함되지 않습니다.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScreenshotFileName",
                table: "Reviews");
        }
    }
}
