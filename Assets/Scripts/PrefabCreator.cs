using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class PrefabCreator : MonoBehaviour
{
    [SerializeField] private GameObject Prefab;
    [SerializeField] private Vector3 prefabOffset;

    private GameObject prefab;
    private ARTrackedImageManager aRTrackedImageManager;

    private void OnEnable()
    {
        aRTrackedImageManager = gameObject.GetComponent<ARTrackedImageManager>();
        aRTrackedImageManager.trackablesChanged.AddListener(OnImageChanged);
        // Older AR Foundation tutorials may use the line below.
        // This has been updated in newer versions of AR Foundation.
        // aRTrackedImageManager.trackedImagesChanged += OnImageChanged;
    }
    private void OnDisable()
    {
        if (aRTrackedImageManager != null)
        {
        aRTrackedImageManager.trackablesChanged.RemoveListener(OnImageChanged);
        }
        // Older AR Foundation tutorials may use this line.
        // aRTrackedImageManager.trackedImagesChanged -= OnImageChanged;
    }
    private void OnImageChanged(ARTrackablesChangedEventArgs<ARTrackedImage> obj)
    // Older AR Foundation tutorials may use this older method signature.
    // This has now been updated in newer versions of AR Foundation.
    // private void OnImageChanged(ARTrackedImagesChangedEventArgs obj)
    {
        foreach(ARTrackedImage image in obj.added)
        {
            if (image.referenceImage.texture != null)
            {
                prefab = Instantiate(Prefab, image.transform);
                prefab.transform.position += prefabOffset;
            }
        }
    }
}