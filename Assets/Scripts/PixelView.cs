using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 3D 화면을 저해상도로 그려서 도트 게임처럼 보이게 함.
/// - 원래 카메라(main)는 조준·좌표 계산용으로만 남기고 아무것도 그리지 않음 (ScreenPointToRay 등이 그대로 맞음)
/// - 자식 '도트 카메라'가 세로 Height 줄짜리 RenderTexture에 그림 (점 필터라 계단이 그대로 보임)
/// - 그 화면을 HUD보다 뒤에 있는 캔버스에 꽉 채워 보여줌
/// 화면 흔들림(HitFx)은 원래 카메라를 돌리므로 자식인 도트 카메라도 같이 흔들림.
/// </summary>
public class PixelView : MonoBehaviour
{
    /// <summary>세로 도트 수. 1080p에서 270이면 도트 한 칸 = 4px (UI 픽셀 크기와 같음). 작을수록 도트가 커짐.</summary>
    public const int Height = 270;

    Camera src, pix;
    RenderTexture rt;
    RawImage view;
    int lastW, lastH;

    public static PixelView Attach(Camera main)
    {
        var go = new GameObject("PixelCam");
        go.transform.SetParent(main.transform, false);
        var pv = go.AddComponent<PixelView>();
        pv.src = main;
        pv.pix = go.AddComponent<Camera>();
        pv.pix.CopyFrom(main);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        pv.pix.depth = main.depth - 1;
        pv.pix.allowMSAA = false;

        // HUD(정렬 10)보다 뒤에 깔리는 화면
        var canvas = UIKit.CreateCanvas("PixelView", -100);
        canvas.pixelPerfect = false;
        var rtView = UIKit.Fill(canvas.transform, "View");
        pv.view = rtView.gameObject.AddComponent<RawImage>();
        pv.view.raycastTarget = false;

        main.cullingMask = 0;   // 원래 카메라는 그리지 않음
        pv.Resize();
        return pv;
    }

    void Resize()
    {
        int h = Height;
        int w = Mathf.Max(1, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));
        if (rt != null && w == lastW && h == lastH) return;
        if (rt != null)
        {
            pix.targetTexture = null;
            rt.Release();
            Destroy(rt);
        }
        rt = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point, antiAliasing = 1, name = "PixelViewRT" };
        rt.Create();
        pix.targetTexture = rt;
        view.texture = rt;
        lastW = w;
        lastH = h;
    }

    void LateUpdate()
    {
        if (src == null) return;
        Resize();
        // 원래 카메라 설정을 따라감 (사냥터마다 바뀌는 배경색 등)
        pix.fieldOfView = src.fieldOfView;
        pix.nearClipPlane = src.nearClipPlane;
        pix.farClipPlane = src.farClipPlane;
        pix.clearFlags = src.clearFlags;
        pix.backgroundColor = src.backgroundColor;
    }

    void OnDestroy()
    {
        if (rt != null)
        {
            if (pix != null) pix.targetTexture = null;
            rt.Release();
            Destroy(rt);
        }
        if (view != null) Destroy(view.canvas.gameObject);
    }
}
