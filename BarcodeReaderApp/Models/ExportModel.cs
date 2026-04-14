namespace BarcodeReaderApp.Models
{
    // 내보내기 시 원본 엑셀과 동일한 컬럼 구조 유지
    // 원본 컬럼 + 스캔여부 컬럼 추가
    public class ExportModel
    {
        public string Category { get; set; }       // A: 계정과목
        public string PnlType { get; set; }        // B: 손익구분
        public string BarcodeCode { get; set; }    // C: 자산번호
        public string AssetName { get; set; }      // D: 자산명
        public string Spec { get; set; }           // E: 규격
        public string Maker { get; set; }          // F: Maker
        public string AcquiredDate { get; set; }   // G: 취득일자
        public string Unit { get; set; }           // H: 단위
        public string BookQty { get; set; }        // I: 수량(장부)
        public string UnitPrice { get; set; }      // J: 단가
        public string Amount { get; set; }         // K: 금액
        public string AssetStatus { get; set; }    // L: 자산상태
        public string UsefulLife { get; set; }     // M: 연수
        public string DepMethod { get; set; }      // N: 상각법
        public string DepRate { get; set; }        // O: 상각율
        public string BookQtyAlt { get; set; }     // P: 장부수량
        public string ScanQty { get; set; }        // Q: 실사수량 (스캔완료=1, 미스캔=0)
        public string Diff { get; set; }           // R: 차이(장부-실사)
        public string Department { get; set; }     // S: 관리부서
        public string Location { get; set; }       // T: 위치
        public string TeamMember { get; set; }     // U: 사용자
        public string Remark { get; set; }         // V: 비고
        public string AuditPeriod { get; set; }    // 실사기간 (내보내기 식별용)
        public string Status { get; set; }         // 스캔완료 / 미스캔
    }
}
