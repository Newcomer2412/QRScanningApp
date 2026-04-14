using SQLite;
using System;

namespace BarcodeReaderApp.Models // 네임스페이스 변경 완료
{
    public class ScanItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public string AuditPeriod { get; set; }

        public string Department { get; set; }

        // 👇 추가된 팀원명 칸
        public string TeamMemberName { get; set; }

        public string BarcodeCode { get; set; }
        public DateTime ScanDateTime { get; set; }
    }
}