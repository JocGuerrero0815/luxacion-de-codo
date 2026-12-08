using System;
using System.Collections.Generic;
using Meta.WitAi;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Mirar tres segundos prepara la voz; «siguiente» confirma el avance.</summary>
[DisallowMultipleComponent]
public sealed class GazeVoiceInstructions : MonoBehaviour
{
    [SerializeField] private VoiceService voiceService;
    [SerializeField] private Camera gazeCamera;
    [SerializeField, Min(0.1f)] private float dwellSeconds = 3f;
    [SerializeField, Min(1f)] private float voiceTimeout = 10f;
    [SerializeField, Min(0.5f)] private float distance = 1.5f;
    [SerializeField, TextArea(3, 8)] private string[] instructions =
    {
        "Bienvenido. Aquí aparecerán las instrucciones de la experiencia.",
        "Sigue las indicaciones de cada paso. Este texto se puede editar en el Inspector."
    };
    [SerializeField] private UnityEvent onCompleted = new UnityEvent();

    private readonly List<GameObject> pages = new List<GameObject>();
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private Button nextButton;
    private Text status;
    private Image progress;
    private GraphicRaycaster raycaster;
    private int pageIndex;
    private float dwell;
    private float deadline;
    private bool awaitingVoice;
    private bool ownsRequest;
    private bool mustLookAway;

    private void Awake()
    {
        if (voiceService == null) voiceService = GetComponent<VoiceService>();
    }

    private void OnEnable()
    {
        if (voiceService == null) return;
        voiceService.VoiceEvents.OnFullTranscription.AddListener(OnTranscription);
        voiceService.VoiceEvents.OnError.AddListener(OnVoiceError);
        if (pages.Count > 0 && pageIndex < pages.Count) ShowPage(pageIndex);
    }

    private void Start()
    {
        if (gazeCamera == null) gazeCamera = Camera.main;
        if (gazeCamera == null || voiceService == null || instructions == null || instructions.Length == 0)
        {
            Debug.LogError("Instrucciones: asigna cámara, Voice Service y al menos un texto.", this);
            enabled = false;
            return;
        }
        for (int i = 0; i < instructions.Length; i++) CreatePage(i);
        ShowPage(0);
    }

