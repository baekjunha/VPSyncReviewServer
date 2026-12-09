// [DB 변경 이력] 샷 내부 프레임 열 추가
// DB 스키마 변경 방법을 기록합니다. 이 파일을 열거나 서버를 실행하는 것만으로 Up/Down이 호출되지는 않습니다.
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VPSyncReviewServer.Migrations
{
    public partial class AddReviewFrame : Migration
    {
        // Up: 이 마이그레이션을 적용할 때 실행합니다.
        // 정수 Frame 열을 추가합니다. 기존 행에 채울 기본값은 0입니다.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Frame",
                table: "Reviews",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
        // Down: 이 마이그레이션을 되돌릴 때 실행합니다.
        // Frame 열을 제거하며 그 열에 저장된 프레임 값도 없어집니다.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
            name: "Frame",
            table: "Reviews");
        }
    }
}
