using SQLite;
using BarcodeReaderApp.Models;
using System.Collections.Generic;
using System.IO;
using System;
using System.Linq;

namespace BarcodeReaderApp.Services
{
    public class DatabaseService
    {
        private SQLiteConnection _db;

        public DatabaseService()
        {
            Init();
        }

        private void Init()
        {
            if (_db != null) return;

            string dbPath = Path.Combine(FileSystem.AppDataDirectory, "BarcodeDB.db3");
            _db = new SQLiteConnection(dbPath);

            _db.CreateTable<ScanItem>();
            _db.CreateTable<MasterAsset>();
            _db.CreateTable<DepartmentItem>();
            _db.CreateTable<TeamMemberItem>();

            // 부서 초기 데이터 (최초 1회만)
            if (_db.Table<DepartmentItem>().Count() == 0)
            {
                _db.InsertAll(new List<DepartmentItem>
                {
                    new DepartmentItem { Name = "제조팀" },
                    new DepartmentItem { Name = "기계설계팀" },
                    new DepartmentItem { Name = "제어팀" },
                    new DepartmentItem { Name = "품질관리팀" },
                    new DepartmentItem { Name = "바이오기기팀" },
                    new DepartmentItem { Name = "영업팀" }
                });
            }

            // 팀원 초기 데이터 (최초 1회만)
            if (_db.Table<TeamMemberItem>().Count() == 0)
            {
                _db.InsertAll(new List<TeamMemberItem>
                {
                    new TeamMemberItem { DepartmentName = "제조팀", MemberName = "홍길동" },
                    new TeamMemberItem { DepartmentName = "기계설계팀", MemberName = "김철수" },
                    new TeamMemberItem { DepartmentName = "품질관리팀", MemberName = "이영희" },
                    new TeamMemberItem { DepartmentName = "바이오기기팀", MemberName = "박민수" }
                });
            }
        }

        // --- 마스터 자재 ---

        public bool IsMasterAsset(string code)
        {
            Init();
            return _db.Table<MasterAsset>().Any(x => x.BarcodeCode == code);
        }

        public MasterAsset GetMasterByCode(string code)
        {
            Init();
            return _db.Table<MasterAsset>().FirstOrDefault(x => x.BarcodeCode == code);
        }

        public void AddMasterAsset(MasterAsset asset)
        {
            Init();
            _db.Insert(asset);
        }

        public void UpdateMaster(MasterAsset asset)
        {
            Init();
            _db.Update(asset);
        }

        public void OverwriteMasterList(List<MasterAsset> newAssets)
        {
            _db.BeginTransaction();
            try
            {
                _db.DeleteAll<MasterAsset>();
                _db.InsertAll(newAssets);
                _db.Commit();
            }
            catch { _db.Rollback(); throw; }
        }

        // 내보내기 — 원본 엑셀 컬럼 구조 그대로 + 실사 결과 반영
        public List<ExportModel> GetExportData(string period)
        {
            var masters = _db.Table<MasterAsset>().ToList();
            var scans = _db.Table<ScanItem>().Where(x => x.AuditPeriod == period).ToList();

            var exportList = new List<ExportModel>();
            foreach (var m in masters)
            {
                bool isScanned = scans.Any(s => s.BarcodeCode == m.BarcodeCode);

                // 장부수량 파싱 (차이 계산용)
                int bookQty = int.TryParse(m.BookQty, out int bq) ? bq : 1;
                int scanQty = isScanned ? 1 : 0;
                string diff = (bookQty - scanQty).ToString();

                exportList.Add(new ExportModel
                {
                    // 원본 컬럼 그대로
                    Category     = m.Category,
                    PnlType      = m.PnlType,
                    BarcodeCode  = m.BarcodeCode,
                    AssetName    = m.AssetName,
                    Spec         = m.Spec,
                    Maker        = m.Maker,
                    AcquiredDate = m.AcquiredDate,
                    Unit         = m.Unit,
                    BookQty      = m.BookQty,
                    UnitPrice    = m.UnitPrice,
                    Amount       = m.Amount,
                    AssetStatus  = m.AssetStatus,
                    UsefulLife   = m.UsefulLife,
                    DepMethod    = m.DepMethod,
                    DepRate      = m.DepRate,
                    BookQtyAlt   = m.BookQtyAlt,
                    Department   = m.Department,
                    Location     = m.Location,
                    TeamMember   = m.TeamMember,
                    Remark       = m.Remark,

                    // 스캔 결과 반영
                    ScanQty      = scanQty.ToString(),
                    Diff         = diff,
                    AuditPeriod  = period,
                    Status       = isScanned ? "스캔완료" : "미스캔"
                });
            }
            return exportList;
        }

        // --- 스캔 내역 ---

        public bool IsDuplicate(string period, string code)
        {
            Init();
            return _db.Table<ScanItem>().Any(x => x.AuditPeriod == period && x.BarcodeCode == code);
        }

        public void InsertScan(ScanItem item)
        {
            Init();
            _db.Insert(item);
        }

        public List<ScanItem> GetScansByPeriod(string period)
        {
            Init();
            return _db.Table<ScanItem>()
                      .Where(x => x.AuditPeriod == period)
                      .OrderByDescending(x => x.ScanDateTime)
                      .ToList();
        }

        public void DeleteScan(ScanItem item)
        {
            Init();
            _db.Delete(item);
        }

        // --- 부서 ---

        public List<DepartmentItem> GetDepartments()
        {
            Init();
            return _db.Table<DepartmentItem>().OrderBy(x => x.Id).ToList();
        }

        public void InsertDepartment(DepartmentItem item)
        {
            Init();
            _db.Insert(item);
        }

        public void DeleteDepartment(DepartmentItem item)
        {
            Init();
            _db.Table<TeamMemberItem>()
               .Where(m => m.DepartmentName == item.Name)
               .ToList()
               .ForEach(m => _db.Delete(m));
            _db.Delete(item);
        }

        // --- 팀원 ---

        public List<TeamMemberItem> GetMembersByDepartment(string deptName)
        {
            Init();
            return _db.Table<TeamMemberItem>()
                      .Where(x => x.DepartmentName == deptName)
                      .OrderBy(x => x.Id)
                      .ToList();
        }

        public void InsertTeamMember(TeamMemberItem item)
        {
            Init();
            _db.Insert(item);
        }

        public void DeleteTeamMember(TeamMemberItem item)
        {
            Init();
            _db.Delete(item);
        }
    }
}