    private void Update()
    {
        if (nextButton == null || gazeCamera == null) return;
        if (awaitingVoice)
        {
            if (Time.unscaledTime >= deadline) ResetListening("No se recibió el comando. Aparta la mirada para reintentar.");
            return;
        }
        hits.Clear();
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = gazeCamera.pixelRect.center
        };
        raycaster.Raycast(pointer, hits);
        bool looking = hits.Count > 0 && hits[0].gameObject == nextButton.gameObject;
        if (!looking)
        {
            dwell = 0f;
            mustLookAway = false;
        }
        else if (!mustLookAway && nextButton.IsInteractable()) dwell += Time.unscaledDeltaTime;
        progress.rectTransform.localScale = new Vector3(Mathf.Clamp01(dwell / dwellSeconds), 1f, 1f);
        if (dwell >= dwellSeconds) BeginListening();
    }

    private void BeginListening()
    {
        dwell = 0f;
        mustLookAway = true;
        if (!voiceService.isActiveAndEnabled || voiceService.IsRequestActive || voiceService.MicActive)
        {
            status.text = "La voz no está disponible. Aparta la mirada para reintentar.";
            return;
        }
        awaitingVoice = true;
        ownsRequest = true;
        deadline = Time.unscaledTime + voiceTimeout;
        status.text = "Di «siguiente» para continuar.";
        try { voiceService.Activate(); }
        catch (Exception exception)
        {
            ResetListening("No se pudo activar la voz. Aparta la mirada para reintentar.");
            Debug.LogException(exception, this);
        }
    }

    private void OnTranscription(string text)
    {
        if (!awaitingVoice) return;
        string command = (text ?? string.Empty).Trim().Trim('.', ',', '!', '?', '¡', '¿').Trim();
        if (!string.Equals(command, "siguiente", StringComparison.OrdinalIgnoreCase))
        {
            ResetListening("Di únicamente «siguiente». Aparta la mirada para reintentar.");
            return;
        }
        ResetListening(string.Empty);
        nextButton.onClick.Invoke();
    }

    private void OnVoiceError(string error, string message)
    {
        if (!awaitingVoice) return;
        ResetListening("Error de voz. Aparta la mirada para reintentar.");
        Debug.LogWarning($"Instrucciones: {error}: {message}", this);
    }

    private void ResetListening(string message)
    {
        awaitingVoice = false;
        bool cancel = ownsRequest;
        ownsRequest = false;
        if (cancel && voiceService != null) voiceService.DeactivateAndAbortRequest();
        dwell = 0f;
        if (progress != null) progress.rectTransform.localScale = new Vector3(0f, 1f, 1f);
        if (status != null) status.text = message;
    }

    private void Advance()
    {
        ResetListening(string.Empty);
        pages[pageIndex].SetActive(false);
        pageIndex++;
        if (pageIndex < pages.Count) ShowPage(pageIndex);
        else
        {
            nextButton = null;
            onCompleted.Invoke();
        }
    }

    private void ShowPage(int index)
    {
        GameObject page = pages[index];
        page.SetActive(true);
        raycaster = page.GetComponent<GraphicRaycaster>();
        nextButton = page.GetComponentInChildren<Button>();
        status = page.transform.Find("Estado").GetComponent<Text>();
        progress = page.transform.Find("Progreso").GetComponent<Image>();
        nextButton.onClick.RemoveListener(Advance);
        nextButton.onClick.AddListener(Advance);
        mustLookAway = index > 0;
        dwell = 0f;
        progress.rectTransform.localScale = new Vector3(0f, 1f, 1f);
        status.text = $"Mira «Siguiente» durante {dwellSeconds:0.#} segundos y luego di «siguiente».";
    }

    private void CreatePage(int index)
    {
        var page = new GameObject($"Instrucciones {index + 1}", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        page.transform.SetParent(transform, false);
        var rect = page.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(800, 480);
        rect.localScale = Vector3.one * 0.0015f;
        page.transform.position = gazeCamera.transform.position + gazeCamera.transform.forward * distance;
        page.transform.rotation = Quaternion.LookRotation(page.transform.position - gazeCamera.transform.position);
        var canvas = page.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = gazeCamera;
        var ray = page.GetComponent<GraphicRaycaster>();
        ray.blockingObjects = GraphicRaycaster.BlockingObjects.All;
        var background = Element<Image>(page.transform, "Fondo", Vector2.zero, new Vector2(800, 480));
        background.color = new Color(0.035f, 0.06f, 0.10f, 0.97f);
        background.raycastTarget = false;
        Label(page.transform, "Titulo", $"Instrucciones · {index + 1}/{instructions.Length}", new Vector2(0, 185), new Vector2(720, 55), 30);
        Label(page.transform, "Contenido", instructions[index], new Vector2(0, 55), new Vector2(710, 190), 28);
        var buttonImage = Element<Image>(page.transform, "Siguiente", new Vector2(0, -100), new Vector2(300, 70));
        buttonImage.color = new Color(0.05f, 0.4f, 0.7f);
        buttonImage.gameObject.AddComponent<Button>().targetGraphic = buttonImage;
        Label(buttonImage.transform, "Texto", "Siguiente", Vector2.zero, new Vector2(300, 70), 30);
        var bar = Element<Image>(page.transform, "Progreso", new Vector2(0, -145), new Vector2(300, 8));
        bar.color = Color.cyan;
        bar.raycastTarget = false;
        Label(page.transform, "Estado", string.Empty, new Vector2(0, -192), new Vector2(740, 65), 22);
        pages.Add(page);
        page.SetActive(false);
    }

    private static T Element<T>(Transform parent, string name, Vector2 position, Vector2 size) where T : Graphic
    {
        var element = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
        element.transform.SetParent(parent, false);
        var rect = element.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return element.GetComponent<T>();
    }

    private static void Label(Transform parent, string name, string text, Vector2 position, Vector2 size, int fontSize)
    {
        Text label = Element<Text>(parent, name, position, size);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
    }

    private void OnDisable()
    {
        if (voiceService != null)
        {
            voiceService.VoiceEvents.OnFullTranscription.RemoveListener(OnTranscription);
            voiceService.VoiceEvents.OnError.RemoveListener(OnVoiceError);
        }
        ResetListening(string.Empty);
        foreach (GameObject page in pages) if (page != null) page.SetActive(false);
    }
}
