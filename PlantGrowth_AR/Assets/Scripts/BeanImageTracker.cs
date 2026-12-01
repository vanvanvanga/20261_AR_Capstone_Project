
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class BeanImageTracker : MonoBehaviour
{
    [Header("AR Image Tracking")]
    [SerializeField]
    private ARTrackedImageManager imageManager;

    [Header("Model Hat Dau")]
    [SerializeField]
    private GameObject cubePrefab;

    [Header("Ten Anh Marker")]
    [SerializeField]
    private string imageName = "MungBean_Target";

    // Luu model tuong ung voi tung anh duoc nhan dien
    private readonly Dictionary<TrackableId, GameObject> spawned =
        new Dictionary<TrackableId, GameObject>();

    // Luu trang thai tracking de tranh in log lien tuc
    private readonly Dictionary<TrackableId, TrackingState> lastStates =
        new Dictionary<TrackableId, TrackingState>();

    private TrackableId? selectedGrowthId;

    public PlantGrowthController SelectedGrowth { get; private set; }
    public bool SelectedGrowthIsTracking { get; private set; }
    public event Action<PlantGrowthController, bool> GrowthSelectionChanged;

    private void Awake()
    {
        if (imageManager == null)
        {
            imageManager = GetComponent<ARTrackedImageManager>();
        }

        if (imageManager == null)
        {
            Debug.LogError(
                "[BeanTracker] Khong tim thay AR Tracked Image Manager!"
            );
        }

        if (cubePrefab == null)
        {
            Debug.LogWarning(
                "[BeanTracker] Chua gan BeanAnchor Prefab!"
            );
        }
    }

    private void OnEnable()
    {
        if (imageManager != null)
        {
            imageManager.trackablesChanged.AddListener(
                OnImagesChanged
            );
        }

        TrySelectTrackedGrowth();
    }

    private void OnDisable()
    {
        if (imageManager != null)
        {
            imageManager.trackablesChanged.RemoveListener(
                OnImagesChanged
            );
        }

        SetGrowthSelection(null, null, false);
    }

    // Duoc goi khi anh AR duoc them, cap nhat hoac xoa
    private void OnImagesChanged(
        ARTrackablesChangedEventArgs<ARTrackedImage> changes)
    {
        // Anh moi duoc phat hien
        foreach (ARTrackedImage image in changes.added)
        {
            UpdateImage(image);
        }

        // Anh da duoc phat hien va thay doi trang thai
        foreach (ARTrackedImage image in changes.updated)
        {
            UpdateImage(image);
        }

        // Anh bi xoa khoi he thong tracking
        bool removedSelection = false;
        foreach (var removed in changes.removed)
        {
            TrackableId id = removed.Key;

            if (spawned.TryGetValue(id, out GameObject obj))
            {
                if (obj != null)
                {
                    Destroy(obj);
                }

                spawned.Remove(id);
            }

            lastStates.Remove(id);
            removedSelection |= selectedGrowthId == id;

            Debug.Log("[BeanTracker] Anh da bi xoa khoi tracking.");
        }

        if (removedSelection && !TrySelectTrackedGrowth())
            SetGrowthSelection(null, null, false);
    }

    private void UpdateImage(ARTrackedImage image)
    {
        if (image == null)
        {
            return;
        }

        string detectedName = image.referenceImage.name;
        TrackableId id = image.trackableId;
        TrackingState currentState = image.trackingState;

        // Chi nhan dien anh hat dau da dang ky
        if (detectedName != imageName)
        {
            return;
        }

        // In log khi trang thai tracking thay doi
        if (!lastStates.TryGetValue(id, out TrackingState oldState)
            || oldState != currentState)
        {
            Debug.Log(
                "[BeanTracker] Image: " + detectedName +
                " | State: " + currentState
            );

            lastStates[id] = currentState;
        }

        // Neu chua co model thi tao moi
        if (!spawned.TryGetValue(id, out GameObject bean)
            || bean == null)
        {
            if (cubePrefab == null)
            {
                Debug.LogError(
                    "[BeanTracker] Chua gan BeanAnchor Prefab!"
                );
                return;
            }

            // Tao model lam con cua anh duoc tracking
            bean = Instantiate(
                cubePrefab,
                image.transform
            );

            bean.name = "BeanAnchor_Runtime";

            // Dat model trung voi tam anh
            bean.transform.localPosition = Vector3.zero;
            bean.transform.localRotation = Quaternion.identity;
            bean.transform.localScale = Vector3.one;

            spawned[id] = bean;

            Debug.Log(
                "[BeanTracker] Da tao model hat dau 3D!"
            );
        }

        // Chi hien model khi tracking on dinh
        bool isTracking =
            currentState == TrackingState.Tracking;

        if (bean.TryGetComponent<PlantGrowthController>(out var growth))
            growth.SetTrackingAvailable(isTracking);

        if (bean.activeSelf != isTracking)
        {
            bean.SetActive(isTracking);
        }

        if (growth != null)
            UpdateGrowthSelection(id, growth, isTracking);
    }

    private void UpdateGrowthSelection(TrackableId id, PlantGrowthController growth, bool isTracking)
    {
        if (selectedGrowthId == id)
        {
            if (!isTracking && SelectedGrowthIsTracking && TrySelectTrackedGrowth())
                return;

            SetGrowthSelection(id, growth, isTracking);
        }
        else if (isTracking && (!SelectedGrowthIsTracking || SelectedGrowth == null))
        {
            SetGrowthSelection(id, growth, true);
        }
    }

    private bool TrySelectTrackedGrowth()
    {
        foreach (var entry in spawned)
        {
            GameObject bean = entry.Value;
            if (bean != null && bean.activeInHierarchy &&
                lastStates.TryGetValue(entry.Key, out TrackingState state) && state == TrackingState.Tracking &&
                bean.TryGetComponent<PlantGrowthController>(out var growth))
            {
                SetGrowthSelection(entry.Key, growth, true);
                return true;
            }
        }

        return false;
    }

    private void SetGrowthSelection(TrackableId? id, PlantGrowthController growth, bool isTracking)
    {
        if (selectedGrowthId == id && SelectedGrowth == growth && SelectedGrowthIsTracking == isTracking)
            return;

        selectedGrowthId = id;
        SelectedGrowth = growth;
        SelectedGrowthIsTracking = isTracking;
        GrowthSelectionChanged?.Invoke(growth, isTracking);
    }
}
