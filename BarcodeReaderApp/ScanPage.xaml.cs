using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using BarcodeReaderApp.Models;
using BarcodeReaderApp.Services;

namespace BarcodeReaderApp
{
    public partial class ScanPage : ContentPage
    {
        private readonly DatabaseService _dbService;
        public ObservableCollection<ScanItem> ScannedItems { get; set; } = new ObservableCollection<ScanItem>();
        private string _currentPeriod;

        private int _typeCount = 0;
        private bool _isProcessing = false;

        public ScanPage()
        {
            InitializeComponent();

            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoKeyboard", (handler, view) =>
            {
#if ANDROID
                if (view == txtBarcode)
                {
                    handler.PlatformView.ShowSoftInputOnFocus = false;
                    handler.PlatformView.SetTextIsSelectable(true);
                }
#endif
            });

            _dbService = new DatabaseService();
            lstData.ItemsSource = ScannedItems;

            _currentPeriod = Preferences.Default.Get("CurrentAuditPeriod", "알수없음");
            lblCurrentPeriod.Text = _currentPeriod;

            pckDepartment.ItemsSource = _dbService.GetDepartments().Select(d => d.Name).ToList();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            RestoreFocus();
        }

        private void Background_Tapped(object sender, TappedEventArgs e)
        {
            RestoreFocus();
        }

        private void RestoreFocus()
        {
            Dispatcher.Dispatch(() =>
            {
                txtBarcode.Focus();
#if ANDROID
                txtBarcode.HideSoftInputAsync(System.Threading.CancellationToken.None);
#endif
            });
        }

