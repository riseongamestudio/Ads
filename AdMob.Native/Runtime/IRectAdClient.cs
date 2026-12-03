using UnityEngine;

namespace RiseOn.Ads.AdMob.Native {
    internal interface IRectAdClient {
        void SetSize(Vector2Int sizePx, int roundCornerPx, int generation);
        void SetPosition(Vector2Int positionPx);
        void Show(int generation);
        void Hide(int generation);
        void Release();
    }
}