using Android.Content;
using System.Text;

namespace BarcodeReaderApp.Platforms.Android // 네임스페이스 확인!
{
    [BroadcastReceiver(Enabled = true, Exported = true)]
    public class BarcodeReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context context, Intent intent)
        {
            // 주파수(Action)가 하니웰 바코드 방송이 맞는지 확인
            if (intent.Action == "com.honeywell.action.BARCODE")
            {
                string barcodeData = "";

                // 1. 우선 "data"라는 이름표로 글자가 왔는지 확인
                if (intent.HasExtra("data"))
                {
                    barcodeData = intent.GetStringExtra("data");

                    // 2. 만약 글자가 아니라 구형 방식(바이트 배열)으로 왔다면 변환
                    if (string.IsNullOrEmpty(barcodeData))
                    {
                        byte[] barcodeBytes = intent.GetByteArrayExtra("data");
                        if (barcodeBytes != null)
                        {
                            barcodeData = Encoding.UTF8.GetString(barcodeBytes);
                        }
                    }
                }

                // 바코드 번호를 무사히 꺼냈다면 앱 화면(ScannerBridge)으로 쏴줌
                if (!string.IsNullOrEmpty(barcodeData))
                {
                    ScannerBridge.RaiseBarcodeScanned(barcodeData);
                }
            }
        }
    }
}