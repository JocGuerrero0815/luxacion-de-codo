using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

/// <summary>Shows content on printed QR codes detected by Meta MRUK.</summary>
public sealed class PrintedQRTracker : MonoBehaviour
{
    [SerializeField] private MRUK mruk;
    [Tooltip("Empty accepts any QR; otherwise matches its encoded text exactly.")]
    [SerializeField] private string expectedPayload = "";
    [Tooltip("Optional prefab. When empty, shows a small green cube for testing.")]
    [SerializeField] private GameObject contentPrefab;
    [SerializeField] private Shader indicatorShader;
    [SerializeField] private Vector3 localOffset = new Vector3(0, 0, -0.025f);
    [SerializeField] private bool hideWhenUntracked = true;

    private readonly Dictionary<MRUKTrackable, GameObject> visuals = new Dictionary<MRUKTrackable, GameObject>();
    private readonly List<MRUKTrackable> existing = new List<MRUKTrackable>();

    private void OnEnable()
    {
        if (!mruk) mruk = FindAnyObjectByType<MRUK>();
        if (!mruk)
        {
            Debug.LogError("[QR] Add an MRUK component to the scene.", this);
            return;
        }
        mruk.SceneSettings.TrackableAdded.AddListener(OnAdded);
        mruk.SceneSettings.TrackableRemoved.AddListener(OnRemoved);
        mruk.GetTrackables(existing);
        foreach (var trackable in existing) OnAdded(trackable);
    }

    private void OnAdded(MRUKTrackable trackable)
    {
        if (trackable.TrackableType != OVRAnchor.TrackableType.QRCode ||
            visuals.ContainsKey(trackable) ||
            (!string.IsNullOrEmpty(expectedPayload) && trackable.MarkerPayloadString != expectedPayload)) return;

        GameObject visual;
        if (contentPrefab) visual = Instantiate(contentPrefab, trackable.transform, false);
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.SetParent(trackable.transform, false);
            visual.transform.localScale = Vector3.one * 0.04f;
            Destroy(visual.GetComponent<Collider>());
            var shader = indicatorShader ? indicatorShader : Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Unlit/Color");
            if (shader)
            {
                var material = new Material(shader);
                material.color = Color.green;
                visual.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
        visual.name = "QR Content";
        visual.transform.localPosition = localOffset;
        visuals.Add(trackable, visual);
        Debug.Log($"[QR] Detected: {trackable.MarkerPayloadString}", this);
    }

    private void Update()
    {
        foreach (var pair in visuals)
            if (pair.Value) pair.Value.SetActive(pair.Key && (!hideWhenUntracked || pair.Key.IsTracked));
    }

    private void OnRemoved(MRUKTrackable trackable)
    {
        if (!visuals.TryGetValue(trackable, out var visual)) return;
        ReleaseVisual(visual);
        visuals.Remove(trackable);
    }

    private void ReleaseVisual(GameObject visual)
    {
        if (!visual) return;
        if (!contentPrefab)
        {
            var renderer = visual.GetComponent<Renderer>();
            if (renderer) Destroy(renderer.sharedMaterial);
        }
        Destroy(visual);
    }

    private void OnDisable()
    {
        if (mruk)
        {
            mruk.SceneSettings.TrackableAdded.RemoveListener(OnAdded);
            mruk.SceneSettings.TrackableRemoved.RemoveListener(OnRemoved);
        }
        foreach (var visual in visuals.Values) ReleaseVisual(visual);
        visuals.Clear();
    }
}
