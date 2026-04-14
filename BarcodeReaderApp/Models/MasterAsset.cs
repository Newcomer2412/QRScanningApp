using SQLite;

namespace BarcodeReaderApp.Models
{
    [Table("MasterAsset")]
    public class MasterAsset
    {
        // ── 기본 키 ──
        [PrimaryKey]
        public string BarcodeCode { get; set; }   // C열: 자산번호

        // ── 원본 엑셀 컬럼 전체 보존 ──
        public string Category { get; set; }       // A열: 계정과목
        public string PnlType { get; set; }        // B열: 손익구분
        public string AssetName { get; set; }      // D열: 자산명
        public string Spec { get; set; }           // E열: 규격
        public string Maker { get; set; }          // F열: Maker
        public string AcquiredDate { get; set; }   // G열: 취득일자
        public string Unit { get; set; }           // H열: 단위
        public string BookQty { get; set; }        // I열: 수량(장부)
        public string UnitPrice { get; set; }      // J열: 단가
        public string Amount { get; set; }         // K열: 금액
        public string AssetStatus { get; set; }    // L열: 자산상태
        public string UsefulLife { get; set; }     // M열: 연수
        public string DepMethod { get; set; }      // N열: 상각법
        public string DepRate { get; set; }        // O열: 상각율
        public string BookQtyAlt { get; set; }     // P열: 장부수량

        // ── 위치 정보 (스캔 시 업데이트 가능) ──
        public string Department { get; set; }     // S열: 관리부서
        public string Location { get; set; }       // T열: 위치
        public string TeamMember { get; set; }     // U열: 사용자

        // ── 비고 ──
        public string Remark { get; set; }         // V열: 비고
    }
}
