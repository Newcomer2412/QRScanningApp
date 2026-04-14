using SQLite;

namespace BarcodeReaderApp.Models
{
    public class DepartmentItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Unique] // 부서명이 중복으로 저장되는 것을 방지합니다.
        public string Name { get; set; }
    }
}