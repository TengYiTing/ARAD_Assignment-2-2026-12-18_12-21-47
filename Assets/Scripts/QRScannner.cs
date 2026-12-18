using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using ZXing;

public class QRScanner : MonoBehaviour
{
    [SerializeField] ARCameraManager cameraManager;
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] GameObject prefabToSpawn;     // ARMenu from Assets/Prefab
    [SerializeField] float distance = 0.8f;        // fallback distance if no surface is hit
    [SerializeField] float heightOffset = 0.15f;   // lift above the surface
    [SerializeField] float prefabScale = 0.2f;     // ARMenu canvas is ~1.9 m wide at scale 1
    [SerializeField] string requiredText = "";     // empty = accept any QR code

    readonly BarcodeReader reader = new BarcodeReader
    {
        AutoRotate = true,
        Options = new ZXing.Common.DecodingOptions
        {
            TryHarder = true,
            PossibleFormats = new[] { BarcodeFormat.QR_CODE }
        }
    };

    static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    Matrix4x4 displayMatrix = Matrix4x4.identity;
    byte[] buffer;
    float nextScan;
    GameObject spawned;
    Camera arCamera;

    void Awake() => arCamera = cameraManager.GetComponent<Camera>();

    void OnEnable()  => cameraManager.frameReceived += OnFrame;
    void OnDisable() => cameraManager.frameReceived -= OnFrame;

    void OnFrame(ARCameraFrameEventArgs a)
    {
        if (a.displayMatrix.HasValue) displayMatrix = a.displayMatrix.Value;
    }

    void Update()
    {
        if (spawned != null || Time.time < nextScan) return;
        nextScan = Time.time + 0.25f;

        if (!cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image)) return;

        int w, h;
        using (image)
        {
            w = image.width;
            h = image.height;
            var plane = image.GetPlane(0);   // grayscale (Y) plane
            if (buffer == null || buffer.Length != w * h) buffer = new byte[w * h];
            for (int y = 0; y < h; y++)
                NativeArray<byte>.Copy(plane.data, y * plane.rowStride, buffer, y * w, w);
        }

        var result = reader.Decode(buffer, w, h, RGBLuminanceSource.BitmapFormat.Gray8);
        if (result == null) return;
        if (requiredText != "" && result.Text != requiredText) return;

        Debug.Log("QR found: " + result.Text);

        // Centre of the QR code in image coordinates (0..1)
        float cx = 0, cy = 0;
        foreach (var p in result.ResultPoints) { cx += p.X; cy += p.Y; }
        cx /= result.ResultPoints.Length * w;
        cy /= result.ResultPoints.Length * h;

        // Image -> screen position
        Vector3 uv = displayMatrix.inverse.MultiplyPoint3x4(new Vector3(cx, 1f - cy, 1f));
        Vector2 screenPos = new Vector2(uv.x * Screen.width, uv.y * Screen.height);

        // Position: on the surface under the code, or along the line of sight as a fallback
        Vector3 pos;
        if (raycastManager.Raycast(screenPos, hits,
                TrackableType.PlaneWithinPolygon | TrackableType.FeaturePoint))
        {
            pos = hits[0].pose.position + Vector3.up * heightOffset;
        }
        else
        {
            Ray ray = arCamera.ScreenPointToRay(screenPos);
            pos = ray.GetPoint(distance);
        }

        // Rotation: face the menu toward the camera, staying upright
        Vector3 away = pos - arCamera.transform.position;
        away.y = 0;
        if (away.sqrMagnitude < 0.0001f) away = arCamera.transform.up;   // phone pointing straight down
        Quaternion rot = Quaternion.LookRotation(away.normalized, Vector3.up);

        spawned = Instantiate(prefabToSpawn, pos, rot);
        spawned.transform.localScale = Vector3.one * prefabScale;

        // So the world-space canvas can receive taps later
        var canvas = spawned.GetComponentInChildren<Canvas>();
        if (canvas != null) canvas.worldCamera = arCamera;

        Debug.Log("Spawned at " + pos);
    }
}