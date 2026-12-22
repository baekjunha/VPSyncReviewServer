# VPSyncReviewServer

Unreal VPSync에서 캡처한 프레임의 리뷰를 저장하고 조회하는 ASP.NET Core API입니다. 리뷰 메타데이터는 SQL Server에 넣고, 리뷰에 연결된 이미지는 서버의 파일 폴더에 저장합니다.

## 처음 실행하기

.NET **8 SDK**, SQL Server 또는 SQL Server Express, EF Core 8용 `dotnet-ef`를 준비합니다. 다음은 PowerShell 예시입니다. 연결 문자열과 이미지 경로는 내 PC에서 실제로 사용하는 값으로 채웁니다.

~~~powershell
$project = 'VPSyncReviewServer/VPSyncReviewServer.csproj'
$env:ConnectionStrings__DefaultConnection = '<SQL Server 연결 문자열>'
$env:ReviewStorage__ReviewImagesDirectory = '<리뷰 이미지를 저장할 폴더>'
$env:ReviewStorage__CaptureSourcePath = '<Unreal이 마지막으로 저장한 캡처 이미지 경로>'
dotnet restore $project
dotnet ef database update --project $project
dotnet run --project $project --no-launch-profile -- --urls http://127.0.0.1:5000
~~~

1. DB 마이그레이션이 성공했는지 확인합니다.
2. [localhost:5000/api/Reviews](http://127.0.0.1:5000/api/Reviews)를 열어 리뷰 목록을 확인합니다. 초기 DB에서는 빈 목록이 정상입니다.
3. 이미지가 연결된 리뷰는 `/api/Reviews/<id>/image`로 확인할 수 있습니다. 이미지 업로드나 조회가 실패하면 두 경로 설정과 파일 접근 권한을 확인하세요.

## 어디부터 보면 되나요?

| 파일 | 역할 |
| --- | --- |
| [`VPSyncReviewServer/Program.cs`](./VPSyncReviewServer/Program.cs) | DB 연결, 서비스 및 컨트롤러 설정 |
| [`VPSyncReviewServer/Controllers/ReviewsController.cs`](./VPSyncReviewServer/Controllers/ReviewsController.cs) | 리뷰 목록·작성·수정·삭제와 이미지 조회 |
| [`VPSyncReviewServer/Models/Review.cs`](./VPSyncReviewServer/Models/Review.cs) | 리뷰 모델 |

연결 문자열과 운영용 이미지 경로는 환경 변수나 로컬 설정으로 관리하세요.