        private void PckDepartment_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (pckDepartment.SelectedIndex != -1)
            {
                string selectedDept = pckDepartment.SelectedItem.ToString();
                var members = _dbService.GetMembersByDepartment(selectedDept).Select(m => m.MemberName).ToList();

                pckTeamMember.ItemsSource = members;
                pckTeamMember.IsEnabled = true;
                pckTeamMember.SelectedIndex = -1;

                lblStatus.Text = "팀원을 선택해주세요.";
                lblStatus.TextColor = Colors.Orange;
                RestoreFocus();
            }
        }

        private void PckTeamMember_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (pckTeamMember.SelectedIndex != -1)
            {
                lblStatus.Text = $"[{pckDepartment.SelectedItem} - {pckTeamMember.SelectedItem}] 스캔 대기 중!";
                lblStatus.TextColor = Colors.Green;
                LoadExistingData();
                RestoreFocus();
            }
        }

        private void LoadExistingData()
        {
            ScannedItems.Clear();
            var existingData = _dbService.GetScansByPeriod(_currentPeriod);
            foreach (var item in existingData) ScannedItems.Add(item);
        }

        private async void TxtBarcode_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.NewTextValue)) return;

            _typeCount++;
            int currentCount = _typeCount;

            await Task.Delay(150);

            if (currentCount == _typeCount)
            {
                if (_isProcessing) return;

                string fullRawData = txtBarcode.Text;
                if (string.IsNullOrWhiteSpace(fullRawData)) return;

                _isProcessing = true;
                txtBarcode.Text = string.Empty;

                try
                {
                    fullRawData = fullRawData.ToUpper().Replace("\n", "").Replace("\r", "");
                    var separatedCodes = fullRawData.Split(new[] { "JR" }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (var code in separatedCodes)
                    {
                        string cleanCode = "JR" + code.Trim();
                        await ProcessBarcodeDataAsync(cleanCode);
                    }
                }
                catch (Exception ex)
                {
                    await Task.Delay(50);
                    await DisplayAlertAsync("오류", $"처리 중 에러: {ex.Message}", "확인");
                }
                finally
                {
                    _isProcessing = false;
                    RestoreFocus();
                }
            }
        }

        private async void BtnManualRegister_Click(object sender, EventArgs e)
        {
            try
            {
                string manualCode = await DisplayPromptAsync(
                    "수동 입력",
                    "바코드 번호를 입력하세요:",
                    accept: "등록",
                    cancel: "취소");

                if (!string.IsNullOrWhiteSpace(manualCode))
                {
                    await Task.Delay(300);
                    await ProcessBarcodeDataAsync(manualCode);
                }
                else
                {
                    RestoreFocus();
                }
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("오류", $"수동 입력 중 오류 발생: {ex.Message}", "확인");
                RestoreFocus();
            }
        }

        private async Task ProcessBarcodeDataAsync(string scannedCode)
        {
            if (string.IsNullOrWhiteSpace(scannedCode) || scannedCode.Length < 3) return;

            if (pckDepartment.SelectedIndex == -1 || pckTeamMember.SelectedIndex == -1)
            {
                await Task.Delay(50);
                await DisplayAlertAsync("알림", "부서와 팀원을 먼저 선택해주세요!", "확인");
                lblStatus.Text = "⚠️ 부서/팀원을 먼저 선택하세요.";
                lblStatus.TextColor = Colors.Red;
                return;
            }

            string selectedDept = pckDepartment.SelectedItem.ToString();
            string selectedMember = pckTeamMember.SelectedItem.ToString();

            var masterAsset = _dbService.GetMasterByCode(scannedCode);

            if (masterAsset != null)
            {
                if (masterAsset.Department != selectedDept || masterAsset.TeamMember != selectedMember)
                {
                    await Task.Delay(50);
                    bool isUpdate = await DisplayAlertAsync(
                        "정보 상이",
                        $"[기존 대장 정보]\n부서: {masterAsset.Department ?? "없음"}\n사용자: {masterAsset.TeamMember ?? "없음"}\n\n" +
                        $"[현재 설정 정보]\n부서: {selectedDept}\n사용자: {selectedMember}\n\n" +
                        "기존 대장 정보를 현재 설정으로 업데이트하시겠습니까?",
                        "OK", "취소");

                    if (isUpdate)
                    {
                        masterAsset.Department = selectedDept;
                        masterAsset.TeamMember = selectedMember;
                        _dbService.UpdateMaster(masterAsset);
                    }
                    else
                    {
                        lblStatus.Text = $"❌ 업데이트 취소: {scannedCode}";
                        lblStatus.TextColor = Colors.Orange;
                        return;
                    }
                }
            }
            else
            {
                await Task.Delay(50);
                bool isConfirmed = await DisplayAlertAsync(
                    "신규 코드 발견",
                    $"[{scannedCode}]는 대장에 없는 코드입니다.\n리스트에 새로 추가하시겠습니까?",
                    "OK", "취소");

                if (isConfirmed)
                {
                    _dbService.AddMasterAsset(new MasterAsset
                    {
                        BarcodeCode = scannedCode,
                        Department = selectedDept,
                        TeamMember = selectedMember
                    });
                }
                else
                {
                    lblStatus.Text = $"❌ 스캔 취소 (미등록): {scannedCode}";
                    lblStatus.TextColor = Colors.Orange;
                    return;
                }
            }

            if (_dbService.IsDuplicate(_currentPeriod, scannedCode))
            {
                lblStatus.Text = $"⚠️ 중복 스캔: {scannedCode}";
                lblStatus.TextColor = Colors.Red;
                return;
            }

            var newItem = new ScanItem
            {
                AuditPeriod = _currentPeriod,
                Department = selectedDept,
                TeamMemberName = selectedMember,
                BarcodeCode = scannedCode,
                ScanDateTime = DateTime.Now
            };

            _dbService.InsertScan(newItem);
            ScannedItems.Insert(0, newItem);

            lblHugeBarcode.Text = scannedCode;
            lblStatus.Text = $"✅ {_currentPeriod} 스캔됨: {scannedCode}";
            lblStatus.TextColor = Colors.Green;
        }

        private async void BtnDelete_Click(object sender, EventArgs e)
        {
            var selectedItem = lstData.SelectedItem as ScanItem;

            if (selectedItem == null)
            {
                await DisplayAlertAsync("알림", "삭제할 항목을 먼저 터치하여 선택해주세요.", "확인");
                RestoreFocus();
                return;
            }

            await Task.Delay(50);
            bool isConfirmed = await DisplayAlertAsync(
                "삭제 확인",
                $"[{selectedItem.TeamMemberName}]님의\n바코드: {selectedItem.BarcodeCode}\n정말 삭제하시겠습니까?",
                "삭제", "취소");

            if (isConfirmed)
            {
                _dbService.DeleteScan(selectedItem);
                ScannedItems.Remove(selectedItem);
                lstData.SelectedItem = null;

                lblStatus.Text = "🗑️ 선택한 항목이 삭제되었습니다.";
                lblStatus.TextColor = Colors.Red;
            }

            RestoreFocus();
        }
    }
}
