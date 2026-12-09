namespace VPSyncReviewServer.Models
{
    /// <summary>
    /// 리뷰 한 건의 데이터입니다. 요청·응답 JSON과 DB의 Reviews 테이블에서 함께 사용합니다.
    /// 샷 이름·필기 문자열·캡처 프레임·이미지 이름을 연결하여 나중에 리뷰 장면을 복원할 수 있게 합니다.
    /// 실제 PNG 바이트는 별도 파일로 보관하며 이 객체에는 파일 이름이 들어갑니다.
    /// </summary>
    public class Review
    {
        // DB가 발급하는 고유 번호(기본 키)입니다. GET /api/reviews/{id}의 id로 사용합니다.
        // 새 저장에서는 Controller가 0으로 초기화하고, 첫 SaveChanges 후 DB가 발급한 번호로 채워집니다.
        public int Id { get; set; }

        // 리뷰를 캡처한 샷의 이름입니다. 조회 결과를 받은 클라이언트가 해당 샷을 찾는 데 사용합니다.
        // string.Empty는 객체 생성 시 null 대신 빈 문자열로 시작하도록 하는 초기값입니다.
        public string ShotName { get; set; } = string.Empty;

        // 필기의 획과 좌표를 담은 문자열입니다. 서버는 문자열 내용을 해석하지 않고 그대로 저장합니다.
        // 문자열을 점·획으로 복원하고 화면에 그리는 처리는 이 데이터를 사용하는 클라이언트의 역할입니다.
        public string DrawingData { get; set; } = string.Empty;

        // 저장 시 서버가 DateTime.UtcNow로 기록하는 UTC 시간입니다.
        // 전체 목록 조회는 이 값을 내림차순 정렬하여 최근 리뷰부터 반환합니다.
        public DateTime CreatedAt { get; set; }

        // 리뷰를 캡처한 샷 내부의 상대 프레임입니다. 새 저장 요청에서 받은 값을 보관합니다.
        // 언리얼에서는 샷 시작 프레임에 이 값을 더해 시퀀스의 실제 재생 위치를 복원합니다.
        public int Frame { get; set; }

        // 저장된 PNG의 이름입니다. 예: review_12.png. 전체 보관 폴더는 서버 설정에서 읽습니다.
        // string?는 null도 허용한다는 뜻입니다. 이름이 없는 리뷰의 이미지 조회는 404가 됩니다.
        // 새 저장에서는 클라이언트가 보낸 이름을 비우고 실제 복사한 파일 이름을 서버가 다시 설정합니다.
        public string? ScreenshotFileName { get; set; }

       
    }
}
