using System;

namespace BarcodeReaderApp // 네임스페이스 확인!
{
    public static class ScannerBridge
    {
        // 바코드가 스캔되었을 때 발생할 이벤트
        public static event Action<string> OnBarcodeScanned;

        // 안드로이드 Receiver가 이 메서드를 호출해서 바코드를 넘겨줌
        public static void RaiseBarcodeScanned(string barcode)
        {
            OnBarcodeScanned?.Invoke(barcode);
        }
    }
}