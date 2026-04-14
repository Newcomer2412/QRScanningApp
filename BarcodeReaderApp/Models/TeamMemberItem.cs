using SQLite;

namespace BarcodeReaderApp.Models
{
    public class TeamMemberItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public string DepartmentName { get; set; } // 소속 부서

        public string MemberName { get; set; } // 팀원 이름
    }
}