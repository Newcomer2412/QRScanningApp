using Microsoft.Maui.Controls;

namespace BarcodeReaderApp // 👈 네임스페이스 변경
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // 다른 화면으로 이동하기 위한 경로 등록
            Routing.RegisterRoute("ScanPage", typeof(ScanPage));
            Routing.RegisterRoute("DepartmentPage", typeof(DepartmentPage));
        }
    }
}