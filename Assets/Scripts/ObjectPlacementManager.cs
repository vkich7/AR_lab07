using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
public class ObjectPlacementManager : MonoBehaviour
{
    [Header("References")]
        [SerializeField] private GameObject placementPrefab;
        [SerializeField] private ARRaycastManager raycastManager;
    [Header("Settings")]
        [SerializeField] private int maxObjects = 10;
        private List<ARRaycastHit> hits = new List<ARRaycastHit>();
        private List<GameObject> placedObjects = new List<GameObject>();
    void Update()
    {
        // Визначаємо позицію вводу (тач на телефоні АБО клік миші в редакторі / симуляторі)
        Vector2 inputPosition;
        if (Input.touchCount > 0 && Input.GetTouch(0).phase ==
        TouchPhase.Began)
        {
            inputPosition = Input.GetTouch(0).position;
        }
        else if (Input.GetMouseButtonDown(0))
        {
            inputPosition = Input.mousePosition;
        }
        else
        {
            return;
        }
        TryPlaceObject(inputPosition);
    }
    private void TryPlaceObject(Vector2 screenPosition)
    {
        if (raycastManager.Raycast(screenPosition, hits,
        TrackableType.PlaneWithinPolygon))
        {
            if (placedObjects.Count >= maxObjects)
            {
                UnityEngine.Debug.Log($"[LIMIT] Maximum {maxObjects} objects reached");
                return;
            }
            Pose hitPose = hits[0].pose;
            GameObject newObject = Instantiate(placementPrefab,
            hitPose.position, hitPose.rotation);
            placedObjects.Add(newObject);
            UnityEngine.Debug.Log($"Object #{placedObjects.Count} placed at: { hitPose.position}");
        }
    }
    /// <summary>Видаляє всі розміщені об'єкти (для кнопки Clear)</summary>
    public void ClearAllObjects()
    {
        foreach (var obj in placedObjects)
        {
            if (obj != null) Destroy(obj);
        }
        placedObjects.Clear();
    }
}
