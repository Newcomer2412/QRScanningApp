using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using MiniExcelLibs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BarcodeReaderApp.Models;
using BarcodeReaderApp.Services;

namespace BarcodeReaderApp
{
    public partial class MainPage : ContentPage
    {
        private readonly DatabaseService _dbService;

        public MainPage()
        {
            InitializeComponent();
            _dbService = new DatabaseService();
        }

        private async void BtnGoToScan_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAuditPeriod.Text))
            {
                await DisplayAlertAsync("알림", "실사 명칭(기간)을 입력해주세요.", "확인");
                return;
            }

            Preferences.Default.Set("CurrentAuditPeriod", txtAuditPeriod.Text.Trim());
            await Navigation.PushAsync(new ScanPage());
        }

        // ──────────────────────────────────────────────
        // 자재 대장 불러오기
        // ──────────────────────────────────────────────
        private async void BtnImportMaster_Clicked(object sender, EventArgs e)
        {
            try
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "자재 대장 파일을 선택하세요 (xlsx 또는 csv)",
                    FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        {
                            DevicePlatform.Android,
                            new[]
                            {
                                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                                "text/comma-separated-values",
                                "text/csv"
                            }
                        }
                    })
                });

                if (result == null) return;

                var newAssets = new List<MasterAsset>();
                string ext = Path.GetExtension(result.FileName).ToLower();

                if (ext == ".xlsx")
                    newAssets = await ParseXlsxAsync(result.FullPath);
                else if (ext == ".csv")
                    newAssets = await ParseCsvAsync(result.FullPath);
                else
                {
                    await DisplayAlertAsync("오류", "xlsx 또는 csv 파일만 지원합니다.", "확인");
                    return;
                }

                if (newAssets.Count == 0)
                {
                    await DisplayAlertAsync("알림", "읽어온 자재 데이터가 없습니다.\n파일 형식을 확인해주세요.", "확인");
                    return;
                }

                _dbService.OverwriteMasterList(newAssets);
                await DisplayAlertAsync("업데이트 완료", $"총 {newAssets.Count}개의 자재 대장이 업데이트 되었습니다.", "확인");
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("오류", $"파일 불러오기 실패: {ex.Message}", "확인");
            }
        }

        // ──────────────────────────────────────────────
        // xlsx 파싱 — C, D열 삭제 후 실제 컬럼 매핑
        //
        //   A  계정과목      B  손익구분
        //   C  자산번호(PK)  D  자산명
        //   E  규격           F  Maker
        //   G  취득일자       H  단위
        //   I  수량(장부)     J  단가
        //   K  금액           L  자산상태
        //   M  연수           N  상각법
        //   O  상각율         P  장부수량
        //   Q  관리부서       R  위치
        //   S  사용자         T  비고
        //
        // 헤더 2~3행 → 실데이터는 5행(index 4)부터
        // JR로 시작하지 않는 행은 자동으로 건너뜀
        // ──────────────────────────────────────────────
        private Task<List<MasterAsset>> ParseXlsxAsync(string filePath)
        {
            return Task.Run(() =>
            {
                var assets = new List<MasterAsset>();
                var rows = MiniExcel.Query(filePath, useHeaderRow: false).ToList();

                for (int i = 4; i < rows.Count; i++)
                {
                    var row = (IDictionary<string, object>)rows[i];

                    string Get(string col)
                    {
                        if (row.TryGetValue(col, out var val) && val != null)
                        {
                            string s = val.ToString().Trim();
                            return s == "" ? null : s;
                        }
                        return null;
                    }

                    string barcode = Get("C"); // C열: 자산번호

                    // 자산번호 없거나 JR로 시작하지 않으면 건너뜀
                    if (string.IsNullOrWhiteSpace(barcode)) continue;
                    if (!barcode.ToUpper().StartsWith("JR")) continue;

                    assets.Add(new MasterAsset
                    {
                        BarcodeCode  = barcode.ToUpper(),
                        Category     = Get("A"),  // 계정과목
                        PnlType      = Get("B"),  // 손익구분
                        AssetName    = Get("D"),  // 자산명
                        Spec         = Get("E"),  // 규격
                        Maker        = Get("F"),  // Maker
                        AcquiredDate = Get("G"),  // 취득일자
                        Unit         = Get("H"),  // 단위
                        BookQty      = Get("I"),  // 수량(장부)
                        UnitPrice    = Get("J"),  // 단가
                        Amount       = Get("K"),  // 금액
                        AssetStatus  = Get("L"),  // 자산상태
                        UsefulLife   = Get("M"),  // 연수
                        DepMethod    = Get("N"),  // 상각법
                        DepRate      = Get("O"),  // 상각율
                        BookQtyAlt   = Get("P"),  // 장부수량
                        Department   = Get("Q"),  // 관리부서
                        Location     = Get("R"),  // 위치
                        TeamMember   = Get("S"),  // 사용자
                        Remark       = Get("T"),  // 비고
                    });
                }

                return assets;
            });
        }

        // ──────────────────────────────────────────────
        // CSV 파싱 (단순 형식: 자산번호, 관리부서, 사용자)
        // ──────────────────────────────────────────────
        private async Task<List<MasterAsset>> ParseCsvAsync(string filePath)
        {
            var assets = new List<MasterAsset>();
            var lines = await File.ReadAllLinesAsync(filePath);

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.Split(',');
                string code = parts[0].Trim().ToUpper();
                if (string.IsNullOrEmpty(code) || !code.StartsWith("JR")) continue;

                assets.Add(new MasterAsset
                {
                    BarcodeCode = code,
                    Department  = parts.Length > 1 ? parts[1].Trim() : null,
                    TeamMember  = parts.Length > 2 ? parts[2].Trim() : null,
                });
            }

            return assets;
        }

        // ──────────────────────────────────────────────
        // 실사 결과 내보내기
        // 원본 엑셀과 동일한 컬럼 순서로 CSV 생성
        // 실사수량, 차이는 스캔 결과로 자동 계산
        // ──────────────────────────────────────────────
        private async void BtnExportResult_Clicked(object sender, EventArgs e)
        {
            string period = txtAuditPeriod.Text?.Trim();
            if (string.IsNullOrWhiteSpace(period)) return;

            var exportList = _dbService.GetExportData(period);
            if (exportList.Count == 0)
            {
                await DisplayAlertAsync("알림", "내보낼 데이터가 없습니다.\n자재 대장을 먼저 업데이트하세요.", "확인");
                return;
            }

            try
            {
                var csv = new System.Text.StringBuilder();

                // 원본 엑셀 헤더와 동일한 순서
                csv.AppendLine(
                    "계정과목,손익구분,자산번호,자산명,규격,Maker,취득일자," +
                    "단위,수량(장부),단가,금액,자산상태,연수,상각법,상각율,장부수량," +
                    "실사수량,차이(장부-실사),관리부서,위치,사용자,비고,스캔여부");

                foreach (var item in exportList)
                {
                    csv.AppendLine(string.Join(",", new[]
                    {
                        Safe(item.Category),
                        Safe(item.PnlType),
                        Safe(item.BarcodeCode),
                        Safe(item.AssetName),
                        Safe(item.Spec),
                        Safe(item.Maker),
                        Safe(item.AcquiredDate),
                        Safe(item.Unit),
                        Safe(item.BookQty),
                        Safe(item.UnitPrice),
                        Safe(item.Amount),
                        Safe(item.AssetStatus),
                        Safe(item.UsefulLife),
                        Safe(item.DepMethod),
                        Safe(item.DepRate),
                        Safe(item.BookQtyAlt),
                        Safe(item.ScanQty),
                        Safe(item.Diff),
                        Safe(item.Department),
                        Safe(item.Location),
                        Safe(item.TeamMember),
                        Safe(item.Remark),
                        Safe(item.Status)
                    }));
                }

                string fileName = $"비품실사결과_{period}_{DateTime.Now:yyyyMMdd_HHmm}.csv";
                string filePath = Path.Combine(FileSystem.CacheDirectory, fileName);

                var utf8Bom = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
                File.WriteAllText(filePath, csv.ToString(), utf8Bom);

                await Share.RequestAsync(new ShareFileRequest
                {
                    Title = "비품 실사 결과 내보내기",
                    File = new ShareFile(filePath)
                });
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("오류", $"내보내기 실패: {ex.Message}", "확인");
            }
        }

        // CSV 셀 값에 쉼표/줄바꿈 있으면 큰따옴표로 감쌈
        private static string Safe(string val)
        {
            if (string.IsNullOrEmpty(val)) return "";
            if (val.Contains(',') || val.Contains('\n') || val.Contains('"'))
                return $"\"{val.Replace("\"", "\"\"")}\"";
            return val;
        }

        private async void BtnGoToDepartment_Click(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new DepartmentPage());
        }
    }
}
