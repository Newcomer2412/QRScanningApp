using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace BarcodeReaderApp
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        private Platforms.Android.BarcodeReceiver _barcodeReceiver;

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            _barcodeReceiver = new Platforms.Android.BarcodeReceiver();
        }

        // 앱이 화면에 뜰 때 방송 수신 시작
        protected override void OnResume()
        {
            base.OnResume();

            var filter = new Android.Content.IntentFilter("com.honeywell.action.BARCODE");

            // 안드로이드 13 (API 33) 이상인 경우 (예: 현재 테스트 중인 API 36 에뮬레이터)
            if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Tiramisu)
            {
                // 외부 스캐너 앱의 인텐트를 받아야 하므로 'Exported' 권한을 명시적으로 부여합니다.
                RegisterReceiver(_barcodeReceiver, filter, Android.Content.ReceiverFlags.Exported);
            }
            else
            {
                // 구버전 안드로이드 (예: 하니웰 PDA 실물 기기)
                RegisterReceiver(_barcodeReceiver, filter);
            }
        }

        protected override void OnPause()
        {
            UnregisterReceiver(_barcodeReceiver);
            base.OnPause();
        }
    }
}