using System;
using System.Globalization;
using System.Text;
using Meta.WitAi;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Ejecuta eventos a partir del texto final, sin depender de intenciones.</summary>
[DisallowMultipleComponent]
public sealed class VoiceKeywordDetector : MonoBehaviour
{
    [Serializable]
    public sealed class KeywordCommand
    {
        public string name;
        public string[] phrases;
        public UnityEvent onDetected = new UnityEvent();
    }

    [Tooltip("Asigna el App Voice Experience que ya captura la voz.")]
    [SerializeField] private VoiceService voiceService;
    [Tooltip("Activado: exige la frase completa. Desactivado: busca palabras completas dentro del texto.")]
    [SerializeField] private bool exactMatch = true;
    [SerializeField] private bool logTranscriptions = true;
    [SerializeField] private KeywordCommand[] commands =
    {
        new KeywordCommand { name = "Siguiente", phrases = new[] { "siguiente", "siguiente paso", "avanzar" } },
        new KeywordCommand { name = "Atrás", phrases = new[] { "atrás", "anterior", "volver" } }
    };

    private VoiceService subscribedService;

    public void StartListening()
    {
        if (voiceService != null)
            voiceService.Activate();
    }

    public void StopListening()
    {
        if (voiceService != null)
            voiceService.Deactivate();
    }

    public void CancelListening()
    {
        if (voiceService != null)
            voiceService.DeactivateAndAbortRequest();
    }

    private void OnEnable()
    {
        if (voiceService == null)
            voiceService = GetComponent<VoiceService>();

        if (voiceService == null)
        {
            Debug.LogWarning("Asigna un App Voice Experience a VoiceKeywordDetector.", this);
            return;
        }

        subscribedService = voiceService;
        subscribedService.VoiceEvents.OnFullTranscription.AddListener(ProcessText);
    }

    private void OnDisable()
    {
        if (subscribedService != null)
            subscribedService.VoiceEvents.OnFullTranscription.RemoveListener(ProcessText);
        subscribedService = null;
    }

    // También se puede llamar desde un evento de Unity o para probar texto manualmente.
    public void ProcessText(string text)
    {
        string normalized = Normalize(text);
        if (normalized.Length == 0)
            return;

        if (commands == null)
            return;

        foreach (KeywordCommand command in commands)
        {
            if (command == null || command.phrases == null)
                continue;

            foreach (string phrase in command.phrases)
            {
                string keyword = Normalize(phrase);
                if (keyword.Length == 0)
                    continue;

                bool matches = exactMatch
                    ? normalized == keyword
                    : (" " + normalized + " ").IndexOf(" " + keyword + " ", StringComparison.Ordinal) >= 0;
                if (!matches)
                    continue;

                // Prueba temporal: solo escribe el número, sin ejecutar acciones.
                if (keyword == "siguiente" || keyword == "siguiente paso" || keyword == "avanzar")
                    Debug.Log(1, this);
                else if (keyword == "atras" || keyword == "anterior" || keyword == "volver")
                    Debug.Log(2, this);
                return; // Una sola acción por transcripción; tiene prioridad el primer comando.
            }
        }
    }

    private static string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var result = new StringBuilder();
        foreach (char character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsLetterOrDigit(character))
                result.Append(char.ToLowerInvariant(character));
            else if (result.Length > 0 && result[result.Length - 1] != ' ')
                result.Append(' ');
        }
        return result.ToString().Trim();
    }
}
